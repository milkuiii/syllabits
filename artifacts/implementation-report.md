# Syllabits CSP implementation report

December 7, 2026 · `fix/csp-import-map-hash` from `origin/master` at `70c50a4`

## Summary

| Work item | Status | Result |
| --- | --- | --- |
| Import-map hash CLI and unit tests | DONE | Hashes final HTML with browser newline normalization. Missing, empty, duplicate, and unclosed maps fail clearly. |
| Deployment header generation | DONE | The same post-publish script generates the deployable artifact on Windows and on the Linux CI path. Its only CSP change is the import-map hash. |
| Framework caching | DONE | Only fingerprinted files in the publish inventory receive immutable caching. The local and Vercel preview checks confirmed both kinds of missing framework path return `404` with `no-store`. |
| Production headers in local preview | DONE | The loopback preview reads the same generated configuration and static files Vercel receives. |
| Browser regression gate | DONE | CI runs Chromium locally and checks a Vercel preview on same-repository PRs with credentials. A skipped PR preview emits an explicit notice. The CLI production workflow requires its preview check to pass. |
| Vercel preview verification | PARTIAL | Protected preview deployed successfully. Authenticated HTTP checks passed. Direct Chromium, Firefox, and WebKit preview startup is BLOCKED by Deployment Protection. |
| README and rollout instructions | DONE | The README covers hash regeneration, troubleshooting, local testing, and CI secrets. |

## Build pipeline and integration

Vercel reports the root as `.`, the framework as Other, the build command as
`bash build.sh`, the output directory as `output/wwwroot`, and the production
branch as `master`. The dashboard reports Node `26.x`. The checked-in
`package.json` already pins `24.x`, which is also the CI version.

Before this change, GitHub Actions published to `output/wwwroot`, then
`vercel build --prod` ran the configured build and generated the prebuilt
artifact. It deployed that artifact with `vercel deploy --prebuilt --prod`.
The hosted build also used `build.sh`. The checked-in `vercel.json` applied
CSP to `/(.*)`, immutable caching to `/_framework/(.*)` and `/fonts/(.*)`,
and an SPA rewrite for paths without a dot.

Now `build.sh` and both workflows call `scripts/apply-csp-hash.mjs` after
`dotnet publish`. The generator copies the static files to
`.vercel/output/static` and writes the Build Output v3 routes and CSP to
`.vercel/output/config.json`. This puts the hash beside the exact HTML it
authorizes and removes the duplicate GitHub Actions build. Hosted Vercel
builds can consume the same format emitted by `build.sh`. The CLI preview
confirmed Vercel uses the generated routes. The original hosted build
invocation was not repeated for this verification.

Only one source expression changed in CSP. The example is from the preview
artifact. Each build computes its own hash.

```diff
- script-src 'self' 'wasm-unsafe-eval'
+ script-src 'self' 'wasm-unsafe-eval' 'sha256-/xUa/Tn0TmakIMZsCETBFWQJ1szvVAM8xNRHkNXwWYE='
```

The old framework wildcard set immutable caching even on errors. Generated
routes now assign immutable caching to the exact published paths that match
`.<10 lowercase letters or digits>.<extension>`, including compressed
variants. The rest of the framework namespace revalidates or returns
`404` with `no-store`. SPA routes and the app shell use `no-cache`.

## Verification evidence

The supporting `implementation-*.log` files in the local artifacts directory
contain the exact invocations, absolute build paths, and raw output. The
previous diagnostic Release output and rebuilt output were reused for the
stale-hash controls. A fresh Release publish was used for the Vercel preview.

```text
ONNXRUNTIME_NODE_INSTALL_CUDA=skip npm.cmd ci --no-audit --no-fund
added 395 packages in 54s

node --test scripts/csp-importmap-hash.test.mjs
tests 5
pass 5
fail 0

npm.cmd run css:build
Rebuilding...
Done in 2717ms.

dotnet publish Syllabits.csproj --configuration Release --output <isolated implementation-publish>
Syllabits -> <isolated implementation-publish>\

dotnet test Syllabits.slnx --configuration Release
Passed!  - Failed:     0, Passed:    43, Skipped:     0, Total:    43

node scripts/check-framework-cache.mjs
Checked 135 framework files (135 immutable), two 404s, and three HTML routes.

SYLLABITS_BROWSERS=chromium,firefox,webkit node scripts/startup-test.mjs
chromium: home rendered with a clean startup
chromium: CSP blocked the injected inline script
firefox: home rendered with a clean startup
firefox: CSP blocked the injected inline script
webkit: home rendered with a clean startup
webkit: CSP blocked the injected inline script
```

- `node scripts/csp-importmap-hash.mjs artifacts/home.served.html` reproduced
  the production diagnosis hash `sha256-8Oo9PlbQi3C5yC5L4gt4cAWC9rRmv/iqa4hZWJQGGD4=`.
- The first isolated Release artifact used
  `sha256-eigGbdMAjNLt/i2aKjkNCXjksUFjo7V14JZBIHYWkAg=`. Changing the hero
  in the isolated source copy and republishing changed the runtime fingerprint
  and the hash to `sha256-dNvImnm7lVfv7oIFROsOKNccA79TZzLZEhrug2Dxmrs=`.
  `node scripts/startup-test.mjs` passed both controls against the rebuilt
  artifact. Replacing that hash in the isolated config with the previous one
  made the same command exit `1` with `Home did not start`, a blocked inline
  script, and `404 /_framework/dotnet.js`.
