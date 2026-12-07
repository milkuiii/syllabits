import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { join } from 'node:path';
import { frameworkFiles, immutable } from './apply-csp-hash.mjs';
import { startPreview } from './serve.mjs';

const output = process.argv[2] ?? '.vercel/output';
const files = await frameworkFiles(join(output, 'static'));
const preview = await startPreview(output);
try {
  let fingerprinted = 0;
  for (const file of files) {
    const response = await fetch(new URL('_framework/' + file, preview.url), { method: 'HEAD' });
    assert.equal(response.status, 200, file);
    const expected = /\.[a-z0-9]{10}\.[a-z]+(?:\.(?:br|gz))?$/.test(file) ? immutable : 'no-cache';
    assert.equal(response.headers.get('cache-control'), expected, file);
    if (expected === immutable) fingerprinted++;
  }
  assert(fingerprinted > 0, 'Expected published fingerprinted assets');
  for (const file of ['dotnet.js', 'missing.1234567890.js']) {
    const response = await fetch(new URL('_framework/' + file, preview.url), { method: 'HEAD' });
    assert.equal(response.status, 404, file);
    assert.equal(response.headers.get('cache-control'), 'no-store', file);
  }
  for (const path of ['', 'review', 'index.html']) {
    const response = await fetch(new URL(path, preview.url));
    assert.equal(response.status, 200, path);
    assert.equal(response.headers.get('cache-control'), 'no-cache', path);
    const index = await readFile(join(output, 'static/index.html'), 'utf8');
    assert.equal(await response.text(), index, path);
  }
  console.log('Checked ' + files.length + ' framework files (' + fingerprinted + ' immutable), two 404s, and three HTML routes.');
} finally {
  await preview.close();
}
