# Architecture

## Runtime shape

Syllabits is a standalone Blazor WebAssembly application. Vercel serves the
published `wwwroot` directory and rewrites non-file routes to `index.html`.
There is no server-side interactivity and no application backend.

The layout owns the responsive sidebar, top bar, mobile navigation, and dark
theme. Pages compose small Razor components. `SessionState` broadcasts the
current playhead so a newly created block captures exactly one elapsed-second
value. Business rules remain C# services registered in `Program.cs`.

## Data flow

1. A page asks `IStorageService` for courses, sessions, cards, or the profile.
2. The C# wrapper imports `wwwroot/js/storage.js` and calls a narrow IndexedDB
   operation. Metadata is structured-cloned JSON; media uses actual `Blob`s.
3. A workspace mutation updates the C# session object and immediately or
   debounced saves the record.
4. Dashboard and concept services derive views from stored records; no second
   authoritative index is persisted.

Export temporarily converts Blob values to data URLs inside a downloaded JSON
envelope. Import converts those values back to Blobs before IndexedDB writes.

## JavaScript boundary

ES modules exist only for browser capabilities unavailable or impractical in
Blazor: IndexedDB, MediaRecorder/audio elements, Web Speech, file/Blob and image
handling, Mermaid rendering/export, text selection, and theme persistence.
Each module is wrapped by a C# interface. Scheduling, phrase detection, concept
parsing, dashboard aggregation, models, and navigation decisions stay in C#.

Audio loads run a seek-to-end duration repair when MediaRecorder produces
`Infinity`, both immediately and after a stored Blob is restored. Note badges
therefore call the same seek/play path for imported and recorded audio.

## Safety and trimming

Markdig produces HTML, then HtmlSanitizer removes active content before Blazor
renders it as markup. Mermaid runs with `securityLevel: strict`. The CSP only
allows same-origin scripts/assets plus WebAssembly evaluation and local Blob
media. JSON-serialized domain types are listed in `AppJsonContext` for a
trim-aware Release build.

## Design conventions

Tailwind scans Razor, C#, and `index.html`. Brand colors, Poppins, rounded
radii, and soft shadows are tokens in `tailwind.config.js`; components do not
carry independent hard-coded palettes. `surface-card`, `pill`, `field`, and
`brand-gradient` are the shared primitives. Cards use `rounded-3xl`, controls
are pill/circular, active navigation is white on the purple gradient, and all
interactive elements receive a visible `brand-600` focus ring.

Desktop uses a two-column shell and dashboard main/right-rail grid. Tablet uses
an icon rail. Mobile uses full-bleed content and a bottom navigation bar. The
AudioDock wraps controls and keeps the scrubber flexible for a 360 px viewport.