- `node scripts/csp-importmap-hash.mjs wwwroot/index.html` exited `1`
  with `Inline import map in published index.html is empty`.
  Running the generator against an isolated HTML file without a map exited
  `1` with `Expected exactly one inline import map in published index.html, found 0`.
  The failed generator created no deployable `config.json`.
- A comparison against `git show origin/master:vercel.json` verified that
  deleting exactly the added SHA-256 token made the generated CSP match the
  original byte for byte. Both workflow YAML files parsed, their shell blocks
  passed `bash -n`, and `git diff --check` passed.
- Windows executed the local verification. No Linux Docker daemon or WSL
  distribution was available. The CRLF and LF equivalence test passed, but
  running both platforms against the same bytes remains unverified here.
- The final `.vercel/output` uploaded to the preview also passed the local
  startup and inline-script control in Chromium, Firefox, and WebKit.

## Vercel preview

Preview URL: <https://syllabits-13j7orvhw-milkuiiis-projects.vercel.app/>

```text
vercel.cmd deploy --prebuilt --environment preview --yes
readyState: READY
environment: preview
productionUrl: null
deploymentProtection: vercel_authentication

curl.exe -sS -I --max-time 20 https://syllabits-13j7orvhw-milkuiiis-projects.vercel.app/
HTTP/1.1 302 Found
Cache-Control: no-store, max-age=0
```

The signed-in CLI validated the protected artifact using these requests. The
listed headers are excerpts from the raw HTTP output.

```sh
preview=https://syllabits-13j7orvhw-milkuiiis-projects.vercel.app
vercel curl / --deployment "$preview" -- -sS -I
vercel curl / --deployment "$preview" -- -fsS -o artifacts/implementation-preview-index.html
node scripts/csp-importmap-hash.mjs .vercel/output/static/index.html
node scripts/csp-importmap-hash.mjs artifacts/implementation-preview-index.html
vercel curl /_framework/dotnet.xz7fqjz936.js --deployment "$preview" -- -sS -I
vercel curl /_framework/dotnet.js --deployment "$preview" -- -sS -I
vercel curl /_framework/missing.1234567890.js --deployment "$preview" -- -sS -I
vercel curl /review --deployment "$preview" -- -sS -I
```

| Request | Raw result excerpt |
| --- | --- |
| `/` | `HTTP/1.1 200 OK` · `Cache-Control: no-cache` |
| `/_framework/dotnet.xz7fqjz936.js` | `HTTP/1.1 200 OK` · `Cache-Control: public, max-age=31536000, immutable` |
| `/_framework/dotnet.js` | `HTTP/1.1 404 Not Found` · `Cache-Control: no-store` |
| `/_framework/missing.1234567890.js` | `HTTP/1.1 404 Not Found` · `Cache-Control: no-store` |
| `/review` | `HTTP/1.1 200 OK` · `Cache-Control: no-cache` |

The exact published and served import-map bytes match. Both raw maps hash
to `AD9I8ovre1NujdGYy5F+cusxGfws3sUtfxocZBz61NA=` before HTML newline
normalization. Both browser-normalized maps hash to
`/xUa/Tn0TmakIMZsCETBFWQJ1szvVAM8xNRHkNXwWYE=`, which is present in the
preview's CSP.

### Remaining preview check

Vercel appended its external `https://vercel.live/_next-live/feedback/feedback.js`
toolbar script after the published HTML. The rest of the HTML, including the
import map, is unchanged. If a browser receives that toolbar script, the
strict policy can block it and the clean-console gate will fail. Toolbar
settings and deployment protection were left in place.

The browser check requires authorized automation access to the protected
preview. A maintainer can configure Vercel's Protection Bypass for Automation
and supply its value to the test through `VERCEL_AUTOMATION_BYPASS_SECRET`.
Disable the toolbar for the preview used by the gate if it is injected.
After configuring access, run these commands without printing the secret:

```sh
npx playwright install chromium firefox webkit
SYLLABITS_BASE_URL=https://syllabits-13j7orvhw-milkuiiis-projects.vercel.app/ \
SYLLABITS_BROWSERS=chromium,firefox,webkit node scripts/startup-test.mjs
```

## Rollout plan

1. Require a green CI check and complete the protected Vercel preview browser
   test before merging. Confirm that a hosted Vercel Git deployment cannot
   promote ahead of the intended check if both Git integration and the CLI
   workflow are enabled.
2. Merge into `master`. The CLI workflow builds and checks a preview of the
   same Build Output artifact before it can deploy that artifact to production.
3. Once the production job succeeds, compare the served import-map hash and
   CSP header and check the fingerprinted asset and missing alias headers.
4. End with a passive production Playwright load and require the home heading
   to render, the loading screen to clear, and startup errors to stay empty:

   ```sh
   SYLLABITS_BASE_URL=https://syllabits.vercel.app/ node scripts/startup-test.mjs --positive-only
   ```

No production deployment, promotion, settings change, or cache purge was
performed for this implementation.

## Pull request handoff

The implementation is committed on the local fix branch. The branch push
could not authenticate with the configured GitHub credential helper, so
there is no open pull request.

```text
GIT_TERMINAL_PROMPT=0 GCM_INTERACTIVE=Never git push -u origin HEAD:refs/heads/fix/csp-import-map-hash
fatal: Cannot prompt because user interactivity has been disabled.
fatal: could not read Username for 'https://github.com': terminal prompts disabled
```
