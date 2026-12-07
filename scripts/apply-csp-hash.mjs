import { cp, lstat, mkdir, readFile, readdir, realpath, rm, writeFile } from 'node:fs/promises';
import { isAbsolute, join, relative, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { hashPublishedImportMap } from './csp-importmap-hash.mjs';

export const fingerprintedFrameworkFile = /\.[a-z0-9]{10}\.(?:js|mjs|wasm|json|dat|dll|pdb)(?:\.(?:br|gz))?$/;
export const immutable = 'public, max-age=31536000, immutable';
const cspHeader = 'Content-Security-Policy';
const escapeRegex = value => value.replace(/[.*+?^$\x7b\x7d()|[\]\\]/g, '\\$&');

export function applyCspHash(policy, hash) {
  if (!/^'sha256-[A-Za-z0-9+/]{43}='$/.test(hash)) throw new Error('Invalid import-map SHA-256 hash');
  const directives = [...policy.matchAll(/(?:^|;)[ \t]*script-src(?=[ \t;]|$)([^;]*)/gi)];
  if (directives.length !== 1) throw new Error('Expected one script-src directive');
  const [directive] = directives;
  const sources = directive[1];
  const oldHashes = [...sources.matchAll(/(?<=\s)'sha256-[^'\s]+'(?=\s|$)/g)];
  if (oldHashes.length > 1) throw new Error('Ambiguous script-src: expected at most one existing SHA-256 hash');
  const updated = oldHashes.length
    ? sources.replace(oldHashes[0][0], hash)
    : sources.replace(/[ \t]*$/, whitespace => ' ' + hash + whitespace);
  const offset = directive.index + directive[0].length - sources.length;
  return policy.slice(0, offset) + updated + policy.slice(offset + sources.length);
}

export async function frameworkFiles(root) {
  const directory = join(root, '_framework');
  return (await readdir(directory, { recursive: true, withFileTypes: true }))
    .filter(entry => entry.isFile())
    .map(entry => relative(directory, join(entry.parentPath, entry.name)).replaceAll('\\', '/'))
    .sort();
}

export async function buildOutputConfig(root) {
  const hash = await hashPublishedImportMap(join(root, 'index.html'));
  const routes = JSON.parse(await readFile(new URL('./deployment-routes.json', import.meta.url), 'utf8'));
  const security = routes.find(route => route.headers?.[cspHeader]).headers;
  const before = security[cspHeader];
  const after = applyCspHash(before, hash);
  security[cspHeader] = after;

  const files = (await frameworkFiles(root)).filter(file => fingerprintedFrameworkFile.test(file));
  if (!files.length) throw new Error('No fingerprinted files found in the published _framework directory');
  const cacheRoutes = [];
  // Keep each regex short and match only files that were actually published.
  for (let index = 0; index < files.length; index += 15) {
    const names = files.slice(index, index + 15).map(escapeRegex).join('|');
    cacheRoutes.push({ src: '^/_framework/(?:' + names + ')$', headers: { 'Cache-Control': immutable }, continue: true, caseSensitive: true });
  }
  const safeDefault = {
    src: '^/_framework/(?!.*' + fingerprintedFrameworkFile.source + ').*$',
    headers: { 'Cache-Control': 'no-cache' },
    continue: true,
  };
  const filesystemIndex = routes.findIndex(route => route.handle === 'filesystem');
  routes.splice(filesystemIndex, 0, safeDefault, ...cacheRoutes);
  return { config: { version: 3, routes }, before, after };
}

function isWithin(parent, child) {
  const path = relative(parent, child);
  return path === '' || (!isAbsolute(path) && !/^\.\.(?:[/\\]|$)/.test(path));
}

export async function writeBuildOutput(root, destination) {
  const source = await realpath(root);
  await mkdir(destination, { recursive: true });
  const target = await realpath(destination);
  if (isWithin(source, target) || isWithin(target, source)) {
    throw new Error('Published files and Vercel output must be in separate directories');
  }
  const { config, before, after } = await buildOutputConfig(source);
  const staticRoot = join(target, 'static');
  const existing = await lstat(staticRoot).catch(error => {
    if (error.code !== 'ENOENT') throw error;
  });
  if (existing && (existing.isSymbolicLink() || !isWithin(target, await realpath(staticRoot)))) {
    throw new Error('Refusing to replace static output outside the Vercel output directory');
  }
  const configFile = join(target, 'config.json');
  // An interrupted copy must not leave a deployable configuration.
  await rm(configFile, { force: true });
  if (existing) await rm(staticRoot, { recursive: true });
  await cp(source, staticRoot, { recursive: true });
  await writeFile(configFile, JSON.stringify(config, null, 2) + '\n', { flag: 'wx' });
  console.log('- ' + cspHeader + ': ' + before);
  console.log('+ ' + cspHeader + ': ' + after);
}

export function resolveDeploymentRoute(config, path, fileExists) {
  const headers = {};
  for (const route of config.routes) {
    if (route.handle === 'filesystem') {
      if (fileExists) return { file: path, headers, status: 200 };
      continue;
    }
    if (!new RegExp(route.src, route.caseSensitive ? '' : 'i').test(path)) continue;
    Object.assign(headers, route.headers);
    if (!route.continue) return { file: route.dest, headers, status: route.status ?? 200 };
  }
  return { headers, status: 404 };
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  try {
    if (process.argv.length > 4) throw new Error('Usage: node scripts/apply-csp-hash.mjs [published-wwwroot] [vercel-output]');
    await writeBuildOutput(resolve(process.argv[2] ?? 'output/wwwroot'), resolve(process.argv[3] ?? '.vercel/output'));
  } catch (error) {
    console.error('Vercel Build Output: ' + error.message);
    process.exitCode = 1;
  }
}
