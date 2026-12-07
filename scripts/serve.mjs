import { createServer } from 'node:http';
import { readFile } from 'node:fs/promises';
import { extname, resolve, sep } from 'node:path';
import { pathToFileURL } from 'node:url';
import { resolveDeploymentRoute } from './apply-csp-hash.mjs';

const types = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'application/javascript; charset=utf-8',
  '.mjs': 'application/javascript; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.wasm': 'application/wasm',
  '.json': 'application/json',
  '.woff2': 'font/woff2',
  '.png': 'image/png',
  '.svg': 'image/svg+xml',
};

export async function startPreview(output = '.vercel/output', port = 0) {
  const config = JSON.parse(await readFile(resolve(output, 'config.json'), 'utf8'));
  const root = resolve(output, 'static');
  async function readAsset(path) {
    const file = resolve(root, '.' + path);
    if (!file.startsWith(root + sep)) return null;
    return readFile(file).catch(error => {
      if (!['ENOENT', 'EISDIR', 'ENOTDIR'].includes(error.code)) throw error;
      return null;
    });
  }

  const server = createServer(async (request, response) => {
    if (request.method !== 'GET' && request.method !== 'HEAD') {
      response.writeHead(405, { Allow: 'GET, HEAD' }).end();
      return;
    }
    try {
      const path = decodeURIComponent(new URL(request.url, 'http://localhost').pathname);
      const asset = await readAsset(path);
      const { file, headers, status } = resolveDeploymentRoute(config, path, asset !== null);
      const body = file === path ? asset : file && await readAsset(file);
      response.writeHead(body ? status : status >= 400 ? status : 404, {
        'Content-Type': body ? types[extname(file)] ?? 'application/octet-stream' : 'text/plain; charset=utf-8',
        ...headers,
      });
      response.end(request.method === 'HEAD' ? undefined : body ?? 'Not found');
    } catch (error) {
      console.error('Preview request failed:', error.message);
      response.writeHead(500).end('Preview request failed');
    }
  });
  await new Promise((ready, reject) => {
    server.once('error', reject).listen(port, '127.0.0.1', ready);
  });
  return {
    url: 'http://127.0.0.1:' + server.address().port + '/',
    close: () => new Promise((done, reject) => server.close(error => error ? reject(error) : done())),
  };
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  try {
    const { url } = await startPreview(process.argv[2], Number(process.argv[3] ?? 4173));
    console.log('Syllabits preview: ' + url);
  } catch (error) {
    console.error('Preview failed: ' + error.message + '. Generate Build Output first with node scripts/apply-csp-hash.mjs.');
    process.exitCode = 1;
  }
}
