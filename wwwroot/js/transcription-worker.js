import { env, pipeline } from '../vendor/transcription/transformers.min.js';

const assets = new URL('../vendor/transcription/', import.meta.url);
env.allowRemoteModels = false;
env.allowLocalModels = true;
env.localModelPath = new URL('models/', assets).href;
env.backends.onnx.wasm.wasmPaths = assets.href;
env.backends.onnx.wasm.numThreads = 1;

self.onmessage = async ({ data: samples }) => {
  try {
    const transcribe = await pipeline('automatic-speech-recognition', 'whisper-tiny', {
      device: 'wasm',
      dtype: 'q8',
    });
    const result = await transcribe(samples, {
      return_timestamps: true,
      chunk_length_s: 30,
      stride_length_s: 5,
      task: 'transcribe',
    });
    const duration = samples.length / 16000;
    const phrases = result.chunks
      .filter(chunk => chunk.text.trim() && Number.isFinite(chunk.timestamp[0]))
      .map(chunk => ({
        startSec: Math.max(0, Math.min(chunk.timestamp[0], duration)),
        text: chunk.text.trim(),
      }));
    self.postMessage({ phrases });
  } catch (error) {
    self.postMessage({ error: error.message || 'Local transcription failed.' });
  }
};
