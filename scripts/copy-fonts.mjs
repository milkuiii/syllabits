import { copyFile, mkdir } from 'node:fs/promises';
const weights = [400, 500, 600, 700];
await mkdir(new URL('../wwwroot/fonts/', import.meta.url), { recursive: true });
await Promise.all(weights.map((weight) => copyFile(new URL(`../node_modules/@fontsource/poppins/files/poppins-latin-${weight}-normal.woff2`, import.meta.url), new URL(`../wwwroot/fonts/poppins-${weight}.woff2`, import.meta.url))));
await mkdir(new URL('../wwwroot/vendor/', import.meta.url), { recursive: true });
await copyFile(new URL('../node_modules/mermaid/dist/mermaid.min.js', import.meta.url), new URL('../wwwroot/vendor/mermaid.min.js', import.meta.url));
await import('./copy-transcription-assets.mjs');
