import { getBlob, putBlob } from './storage.js';
let urls = new Set();
function setImage(element, blob) { const url = URL.createObjectURL(blob); urls.add(url); element.src = url; }
export async function loadStream(element, streamReference, mimeType, blobId, maxDimension) {
  const bytes = await streamReference.arrayBuffer(); const source = new Blob([bytes], { type: mimeType }); const bitmap = await createImageBitmap(source); const scale = Math.min(1, maxDimension / Math.max(bitmap.width, bitmap.height));
  const canvas = document.createElement('canvas'); canvas.width = Math.round(bitmap.width * scale); canvas.height = Math.round(bitmap.height * scale); canvas.getContext('2d').drawImage(bitmap, 0, 0, canvas.width, canvas.height); bitmap.close();
  const blob = await new Promise((resolve) => canvas.toBlob(resolve, mimeType === 'image/png' ? 'image/png' : 'image/jpeg', .86)); await putBlob(blobId, blob, { mimeType: blob.type }); setImage(element, blob); return blobId;
}
export async function loadStored(element, blobId) { const record = await getBlob(blobId); if (!record?.blob) return false; setImage(element, record.blob); return true; }
export function dispose() { urls.forEach(URL.revokeObjectURL); urls.clear(); }
