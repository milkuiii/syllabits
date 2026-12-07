# Syllabits

Syllabits is a private, browser-only study workspace that connects lecture
audio to timestamped Markdown notes, whiteboard photos, Mermaid diagrams,
transcripts, exam hints, concept links, and spaced-repetition cards. It is a
standalone .NET 10 Blazor WebAssembly app deployable as static files on Vercel.

No account, backend, analytics service, or paid API is used. Course metadata is
stored as JSON records in IndexedDB; audio and images remain native IndexedDB
`Blob` values.

## Features

- Record microphone audio or import an audio file, then play, scrub, seek,
  skip, and change speed in the sticky AudioDock.
- Restore stored audio and repair non-finite MediaRecorder duration before
  seeking to a note timestamp.
- Create timestamped Markdown blocks with debounced autosave, safe live
  preview, tables, task lists, fenced code, and Unicode concept tags.
- Add whiteboard photos (downscaled in-browser to 2000 px) beside a live,
  locally bundled Mermaid studio with templates and SVG export.
- Capture Web Speech transcripts while recording, with an unsupported-browser
  fallback and automatic recognizer restart.
- Automatically transcribe uploaded audio on the device with Whisper. Keep the
  session open until it finishes. Use **Transcribe audio** to retry a saved file.
- Detect editable exam phrases locally with case-insensitive word boundaries.
- Turn selected note text into revealable practice cards and schedule ratings
  with a small SM-2-style algorithm.
- Navigate cross-course concept tags back to their original audio moments.
- Export and import a portable JSON backup including audio/image binary data.
- Responsive purple design system, keyboard focus states, reduced-motion
  support, and persisted light/dark mode.

## Local development

Prerequisites: .NET SDK 10.0.401 and Node.js 24. The app targets .NET 10,
which is newer than the requested .NET 8 LTS minimum.

```sh
git config core.hooksPath .githooks
npm ci
npm run css:build
dotnet restore Syllabits.slnx
dotnet watch
```

For Tailwind rebuilds in a second terminal:

```sh
npm run css:watch
```

Or run both watchers with `npm run dev`. Generated `wwwroot/css/app.css`,
`wwwroot/vendor/`, `node_modules/`, `bin/`, `obj/`, and `output/` are ignored.
Poppins, Mermaid, and the transcription runtime are copied from pinned npm
packages during `css:build`. The build also downloads pinned Whisper model
files. The app serves these assets from its own origin.

## Tests and release verification

```sh
npm run css:build
dotnet test Syllabits.slnx
dotnet publish Syllabits.csproj -c Release -o output
node scripts/apply-csp-hash.mjs
npm run preview
```

The preview server serves `.vercel/output/static` at `http://127.0.0.1:4173`
with the generated deployment headers and an SPA fallback. The test suite covers
exam phrase boundaries, concept parsing, scheduling, timestamp formatting,
Markdown sanitization, dashboard aggregation, and key Blazor components.
Warnings are treated as errors in the application project.

Recording timeline verification used a 60-second WebM recorded in Edge from a
generated audio stream, with speech events at 5, 19, and 41 seconds and a
recognizer restart during the second phrase. After reload, transcript and hint
badges showed those times, the Markdown and whiteboard blocks retained their
7- and 27-second timestamps, and clicking the second hint started playback at
19.15 seconds. The uploaded WAV's saved transcript matched the Whisper worker's
text and timestamp exactly. The recording check used controlled speech events.
Real microphone speech recognition and its timing accuracy require a separate run.

## Vercel deployment

Create a Vercel project with:

- Framework Preset: **Other**
- Node.js: **24.x**
- Build command and output directory: leave the repository configuration in
  `vercel.json` in control (`bash build.sh`, `output/wwwroot`)
- Root directory: repository root

`build.sh` installs the pinned .NET SDK, builds the vendor assets, and publishes
the app to `output/wwwroot`. The final step writes Vercel Build Output v3 to
`.vercel/output`. GitHub Actions generates the same artifact and uses
`vercel deploy --prebuilt`.

.NET emits an inline import map that resolves the fingerprinted Blazor runtime.
`scripts/apply-csp-hash.mjs` reads the final `index.html`, normalizes line endings
as HTML parsing does, and adds the map's SHA-256 to `script-src`. Regenerate the
artifact after every publish. The build stops if the map is missing, empty, or
duplicated. Only existing, fingerprinted framework files get immutable caching.

To run the browser startup and CSP check locally after generating the artifact:

```sh
npx playwright install chromium
node scripts/startup-test.mjs
node scripts/check-framework-cache.mjs
```

Set `SYLLABITS_BASE_URL` to test a deployed preview. Set `SYLLABITS_BROWSERS` to
`chromium,firefox,webkit` to check all three engines after installing them. Use
`--positive-only` for a passive production smoke test. If the app hangs, check
the console for a blocked import map and the network log for a `dotnet.js` 404.
Compare `node scripts/csp-importmap-hash.mjs <served-index.html>` with the hash
in the response's `Content-Security-Policy` header.

The PR workflow checks local startup on every PR and runs a Vercel preview check
on same-repository PRs when `VERCEL_TOKEN`, `VERCEL_ORG_ID`, and `VERCEL_PROJECT_ID`
are configured as repository secrets. For protected previews, configure the
optional `VERCEL_AUTOMATION_BYPASS_SECRET` with Vercel's Protection Bypass for
Automation value. Disable the Vercel Toolbar on previews used by the smoke
test if Vercel injects its external feedback script. Require the CI check before
merging. The separate CLI deploy
workflow checks a preview of the same artifact before deploying production.
If Vercel Git integration is also set to deploy production automatically, use
the pre-merge CI check to gate that path or make the CLI workflow the sole
production deployer.

## Browser support

| Browser | Audio/file/notes | MediaRecorder | Web Speech |
| --- | --- | --- | --- |
| Chrome / Edge | Supported | Supported | Supported (browser availability applies) |
| Safari | Supported on current releases | Supported; format varies | Partial and OS-dependent |
| Firefox | Supported | Supported | Not generally available; clear fallback shown |

HEIC whiteboards work only where `createImageBitmap` can decode HEIC. Mermaid,
Markdown, cards, and IndexedDB do not require a network connection after load.

## Privacy, storage, and limitations

Data belongs to the browser profile and origin. Private browsing, site-data
cleanup, storage eviction, or switching domains can make it unavailable. The
Settings page reports the browser quota and provides export/import. Exports
encode Blobs only for transport; IndexedDB never stores audio/images as base64.

Live Web Speech recognition may use a browser vendor service. While recording,
the AudioDock and newly created blocks use a monotonic clock that starts with
MediaRecorder. Playback uses the saved audio's playhead. Live transcript and
exam-hint timestamps are estimates because Web Speech does not provide word
timings. Each phrase uses its first interim result, with a 0.4-second latency
adjustment. A phrase with only a final result uses that result's arrival time.
Uploaded audio is transcribed locally using about 64 MB of model and runtime
assets, which are loaded when transcription starts. Large one-file
exports are memory-intensive, Mermaid PNG export is not included (SVG is), and
the optional loop-marker, shortcut, and Pomodoro enhancements are not enabled.

## Commit convention

Every subject follows Conventional Commits 1.0.0. The repository hook validates
allowed types and a 72-character subject. See `docs/CONTRIBUTING.md`.

The referenced visual mockup image was not present in the supplied attachment;
the written visual specification was therefore treated as authoritative. See
`docs/design/README.md` for the implemented tokens and conventions.
