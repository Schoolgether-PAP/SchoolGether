const { test } = require('node:test');
const assert = require('node:assert/strict');
const http = require('node:http');
const path = require('node:path');
const { chromium } = require(process.env.PLAYWRIGHT_MODULE || 'playwright');

test('account credentials survive reload and remain scoped to API and account', async () => {
  const server = http.createServer((_, response) => response.end('<!doctype html>'));
  await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
  const browser = await chromium.launch({ headless: true });
  try {
    const page = await browser.newPage();
    await page.goto(`http://127.0.0.1:${server.address().port}/`);
    const script = path.resolve('src/Clients/SchoolGether.Web/wwwroot/accounts.js');
    await page.addScriptTag({ path: script });
    await page.evaluate(async () => {
      await schoolAccounts.put('https://api-a.test/', {id: 7, name: 'Aluno', email: 'a@test', role: 'Student'}, 'first');
      await schoolAccounts.put('https://api-a.test/', {id: 8, name: 'Professora', email: 'b@test', role: 'Teacher'}, 'second');
      await schoolAccounts.put('https://api-b.test/', {id: 7, name: 'Outro', email: 'c@test', role: 'Student'}, 'third');
    });
    await page.reload();
    await page.addScriptTag({ path: script });
    const saved = await page.evaluate(async () => [await schoolAccounts.get('https://api-a.test/', 7), await schoolAccounts.get('https://api-a.test/', 8), await schoolAccounts.get('https://api-b.test/', 7)]);
    assert.deepEqual(saved.map(item => item.token), ['first', 'second', 'third']);
    assert.equal((await page.evaluate(() => schoolAccounts.list('https://api-a.test/'))).length, 2);
    await page.evaluate(() => schoolAccounts.remove('https://api-a.test/', 7));
    assert.equal(await page.evaluate(() => schoolAccounts.get('https://api-a.test/', 7)), null);
    assert.equal((await page.evaluate(() => schoolAccounts.get('https://api-b.test/', 7))).token, 'third');
  } finally { await browser.close(); await new Promise(resolve => server.close(resolve)); }
});

test('account lock serializes rotating credentials across tabs', async () => {
  const server = http.createServer((_, response) => response.end('<!doctype html>'));
  await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
  const browser = await chromium.launch({ headless: true });
  try {
    const context = await browser.newContext();
    const pages = [await context.newPage(), await context.newPage()];
    const script = path.resolve('src/Clients/SchoolGether.Web/wwwroot/accounts.js');
    for (const page of pages) { await page.goto(`http://127.0.0.1:${server.address().port}/`); await page.addScriptTag({path: script}); }
    await pages[0].evaluate(() => schoolAccounts.put('https://api.test/', {id: 7}, 'initial'));
    await Promise.all(pages.map(page => page.evaluate(() => schoolAccounts.withLock('https://api.test/', 7, async () => {
      const current = await schoolAccounts.get('https://api.test/', 7);
      await new Promise(resolve => setTimeout(resolve, 100));
      await schoolAccounts.put('https://api.test/', current.account, current.token + '-rotated');
    }))));
    assert.equal((await pages[0].evaluate(() => schoolAccounts.get('https://api.test/', 7))).token, 'initial-rotated-rotated');
  } finally { await browser.close(); await new Promise(resolve => server.close(resolve)); }
});

test('removing an account notifies another tab and missing locks never run the callback', async () => {
  const server = http.createServer((_, response) => response.end('<!doctype html>'));
  await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
  const browser = await chromium.launch({ headless: true });
  try {
    const context = await browser.newContext();
    const pages = [await context.newPage(), await context.newPage()];
    const script = path.resolve('src/Clients/SchoolGether.Web/wwwroot/accounts.js');
    for (const page of pages) { await page.goto(`http://127.0.0.1:${server.address().port}/`); await page.addScriptTag({path: script}); }
    await pages[1].evaluate(() => { window.events = []; schoolAccounts.subscribe({invokeMethodAsync: (...args) => window.events.push(args)}); });
    await pages[0].evaluate(() => schoolAccounts.put('https://api.test/', {id: 7}, 'initial'));
    await pages[0].evaluate(() => schoolAccounts.remove('https://api.test/', 7));
    await pages[1].waitForFunction(() => window.events.some(event => event[1] === 'https://api.test/' && event[2] === 7 && event[3] === true));
    const result = await pages[0].evaluate(async () => {
      Object.defineProperty(navigator, 'locks', {value: undefined, configurable: true});
      let ran = false;
      try { await schoolAccounts.withLock('https://api.test/', 7, () => { ran = true; }); } catch { }
      return { supported: schoolAccounts.canCoordinate(), ran };
    });
    assert.deepEqual(result, {supported: false, ran: false});
  } finally { await browser.close(); await new Promise(resolve => server.close(resolve)); }
});
