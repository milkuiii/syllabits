import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import test from 'node:test';
import { applyCspHash } from './apply-csp-hash.mjs';
import { hashImportMap } from './csp-importmap-hash.mjs';

const expected = text => "'sha256-" + createHash('sha256').update(text).digest('base64') + "'";
const lf = '\n  {"imports": {}}\n';
const map = text => '<script type="importmap">' + text + '</script>';

test('hashes the exact LF content, including leading and trailing whitespace', () => {
  assert.equal(hashImportMap(map(lf)), expected(lf));
  assert.notEqual(hashImportMap(map(lf)), expected(lf.trim()));
});

test('normalizes CRLF and lone CR the same way as HTML parsing', () => {
  assert.equal(hashImportMap(map(lf.replaceAll('\n', '\r\n'))), expected(lf));
  assert.equal(hashImportMap(map(lf.replaceAll('\n', '\r'))), expected(lf));
});

test('reads HTML attributes in any order and ignores inert script markup', () => {
  const html = '<!-- ' + map('{}') + ' --><template>' + map('{}') + '</template>'
    + '<script data-value=">"\n TYPE = \'IMPORTMAP\' >' + lf + '</script>';
  assert.equal(hashImportMap(html), expected(lf));
});

test('fails for missing, duplicate, empty or unclosed inline import maps', () => {
  assert.throws(() => hashImportMap('<script src="ignored" type="importmap">ignored</script>'), /found 0/);
  assert.throws(() => hashImportMap(map('{}') + map('{}')), /found 2/);
  assert.throws(() => hashImportMap(map('\n ')), /empty/);
  assert.throws(() => hashImportMap('<script type="importmap">{}'), /no closing tag/);
});

test('changes only script-src, replacing a stale hash idempotently', () => {
  const previous = expected('{}');
  const current = expected(lf);
  const base = "default-src 'self'; script-src 'self' 'wasm-unsafe-eval' ; style-src 'self'";
  const updated = base.replace("'wasm-unsafe-eval'", "'wasm-unsafe-eval' " + current);
  assert.equal(applyCspHash(base, current), updated);
  assert.equal(applyCspHash(updated, current), updated);
  assert.equal(applyCspHash(updated.replace(current, previous), current), updated);
});
