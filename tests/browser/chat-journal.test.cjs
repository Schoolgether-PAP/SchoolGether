const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');

const source = fs.readFileSync('src/Clients/SchoolGether.Web/wwwroot/chat.js', 'utf8');
const scope = 'https://api.test/|2|7';
function storage() {
  const entries = new Map();
  return {
    getItem: key => entries.get(key) ?? null,
    setItem: (key, value) => entries.set(key, String(value)),
    removeItem: key => entries.delete(key),
  };
}
async function tab(localStorage, sessionStorage) {
  const context = vm.createContext({ localStorage, sessionStorage });
  const module = new vm.SourceTextModule(source, { context });
  await module.link(() => { throw new Error('Unexpected import'); });
  await module.evaluate();
  return module.namespace;
}

test('another tab completing its operation cannot erase this tab frozen operation after reload', async () => {
  const shared = storage(), sessionA = storage(), sessionB = storage();
  const a = await tab(shared, sessionA), b = await tab(shared, sessionB);
  const first = JSON.stringify({ Key: 'key-a', Text: 'Primeiro texto' });
  const second = JSON.stringify({ Key: 'key-b', Text: 'Segundo texto' });
  a.savePending(scope, first);
  b.savePending(scope, second);
  b.clearPending(scope);
  const reloadedA = await tab(shared, sessionA), reloadedB = await tab(shared, sessionB);
  assert.equal(reloadedA.loadPending(scope), first);
  assert.equal(reloadedB.loadPending(scope), null);
});

test('another tab uncertain request cannot replace this tab key or text', async () => {
  const shared = storage(), sessionA = storage(), sessionB = storage();
  const a = await tab(shared, sessionA), b = await tab(shared, sessionB);
  a.savePending(scope, 'key-a and frozen text');
  b.savePending(scope, 'key-b and other text');
  assert.equal((await tab(shared, sessionA)).loadPending(scope), 'key-a and frozen text');
  assert.equal((await tab(shared, sessionB)).loadPending(scope), 'key-b and other text');
});

test('reload and same-tab reentry preserve independent account and API scopes', async () => {
  const shared = storage(), session = storage();
  let a = await tab(shared, session);
  const otherAccount = 'https://api.test/|2|8', otherApi = 'https://api-b.test/|2|7';
  a.savePending(scope, 'actor7'); a.savePending(otherAccount, 'actor8'); a.savePending(otherApi, 'apiB');
  a = await tab(shared, session); a.clearPending(otherAccount);
  assert.equal(a.loadPending(scope), 'actor7');
  assert.equal(a.loadPending(otherAccount), null);
  assert.equal(a.loadPending(otherApi), 'apiB');
});
