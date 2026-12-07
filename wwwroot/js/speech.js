import { getBlob } from './storage.js';
import { getRecordingClock } from './audio.js';

let recognition;
let shouldRestart = false;
export function supported() { return !!(window.SpeechRecognition || window.webkitSpeechRecognition); }
export function start(player, callback) {
  const Recognition = window.SpeechRecognition || window.webkitSpeechRecognition;
  if (!Recognition) return false;
  const recognizer = recognition = new Recognition();
  recognizer.continuous = true;
  recognizer.interimResults = true;
  recognizer.lang = document.documentElement.lang || 'en-US';

  const phraseStarts = new Map();
  const recordingTime = getRecordingClock(player);
  let unfinishedStart;
  recognizer.onresult = (event) => {
    const sample = recordingTime();
    for (let i = event.resultIndex; i < event.results.length; i++) {
      const result = event.results[i];
      const startSec = phraseStarts.get(i) ?? unfinishedStart ?? sample;
      unfinishedStart = undefined;
      if (result.isFinal) phraseStarts.delete(i);
      else phraseStarts.set(i, startSec);
      callback.invokeMethodAsync('SpeechResult', result[0].transcript.trim(), result.isFinal, startSec);
    }
  };
  recognizer.onerror = (event) => callback.invokeMethodAsync('SpeechError', event.error);
  recognizer.onend = () => {
    if (!shouldRestart || recognition !== recognizer) return;
    // A restarted recognizer starts its result indices over.
    unfinishedStart = phraseStarts.values().next().value ?? unfinishedStart;
    phraseStarts.clear();
    try { recognizer.start(); } catch { }
  };
  recognizer.start();
  shouldRestart = true;
  return true;
}
export function stop() {
  const recognizer = recognition;
  shouldRestart = false;
  recognition = undefined;
  if (!recognizer) return;

  // Give a final result queued by stop() time to reach the current recording.
  return new Promise(resolve => {
    const finish = () => {
      clearTimeout(timeout);
      recognizer.removeEventListener('end', finish);
      recognizer.onresult = null;
      recognizer.onerror = null;
      resolve();
    };
    const timeout = setTimeout(finish, 1000);
    recognizer.addEventListener('end', finish, { once: true });
    try { recognizer.stop(); } catch { finish(); }
  });
}

const fileJobs = new WeakMap();
const sampleRate = 16000;

export async function transcribeFile(player, blobId) {
  if (!window.OfflineAudioContext || !window.Worker || !window.WebAssembly) return null;

  let canceled = false;
  let worker;
  let finish;
  fileJobs.set(player, () => {
    canceled = true;
    finish?.(null);
  });

  try {
    const record = await getBlob(blobId);
    if (canceled) return null;
    if (!record?.blob) throw new Error('The stored audio could not be read.');
    const bytes = await record.blob.arrayBuffer();
    if (canceled) return null;
    const context = new OfflineAudioContext(1, 1, sampleRate);
    const decoded = await context.decodeAudioData(bytes);
    if (canceled) return null;

    // Whisper expects mono PCM at 16 kHz.
    const samples = new Float32Array(decoded.length);
    for (let channel = 0; channel < decoded.numberOfChannels; channel++) {
      const input = decoded.getChannelData(channel);
      for (let i = 0; i < samples.length; i++) samples[i] += input[i] / decoded.numberOfChannels;
    }

    worker = new Worker(new URL('./transcription-worker.js', import.meta.url), { type: 'module' });
    return await new Promise((resolve, reject) => {
      finish = resolve;
      worker.onmessage = ({ data }) => {
        if (data.error) reject(new Error(data.error));
        else resolve(data.phrases);
      };
      worker.onerror = () => reject(new Error('The transcription worker could not load. Refresh the app and try again.'));
      worker.onmessageerror = () => reject(new Error('The transcription worker returned unreadable results.'));
      worker.postMessage(samples, [samples.buffer]);
    });
  } catch (error) {
    if (canceled) return null;
    throw error;
  } finally {
    worker?.terminate();
    fileJobs.delete(player);
  }
}

export function cancelFile(player) {
  fileJobs.get(player)?.();
}
