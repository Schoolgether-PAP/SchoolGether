const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');

// Run only the shipped conversion helper, without browser or API dependencies.
process.env.TZ = 'Europe/Lisbon';
const context = { window: {} };
vm.runInNewContext(fs.readFileSync('src/Clients/SchoolGether.Web/wwwroot/coursework-time.js', 'utf8'), context);
const time = context.window.courseworkTime;

test('a datetime-local value with Blazor seconds normalization keeps the same UTC deadline', () => {
    assert.equal(time.toUtc('2026-12-10T18:00'), '2026-12-10T18:00:00.000Z');
    assert.equal(time.toUtc('2026-12-10T18:00:00'), '2026-12-10T18:00:00.000Z');
    assert.equal(time.toUtc('2026-12-11T18:30:00.000'), '2026-12-11T18:30:00.000Z');
});

test('optional seconds and fractional seconds are preserved in summer time', () => {
    assert.equal(time.toUtc('2026-06-10T18:30:12.125'), '2026-06-10T17:30:12.125Z');
    assert.equal(time.toUtc('2026-06-10T18:30:12.1'), '2026-06-10T17:30:12.100Z');
    assert.equal(time.toUtc('2026-06-10T18:30:12'), '2026-06-10T17:30:12.000Z');
});

test('nonexistent spring clock times remain invalid with every supported precision', () => {
    for (const local of ['2026-03-29T01:30', '2026-03-29T01:30:00', '2026-03-29T01:30:00.000'])
        assert.equal(time.toUtc(local), null, local);
    assert.equal(time.toUtc('2026-03-29T00:30:00'), '2026-03-29T00:30:00.000Z');
    assert.equal(time.toUtc('2026-03-29T02:30:00'), '2026-03-29T01:30:00.000Z');
});

test('invalid calendar values and timezone-qualified values are rejected', () => {
    for (const local of ['', 'not a date', '2026-02-30T12:00', '2026-12-10T24:00', '2026-12-10T18:00Z', '2026-12-10T18:00+01:00'])
        assert.equal(time.toUtc(local), null, local);
});
