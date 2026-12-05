const databaseName = 'syllabits';
const version = 1;
let databasePromise;

function openDatabase() {
  databasePromise ??= new Promise((resolve, reject) => {
    const request = indexedDB.open(databaseName, version);
    request.onupgradeneeded = () => {
      const db = request.result;
      for (const store of ['courses', 'sessions', 'cards', 'blobs']) {
        if (!db.objectStoreNames.contains(store)) db.createObjectStore(store, { keyPath: 'id' });
      }
      if (!db.objectStoreNames.contains('settings')) db.createObjectStore('settings');
    };
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
  });
  return databasePromise;
}

function requestResult(request) {
  return new Promise((resolve, reject) => {
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
  });
}

export async function all(storeName) {
  const db = await openDatabase();
  return requestResult(db.transaction(storeName, 'readonly').objectStore(storeName).getAll());
}

export async function get(storeName, id) {
  const db = await openDatabase();
  return requestResult(db.transaction(storeName, 'readonly').objectStore(storeName).get(id));
}

export async function put(storeName, value) {
  const db = await openDatabase();
  await requestResult(db.transaction(storeName, 'readwrite').objectStore(storeName).put(value));
}

export async function remove(storeName, id) {
  const db = await openDatabase();
  await requestResult(db.transaction(storeName, 'readwrite').objectStore(storeName).delete(id));
}

export async function getSetting(key) {
  const db = await openDatabase();
  return requestResult(db.transaction('settings', 'readonly').objectStore('settings').get(key));
}

export async function putSetting(key, value) {
  const db = await openDatabase();
  await requestResult(db.transaction('settings', 'readwrite').objectStore('settings').put(value, key));
}

export async function estimate() {
  const result = await navigator.storage?.estimate?.();
  return { usage: result?.usage || 0, quota: result?.quota || 0 };
}

export async function putBlob(id, blob, metadata = {}) {
  await put('blobs', { id, blob, ...metadata });
}

export async function getBlob(id) {
  return get('blobs', id);
}

function blobToDataUrl(blob) { return new Promise((resolve, reject) => { const reader = new FileReader(); reader.onload = () => resolve(reader.result); reader.onerror = () => reject(reader.error); reader.readAsDataURL(blob); }); }
export async function exportData() {
  const [courses, sessions, cards, profile, blobRecords] = await Promise.all([all('courses'), all('sessions'), all('cards'), getSetting('profile'), all('blobs')]);
  const blobs = await Promise.all(blobRecords.map(async ({ blob, ...metadata }) => ({ ...metadata, data: await blobToDataUrl(blob) })));
  const payload = JSON.stringify({ format: 'syllabits', version: 1, exportedAt: new Date().toISOString(), courses, sessions, cards, profile, blobs });
  const url = URL.createObjectURL(new Blob([payload], { type: 'application/json' })); const link = document.createElement('a'); link.href = url; link.download = `syllabits-${new Date().toISOString().slice(0, 10)}.json`; link.click(); URL.revokeObjectURL(url);
}
export async function importData(streamReference) {
  const bytes = await streamReference.arrayBuffer(); const payload = JSON.parse(new TextDecoder().decode(bytes));
  if (payload.format !== 'syllabits' || payload.version !== 1) throw new Error('This is not a supported Syllabits export.');
  for (const value of payload.courses || []) await put('courses', value); for (const value of payload.sessions || []) await put('sessions', value); for (const value of payload.cards || []) await put('cards', value); if (payload.profile) await putSetting('profile', payload.profile);
  for (const value of payload.blobs || []) { const response = await fetch(value.data); const blob = await response.blob(); const { data, ...metadata } = value; await putBlob(value.id, blob, metadata); }
  return { courses: payload.courses?.length || 0, sessions: payload.sessions?.length || 0, blobs: payload.blobs?.length || 0 };
}
