import { getBlob, putBlob } from './storage.js';

let recorder;
let stream;
let chunks = [];
const objectUrls = new WeakMap();

function replaceUrl(audio, blob) {
  const previousUrl = objectUrls.get(audio);
  if (previousUrl) URL.revokeObjectURL(previousUrl);
  const objectUrl = URL.createObjectURL(blob);
  objectUrls.set(audio, objectUrl);
  audio.src = objectUrl;
}

async function seekableDuration(audio) {
  await new Promise((resolve, reject) => {
    if (audio.readyState >= 1) return resolve();
    audio.addEventListener('loadedmetadata', resolve, { once: true });
    audio.addEventListener('error', () => reject(new Error('The audio file could not be decoded.')), { once: true });
  });
  if (Number.isFinite(audio.duration)) return audio.duration;
  await new Promise((resolve) => {
    const done = () => { audio.currentTime = 0; resolve(); };
    audio.addEventListener('durationchange', done, { once: true });
    audio.addEventListener('timeupdate', done, { once: true });
    audio.currentTime = Number.MAX_SAFE_INTEGER;
    setTimeout(done, 1200);
  });
  return Number.isFinite(audio.duration) ? audio.duration : 0;
}

export async function initialize(audio, callback) {
  audio.addEventListener('timeupdate', () => callback.invokeMethodAsync('AudioTimeChanged', audio.currentTime, audio.duration || 0, audio.paused));
  audio.addEventListener('play', () => callback.invokeMethodAsync('AudioTimeChanged', audio.currentTime, audio.duration || 0, false));
  audio.addEventListener('pause', () => callback.invokeMethodAsync('AudioTimeChanged', audio.currentTime, audio.duration || 0, true));
}

export async function loadStream(audio, streamReference, mimeType, blobId) {
  const bytes = await streamReference.arrayBuffer();
  const blob = new Blob([bytes], { type: mimeType || 'audio/webm' });
  replaceUrl(audio, blob);
  const duration = await seekableDuration(audio);
  await putBlob(blobId, blob, { mimeType: blob.type, duration });
  return { blobId, duration, mimeType: blob.type };
}

export async function loadStored(audio, blobId) {
  const record = await getBlob(blobId);
  if (!record?.blob) return null;
  replaceUrl(audio, record.blob);
  const duration = await seekableDuration(audio);
  return { blobId, duration, mimeType: record.mimeType || record.blob.type };
}

export async function startRecording() {
  if (!navigator.mediaDevices?.getUserMedia || !window.MediaRecorder) throw new Error('Audio recording is not supported in this browser.');
  stream = await navigator.mediaDevices.getUserMedia({ audio: true });
  chunks = [];
  const mimeType = ['audio/webm;codecs=opus', 'audio/ogg;codecs=opus'].find((type) => MediaRecorder.isTypeSupported(type)) || '';
  recorder = new MediaRecorder(stream, mimeType ? { mimeType } : undefined);
  recorder.addEventListener('dataavailable', (event) => { if (event.data.size) chunks.push(event.data); });
  recorder.start(1000);
}

export async function stopRecording(audio, blobId) {
  if (!recorder || recorder.state === 'inactive') return null;
  const complete = new Promise((resolve) => recorder.addEventListener('stop', resolve, { once: true }));
  recorder.stop();
  await complete;
  stream?.getTracks().forEach((track) => track.stop());
  const blob = new Blob(chunks, { type: recorder.mimeType || 'audio/webm' });
  replaceUrl(audio, blob);
  const duration = await seekableDuration(audio);
  await putBlob(blobId, blob, { mimeType: blob.type, duration });
  recorder = undefined;
  chunks = [];
  return { blobId, duration, mimeType: blob.type };
}

export function toggle(audio) { return audio.paused ? audio.play() : (audio.pause(), Promise.resolve()); }
export function seek(audio, seconds, play = false) { audio.currentTime = Math.max(0, Math.min(seconds, audio.duration || seconds)); if (play) return audio.play(); }
export function skip(audio, delta) { audio.currentTime = Math.max(0, Math.min((audio.currentTime || 0) + delta, audio.duration || Infinity)); }
export function speed(audio, value) { audio.playbackRate = value; }
export function clear(audio) {
  audio.pause();
  const objectUrl = objectUrls.get(audio);
  if (objectUrl) URL.revokeObjectURL(objectUrl);
  objectUrls.delete(audio);
  audio.removeAttribute('src');
  audio.load();
}
export function dispose(audio) {
  audio.pause();
  const objectUrl = objectUrls.get(audio);
  if (objectUrl) URL.revokeObjectURL(objectUrl);
  objectUrls.delete(audio);
  stream?.getTracks().forEach((track) => track.stop());
}
