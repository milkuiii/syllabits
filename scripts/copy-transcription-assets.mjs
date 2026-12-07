import { copyFile, mkdir, rename, stat, writeFile } from 'node:fs/promises';

const runtime = new URL('../node_modules/@huggingface/transformers/dist/', import.meta.url);
const vendor = new URL('../wwwroot/vendor/transcription/', import.meta.url);
const model = new URL('models/whisper-tiny/', vendor);
const revision = '5332fcc35e32a33b86612b9a57a89be7906102b1';
const source = `https://huggingface.co/Xenova/whisper-tiny/resolve/${revision}/`;
const files = [
  'config.json', 'generation_config.json', 'preprocessor_config.json',
  'tokenizer.json', 'tokenizer_config.json',
  'onnx/encoder_model_quantized.onnx', 'onnx/decoder_model_merged_quantized.onnx',
];

await mkdir(new URL('onnx/', model), { recursive: true });
await Promise.all([
  ...['transformers.min.js', 'ort-wasm-simd-threaded.jsep.mjs', 'ort-wasm-simd-threaded.jsep.wasm']
    .map(file => copyFile(new URL(file, runtime), new URL(file, vendor))),
  ...files.map(async file => {
    const target = new URL(file, model);
    if (await stat(target).then(info => info.size > 0, () => false)) return;
    const response = await fetch(new URL(file, source), { signal: AbortSignal.timeout(180000) });
    if (!response.ok) throw new Error(`Could not download transcription asset ${file}: HTTP ${response.status}`);
    const temporary = new URL(`${file}.partial`, model);
    await writeFile(temporary, new Uint8Array(await response.arrayBuffer()));
    await rename(temporary, target);
  }),
]);
