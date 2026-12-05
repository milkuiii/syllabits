let recognition;
let shouldRestart = false;
export function supported() { return !!(window.SpeechRecognition || window.webkitSpeechRecognition); }
export function start(callback) {
  const Recognition = window.SpeechRecognition || window.webkitSpeechRecognition;
  if (!Recognition) return false;
  recognition = new Recognition(); recognition.continuous = true; recognition.interimResults = true; recognition.lang = document.documentElement.lang || 'en-US';
  recognition.onresult = (event) => { for (let i = event.resultIndex; i < event.results.length; i++) { const result = event.results[i]; callback.invokeMethodAsync('SpeechResult', result[0].transcript.trim(), result.isFinal); } };
  recognition.onerror = (event) => callback.invokeMethodAsync('SpeechError', event.error);
  recognition.onend = () => { if (shouldRestart) { try { recognition.start(); } catch { } } };
  shouldRestart = true; recognition.start(); return true;
}
export function stop() { shouldRestart = false; recognition?.stop(); recognition = undefined; }
