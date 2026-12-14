const { test } = require('node:test');
const assert = require('node:assert/strict');
const vm = require('node:vm');
const fs = require('node:fs');
const path = require('node:path');
const source = fs.readFileSync(path.join(__dirname, '../src/Clients/SchoolGether.Web/wwwroot/preferences.js'), 'utf8');

function preferences(saved = '{}', blocked = false) {
  const control = { dataset: {}, querySelector: () => select };
  const select = { value: '' };
  const root = { dataset: {}, style: {} };
  const listeners = {};
  const media = { matches: false, addEventListener: (_, fn) => { media.changed = fn; } };
  const context = {
    document: { documentElement: root, querySelectorAll: () => [control], addEventListener: () => {} },
    matchMedia: () => media,
    localStorage: {
      getItem: () => { if (blocked) throw Error('unavailable'); return saved; },
      setItem: (_, value) => { if (blocked) throw Error('unavailable'); saved = value; }
    },
    addEventListener: (name, fn) => { listeners[name] = fn; },
    window: {}
  };
  vm.runInNewContext(source, context);
  return { api: context.window.saguiPreferences, root, control, select, media, listeners };
}

test('icon and native selector follow the saved and selected preference', () => {
  const p = preferences('{"theme":"dark"}');
  assert.equal(p.control.dataset.preference, 'dark');
  assert.equal(p.select.value, 'dark');
  p.api.setTheme('light');
  assert.equal(p.control.dataset.preference, 'light');
  assert.equal(p.root.dataset.theme, 'light');
});

test('automatic icon remains automatic while resolved theme follows system', () => {
  const p = preferences();
  p.media.matches = true;
  p.media.changed();
  assert.equal(p.root.dataset.theme, 'dark');
  assert.equal(p.control.dataset.preference, 'system');
});

test('icon synchronises across tabs and works with unavailable storage', () => {
  const p = preferences('{}', true);
  p.api.setTheme('dark');
  assert.equal(p.control.dataset.preference, 'dark');
  p.listeners.storage({ key: 'saguilearn.appearance', newValue: '{"theme":"light"}' });
  assert.equal(p.control.dataset.preference, 'light');
});
