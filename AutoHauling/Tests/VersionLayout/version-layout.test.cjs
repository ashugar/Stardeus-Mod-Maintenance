// Portable package checks. The selector mirrors the exact inspected Core
// ModFilePath directory behavior; it does not execute Core or load a game.
const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const crypto = require('node:crypto');

const packageRoot = path.resolve(process.env.AH_PACKAGE_ROOT || path.join(__dirname, '../..'));
const orders = {
  '0.15': ['CommonPre', '0.15', '0.14', '0.13', '0.12', '0.11', 'CommonPost', ''],
  '1.0': ['CommonPre', '1.0', '0.15', '0.14', '0.13', '0.12', '0.11', 'CommonPost', ''],
};
function select(root, target, relative, directory = true) {
  for (const prefix of orders[target]) {
    const candidate = path.join(root, prefix, relative);
    if (fs.existsSync(candidate) && (directory ? fs.statSync(candidate).isDirectory() : fs.statSync(candidate).isFile()))
      return candidate;
  }
  // Actual ModFilePath returns the final root candidate even when absent;
  // callers then decide whether content exists. It does not merge folders.
  return path.join(root, relative);
}
function fixture(t) {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'ah-version-layout-'));
  t.after(() => {
    assert.equal(path.dirname(path.resolve(root)), path.resolve(os.tmpdir()));
    assert.ok(path.basename(root).startsWith('ah-version-layout-'));
    fs.rmSync(root, { recursive: true, force: true });
  });
  return root;
}
function put(root, relative, contents = 'fixture') {
  const file = path.join(root, relative);
  fs.mkdirSync(path.dirname(file), { recursive: true });
  fs.writeFileSync(file, contents);
}
function ownDll(root, target) {
  const selected = select(root, target, 'Libraries');
  assert.equal(selected, path.join(root, target, 'Libraries'), `${target} inherited an unintended folder`);
  const dlls = fs.readdirSync(selected).filter(name => /\.dll$/i.test(name));
  assert.deepEqual(dlls, ['AutoHauling.dll']);
  const bytes = fs.readFileSync(path.join(selected, dlls[0]));
  assert.equal(bytes.subarray(0, 2).toString('ascii'), 'MZ');
  return crypto.createHash('sha256').update(bytes).digest('hex');
}

test('shared root identity and Workshop cover are retained once', () => {
  const manifest = JSON.parse(fs.readFileSync(path.join(packageRoot, 'ModInfo.json'), 'utf8').replace(/^\uFEFF/, ''));
  assert.equal(manifest.Id, 'AutoHauling');
  assert.equal(manifest.ModVersion, '1.2.2');
  assert.equal(manifest.SteamWorkshop, true);
  assert.ok(manifest.Dependencies.includes('AutoUtilitiesModFramework'));
  assert.equal(fs.readFileSync(path.join(packageRoot, 'SteamWorkshopItemId'), 'utf8').trim(), '3783767356');
  assert.ok(fs.statSync(path.join(packageRoot, 'ModCover.jpg')).size > 0);
  // AH uses directory-based Libraries loading. A future file-level declaration
  // needs its own reviewed selection tests rather than inheriting this result.
  assert.ok(!manifest.DLLFiles || manifest.DLLFiles.length === 0, 'DLLFiles requires explicit new coverage');
  for (const target of Object.keys(orders)) assert.equal(fs.existsSync(path.join(packageRoot, target, 'ModInfo.json')), false);
});

test('both native directory orders select complete distinct own binaries', () => {
  const legacy = ownDll(packageRoot, '0.15');
  const modern = ownDll(packageRoot, '1.0');
  assert.notEqual(legacy, modern, 'separate target builds/metadata must produce distinct artifacts');
  assert.equal(fs.existsSync(path.join(packageRoot, 'Libraries', 'AutoHauling.dll')), false, 'stale root DLL remains');
  assert.equal(fs.existsSync(path.join(packageRoot, 'CommonPre', 'Libraries')), false, 'CommonPre shadows versioned DLLs');
});

test('compatible content is shared without redundant version overrides', () => {
  for (const target of Object.keys(orders)) {
    for (const shared of ['ModCover.jpg', 'Controls.jpg', 'Items.jpg', 'Failures.jpg', 'README.md', 'SteamWorkshopItemId']) {
      assert.ok(fs.statSync(path.join(packageRoot, shared)).size > 0);
      assert.equal(fs.existsSync(path.join(packageRoot, target, shared)), false, `${target}/${shared} is unnecessarily duplicated`);
    }
    for (const absent of ['Definitions', 'Patches', 'Config'])
      assert.equal(fs.existsSync(path.join(packageRoot, target, absent)), false, `unexpected AH gameplay-data override ${target}/${absent}`);
  }
});

test('v0.15 ignores a modern-only override', t => {
  const root = fixture(t); put(root, '1.0/Libraries/AutoHauling.dll'); put(root, 'Libraries/AutoHauling.dll');
  assert.equal(select(root, '0.15', 'Libraries'), path.join(root, 'Libraries'));
  assert.equal(select(root, '1.0', 'Libraries'), path.join(root, '1.0/Libraries'));
});

test('v1 falls back to legacy when the complete modern directory is absent', t => {
  const root = fixture(t); put(root, '0.15/Libraries/AutoHauling.dll'); put(root, 'Libraries/AutoHauling.dll');
  assert.equal(select(root, '1.0', 'Libraries'), path.join(root, '0.15/Libraries'));
});

test('a selected directory is never merged with lower-priority content', t => {
  const root = fixture(t); put(root, '1.0/Libraries/AutoHauling.dll'); put(root, '0.15/Libraries/OldExtra.dll');
  assert.deepEqual(fs.readdirSync(select(root, '1.0', 'Libraries')), ['AutoHauling.dll']);
});

test('CommonPre takes precedence over both versions', t => {
  const root = fixture(t); put(root, 'CommonPre/Libraries/AutoHauling.dll');
  put(root, '1.0/Libraries/AutoHauling.dll'); put(root, '0.15/Libraries/AutoHauling.dll');
  for (const target of Object.keys(orders)) assert.equal(select(root, target, 'Libraries'), path.join(root, 'CommonPre/Libraries'));
});

test('different Config subtrees resolve independently', t => {
  const root = fixture(t); put(root, '1.0/Config/Tunable/a.json'); put(root, 'Config/Traits/Defs/b.json');
  assert.equal(select(root, '1.0', 'Config/Tunable'), path.join(root, '1.0/Config/Tunable'));
  assert.equal(select(root, '1.0', 'Config/Traits/Defs'), path.join(root, 'Config/Traits/Defs'));
});

test('visible empty marker suppresses lower content without a merge', t => {
  const root = fixture(t); put(root, '1.0/Patches/empty.txt'); put(root, '0.15/Patches/legacy.json');
  assert.deepEqual(fs.readdirSync(select(root, '1.0', 'Patches')), ['empty.txt']);
});

test('file-level lookup falls through separately from whole-directory lookup', t => {
  const root = fixture(t); put(root, '1.0/Config/Generation/Names/a.txt'); put(root, '0.15/Config/Generation/Names/b.txt');
  assert.equal(select(root, '1.0', 'Config/Generation/Names/b.txt', false), path.join(root, '0.15/Config/Generation/Names/b.txt'));
});

test('missing content returns the root candidate, not a fictional merged folder', t => {
  const root = fixture(t);
  assert.equal(select(root, '1.0', 'Libraries'), path.join(root, 'Libraries'));
  assert.equal(fs.existsSync(select(root, '1.0', 'Libraries')), false);
});
