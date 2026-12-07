import assert from 'node:assert/strict';
import { chromium, firefox, webkit } from 'playwright';
import { startPreview } from './serve.mjs';

const available = { chromium, firefox, webkit };
const engines = (process.env.SYLLABITS_BROWSERS ?? 'chromium').split(',');
const positiveOnly = process.argv.includes('--positive-only');
const local = process.env.SYLLABITS_BASE_URL ? null : await startPreview(process.env.SYLLABITS_VERCEL_OUTPUT);
const baseUrl = new URL(process.env.SYLLABITS_BASE_URL ?? local.url);

async function verifyStartup(browser, negativeControl) {
  const context = await browser.newContext({ serviceWorkers: 'block' });
  try {
    const errors = [];
    const violations = [];
    await context.exposeBinding('recordCspViolation', (_, violation) => violations.push(violation));
    await context.addInitScript(() => {
      document.addEventListener('securitypolicyviolation', event => {
        window.recordCspViolation({
          blockedURI: event.blockedURI,
          directive: event.effectiveDirective,
          disposition: event.disposition,
        });
      });
    });
    const page = await context.newPage();
    const previewAccess = baseUrl.protocol === 'https:' && process.env.VERCEL_AUTOMATION_BYPASS_SECRET;
    if (previewAccess || negativeControl || positiveOnly) {
      await page.route('**/*', async route => {
        const request = route.request();
        if (positiveOnly && !['GET', 'HEAD'].includes(request.method())) return route.abort();
        if (new URL(request.url()).origin !== baseUrl.origin) return route.continue();
        const headers = await request.allHeaders();
        if (previewAccess) headers['x-vercel-protection-bypass'] = previewAccess;
        const inject = negativeControl && request.isNavigationRequest() && request.url() === baseUrl.href;
        if (!inject && !previewAccess) return route.continue();
        const response = await route.fetch({ headers, maxRedirects: 0 });
        if (!inject || response.status() !== 200) return route.fulfill({ response });
        const html = await response.text();
        const probe = '<script>window.__syllabitsInlineProbe = true;</script>';
        assert.match(html, /<\/head>/i, 'Expected an HTML head for the inline-script control');
        const responseHeaders = response.headers();
        delete responseHeaders['content-length'];
        delete responseHeaders['content-encoding'];
        await route.fulfill({ response, headers: responseHeaders, body: html.replace(/<\/head>/i, probe + '</head>') });
      });
    }
    const framework = url => new URL(url).pathname.startsWith('/_framework/');
    page.on('requestfailed', request => {
      if (framework(request.url())) errors.push(request.url() + ' ' + request.failure()?.errorText);
    });
    page.on('response', response => {
      if (framework(response.url()) && response.status() >= 400) errors.push(response.status() + ' ' + response.url());
    });
    page.on('console', message => {
      if (message.type() === 'error') errors.push(message.text());
    });
    page.on('pageerror', error => errors.push(error.message));

    try {
      const response = await page.goto(baseUrl.href, { waitUntil: 'load', timeout: 30000 });
      assert.equal(response?.status(), 200, 'Home page HTTP status');
      await page.getByRole('heading', { name: /^Welcome back,/ }).waitFor({ timeout: 15000 });
      await page.getByText('Loading Syllabits…', { exact: true }).waitFor({ state: 'hidden', timeout: 15000 });
      await page.waitForLoadState('networkidle', { timeout: 15000 });
    } catch (error) {
      throw new Error('Home did not start: ' + error.message + '\n' + JSON.stringify({ errors, violations }));
    }

    if (negativeControl) {
      assert.deepEqual(violations, [{ blockedURI: 'inline', directive: 'script-src-elem', disposition: 'enforce' }]);
      assert.equal(await page.evaluate(() => window.__syllabitsInlineProbe === true), false, 'Injected script ran');
      // The browser deliberately emits one console error for the rejected probe.
      assert(errors.every(error => /content.security.policy/i.test(error)), JSON.stringify(errors));
    } else {
      assert.deepEqual({ errors, violations }, { errors: [], violations: [] });
    }
  } finally {
    await context.close();
  }
}

try {
  for (const engine of engines) {
    assert(Object.hasOwn(available, engine), 'Unknown Playwright browser: ' + engine);
    const executablePath = engine === 'chromium' ? process.env.SYLLABITS_CHROMIUM_PATH : undefined;
    const browser = await available[engine].launch({ executablePath });
    try {
      await verifyStartup(browser, false);
      console.log(engine + ': home rendered with a clean startup');
      if (!positiveOnly) {
        await verifyStartup(browser, true);
        console.log(engine + ': CSP blocked the injected inline script');
      }
    } finally {
      await browser.close();
    }
  }
} finally {
  await local?.close();
}
