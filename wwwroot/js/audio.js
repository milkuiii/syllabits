import { getBlob, putBlob } from './storage.js';

const recordings = new WeakMap();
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
    const done = () => {
      clearTimeout(timeout);
      audio.removeEventListener('durationchange', done);
      audio.removeEventListener('timeupdate', done);
      audio.currentTime = 0;
      resolve();
    };
    const timeout = setTimeout(done, 1200);
    audio.addEventListener('durationchange', done);
    audio.addEventListener('timeupdate', done);
    audio.currentTime = Number.MAX_SAFE_INTEGER;
  });
  return Number.isFinite(audio.duration) ? audio.duration : 0;
}

export async function initialize(audio, callback) {
  const reportTime = () => callback.invokeMethodAsync('AudioTimeChanged', audio.currentTime,
    Number.isFinite(audio.duration) ? audio.duration : null, audio.paused);
  audio.addEventListener('timeupdate', reportTime);
  audio.addEventListener('play', reportTime);
  audio.addEventListener('pause', reportTime);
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

export async function startRecording(audio, callback) {
  if (!navigator.mediaDevices?.getUserMedia || !window.MediaRecorder) throw new Error('Audio recording is not supported in this browser.');
  const job = { chunks: [] };
  recordings.set(audio, job);
  try {
    job.stream = await navigator.mediaDevices.getUserMedia({ audio: true });
    if (recordings.get(audio) !== job) throw new Error('Recording was canceled.');

    const mimeType = ['audio/webm;codecs=opus', 'audio/ogg;codecs=opus'].find((type) => MediaRecorder.isTypeSupported(type)) || '';
    const recorder = job.recorder = new MediaRecorder(job.stream, mimeType ? { mimeType } : undefined);
    recorder.addEventListener('dataavailable', (event) => { if (event.data.size) job.chunks.push(event.data); });
    job.stopped = new Promise(resolve => recorder.addEventListener('stop', () => {
      job.stoppedAt = performance.now();
      clearInterval(job.timer);
      releaseMicrophone(job);
      resolve();
    }, { once: true }));

    await new Promise((resolve, reject) => {
      const fail = event => reject(event.error || new Error('Audio recording could not start.'));
      recorder.addEventListener('error', fail, { once: true });
      recorder.addEventListener('start', () => {
        recorder.removeEventListener('error', fail);
        job.startedAt = performance.now();
        audio.pause();
        if (recordings.get(audio) === job) {
          job.timer = setInterval(() => {
            callback.invokeMethodAsync('RecordingTimeChanged', getRecordingElapsedSeconds(audio))
              .catch(() => clearInterval(job.timer));
          }, 250);
        }
        resolve();
      }, { once: true });
      recorder.start(1000);
    });
  } catch (error) {
    releaseMicrophone(job);
    if (recordings.get(audio) === job) recordings.delete(audio);
    throw error;
  }
}

export function getRecordingElapsedSeconds(audio) {
  return elapsedSeconds(recordings.get(audio));
}

export function getRecordingClock(audio) {
  const job = recordings.get(audio);
  return () => elapsedSeconds(job);
}

function elapsedSeconds(job) {
  if (job?.startedAt == null) return 0;
  return Math.max(0, ((job.stoppedAt ?? performance.now()) - job.startedAt) / 1000);
}

function releaseMicrophone(job) {
  job.stream?.getTracks().forEach(track => track.stop());
}

export async function stopRecording(audio, blobId) {
  const job = recordings.get(audio);
  if (!job?.recorder) return null;

  try {
    if (job.recorder.state !== 'inactive') job.recorder.stop();
    await job.stopped;
    if (recordings.get(audio) !== job) return null;

    const blob = new Blob(job.chunks, { type: job.recorder.mimeType || 'audio/webm' });
    replaceUrl(audio, blob);
    const duration = await seekableDuration(audio);
    audio.currentTime = 0;
    await putBlob(blobId, blob, { mimeType: blob.type, duration });
    return { blobId, duration, mimeType: blob.type };
  } finally {
    if (recordings.get(audio) === job) recordings.delete(audio);
  }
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
  const job = recordings.get(audio);
  if (job) {
    recordings.delete(audio);
    clearInterval(job.timer);
    if (job.recorder && job.recorder.state !== 'inactive') job.recorder.stop();
    releaseMicrophone(job);
  }
}
