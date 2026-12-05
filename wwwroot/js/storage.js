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
