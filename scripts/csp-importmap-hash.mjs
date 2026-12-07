import { createHash } from 'node:crypto';
import { readFile } from 'node:fs/promises';
import { pathToFileURL } from 'node:url';
import { parse } from 'parse5';

export function hashImportMap(html) {
  const document = parse(html, { sourceCodeLocationInfo: true });
  const maps = [];
  function visit(node) {
    if (node.tagName === 'script' && node.namespaceURI === 'http://www.w3.org/1999/xhtml'
      && node.attrs.some(attr => attr.name === 'type' && attr.value.toLowerCase() === 'importmap')
      && !node.attrs.some(attr => attr.name === 'src')) {
      maps.push(node.sourceCodeLocation);
    }
    // Template content is inert and isn't included in childNodes.
    for (const child of node.childNodes ?? []) visit(child);
  }
  visit(document);

  if (maps.length !== 1) {
    throw new Error('Expected exactly one inline import map in published index.html, found ' + maps.length);
  }
  const { startTag, endTag } = maps[0];
  if (!endTag) throw new Error('Inline import map in published index.html has no closing tag');
  const text = html.slice(startTag.endOffset, endTag.startOffset).replace(/\r\n?/g, '\n');
  if (!text.trim()) throw new Error('Inline import map in published index.html is empty');
  return "'sha256-" + createHash('sha256').update(text, 'utf8').digest('base64') + "'";
}

export async function hashPublishedImportMap(file) {
  return hashImportMap(await readFile(file, 'utf8'));
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  try {
    if (process.argv.length !== 3) throw new Error('Usage: node scripts/csp-importmap-hash.mjs <published-index.html>');
    console.log(await hashPublishedImportMap(process.argv[2]));
  } catch (error) {
    console.error('CSP import-map hash: ' + error.message);
    process.exitCode = 1;
  }
}
