import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import { createRequire } from 'node:module';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { setTimeout as delay } from 'node:timers/promises';
import pty from 'node-pty';
import { chromium } from 'playwright';

const require = createRequire(import.meta.url);
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const output = path.join(root, 'artifacts/preview');
const app = path.join(root, 'src/MoaidHathot/bin/Release/net10.0/MoaidHathot.dll');
const dotnet = process.platform === 'win32'
  ? spawnSync('where.exe', ['dotnet.exe'], { encoding: 'utf8' }).stdout.trim().split(/\r?\n/)[0] : 'dotnet';
const env = { ...process.env, TERM: 'xterm-256color', COLORTERM: 'truecolor' };
for (const key of ['CI', 'NO_COLOR', 'NO_MOTION', 'REDUCE_MOTION']) delete env[key];
await mkdir(output, { recursive: true });
const passed = [];
function check(name, assertion) { assertion(); passed.push(name); console.log(`PASS ${name}`); }
async function until(predicate, description, timeout = 10_000) {
  const end = Date.now() + timeout;
  while (Date.now() < end) { if (await predicate()) return; await delay(40); }
  throw new Error(`Timed out: ${description}`);
}

const browser = await chromium.launch({ headless: true });
const page = await browser.newPage({ viewport: { width: 1800, height: 1200 }, deviceScaleFactor: 1 });
let child;
let active = false;
let pending = Promise.resolve();
let raw = '';
let replies = '';
let completion;
let imagePackets = 0;
try {
  const xterm = require.resolve('@xterm/xterm');
  const css = await readFile(path.resolve(path.dirname(xterm), '../css/xterm.css'), 'utf8');
  await page.setContent(`<style>${css}\nbody{margin:0;background:#080c18}#terminal{display:inline-block}.xterm-viewport{overflow:hidden!important}</style><div id="terminal"></div>`);
  await page.addScriptTag({ path: xterm });
  await page.addScriptTag({ path: require.resolve('@xterm/addon-image') });
  await page.exposeFunction('terminalReply', data => {
    replies += data;
    if (active) child.write(data);
  });

  async function start(args) {
    await page.evaluate(() => {
      window.term?.dispose();
      window.term = new window.Terminal({
        cols: 120, rows: 40, allowProposedApi: true, fontFamily: 'Consolas, monospace',
        fontSize: 20, lineHeight: 1, cursorBlink: false, scrollback: 100,
        theme: { background: '#080c18', foreground: '#eef3ff' },
      });
      window.images = new window.ImageAddon.ImageAddon({ sixelSupport: true, iipSupport: false, enableSizeReports: true });
      window.term.loadAddon(window.images);
      window.term.open(document.getElementById('terminal'));
      window.term.onData(data => window.terminalReply(data));
    });
    await page.evaluate(() => document.fonts.ready);
    raw = '';
    replies = '';
    imagePackets = 0;
    pending = Promise.resolve();
    child = pty.spawn(dotnet, [app, ...args], {
      name: 'xterm-256color', cols: 120, rows: 40, cwd: root, env,
      ...(process.platform === 'win32' ? { useConptyDll: true } : {}),
    });
    active = true;
    completion = new Promise(resolve => child.onExit(event => { active = false; resolve(event); }));
    child.onData(data => {
      raw += data;
      imagePackets = (raw.match(/\x1bP[0-9;]*q/g) ?? []).length;
      pending = pending.then(() => page.evaluate(data => new Promise(resolve => window.term.write(data, resolve)), data));
    });
  }

  const text = () => page.evaluate(() => Array.from({ length: window.term.rows }, (_, i) =>
    window.term.buffer.active.getLine(i)?.translateToString(true) ?? '').join('\n'));
  const images = () => page.evaluate(() => {
    const found = new Set();
    let left = Infinity, top = Infinity, right = -1, bottom = -1;
    for (let y = 0; y < window.term.rows; y++) {
      for (let x = 0; x < window.term.cols; x++) {
        const image = window.images.getImageAtBufferCell(x, window.term.buffer.active.baseY + y);
        if (!image) continue;
        found.add(image);
        left = Math.min(left, x); top = Math.min(top, y);
        right = Math.max(right, x); bottom = Math.max(bottom, y);
      }
    }
    return { count: found.size, left, top, right, bottom,
      sizes: [...found].map(image => ({ width: image.width, height: image.height })) };
  });
  const shot = name => page.locator('.xterm-screen').screenshot({ path: path.join(output, `${name}.png`) });
  async function resize(cols, rows) {
    await pending;
    await page.evaluate(({ cols, rows }) => window.term.resize(cols, rows), { cols, rows });
    child.resize(cols, rows);
  }
  async function finish() {
    if (active) child.write('q');
    const result = await Promise.race([completion, delay(8_000).then(() => { throw new Error('Sixel session did not exit'); })]);
    await pending;
    return result;
  }

  await start(['--no-motion', '--duration', '60']);
  try {
    await until(async () => (await images()).count > 0, 'auto-detected Sixel image');
  } catch (error) {
    await writeFile(path.join(output, 'sixel-debug.json'), JSON.stringify({ raw, replies, text: await text() }));
    throw error;
  }
  let info = await images();
  check('Sixel auto-detection produces a real pixel image', () => {
    assert.equal(info.count, 1);
    assert.ok(info.sizes[0].width >= 200 && info.sizes[0].height >= 200);
    assert.ok(replies.includes(';4;') || replies.includes(';4c'));
    assert.ok(imagePackets > 0);
  });
  await shot('sixel-prism');
  const packets = imagePackets;
  child.write(' ');
  await until(async () => (await text()).includes('Space pause'), 'animation resumes');
  await delay(500);
  check('Animation does not retransmit or erase the photo', () => assert.equal(imagePackets, packets));
  assert.equal((await images()).count, 1);
  child.write(' ');
  await until(async () => (await text()).includes('PAUSED'), 'pause');
  child.write('t');
  await until(async () => (await text()).includes('EMBER'), 'theme switch');
  check('Changing the theme preserves the native portrait', () => assert.equal(imagePackets, packets));
  assert.equal((await images()).count, 1);

  child.write('a');
  await until(async () => (await text()).includes('Code.Digest()') && (await images()).sizes[0]?.width > info.sizes[0].width, 'About portrait');
  info = await images();
  check('About displays a larger native portrait', () => {
    assert.equal(info.count, 1);
    assert.ok(info.sizes[0].width >= 280);
  });
  await shot('sixel-about');
  child.write('?');
  await until(async () => (await text()).includes('THE LITTLE DETAILS') && (await images()).count === 0, 'help removes image');
  info = await images();
  check('Help has no image painted over its text', () => assert.equal(info.count, 0));
  await shot('sixel-help');
  child.write('\x1b');
  await until(async () => !(await text()).includes('THE LITTLE DETAILS') && (await images()).count === 1, 'restore About image');
  info = await images();
  child.write('\x1b');
  await until(async () => (await text()).includes('A / THE REST OF THE STORY') && (await images()).sizes[0]?.width < info.sizes[0].width, 'restore main portrait');
  info = await images();
  check('Closing About removes the old larger image completely', () => {
    assert.equal(info.count, 1);
    assert.ok(info.right < 30 && info.bottom < 19, JSON.stringify(info));
  });
  child.write('d');
  await until(async () => (await text()).includes('DEMO 01') && (await images()).count === 0, 'Demo 1 clears image');
  info = await images();
  check('Switching demos leaves no stale image', () => assert.equal(info.count, 0));
  child.write('d');
  await until(async () => (await images()).count === 1, 'restore Prism');
  info = await images();
  await resize(80, 24);
  await until(async () => (await text()).includes('https://moaid.codes') && (await images()).sizes[0]?.width < info.sizes[0].width, 'resized native portrait');
  check('Resize negotiates cell geometry and redraws a smaller photo', () => assert.ok(imagePackets > packets));
  assert.ok((await text()).includes('EMBER'), 'Terminal reports must not change the theme');
  await shot('sixel-resized');
  await resize(40, 18);
  await until(async () => (await text()).includes('LINKEDIN') && (await images()).count === 0, 'compact layout removes image');
  info = await images();
  check('Small text-only layout removes all image tiles', () => assert.equal(info.count, 0));
  await resize(120, 40);
  await until(async () => (await images()).sizes[0]?.width >= 200, 'restore large portrait');
  const result = await finish();
  check('Exit restores the main buffer and clears native image tiles', () => {
    assert.equal(result.exitCode, 0);
    assert.ok(raw.includes('\x1b[?25h'));
    assert.ok(raw.includes('\x1b[?1049l'));
  });
  assert.equal(await page.evaluate(() => window.term.buffer.active.type), 'normal');
  assert.equal((await images()).count, 0);

  if (process.argv.includes('--record')) {
    await start(['--tour', '--duration', '20']);
    await until(async () => (await images()).count === 1, 'recording native image');
    await mkdir(path.join(output, 'sixel-frames'), { recursive: true });
    const started = performance.now();
    for (let frame = 0; frame < 220; frame++) {
      await delay(Math.max(0, started + frame * 50 - performance.now()));
      await page.locator('.xterm-screen').screenshot({ path: path.join(output, 'sixel-frames', `frame-${String(frame).padStart(3, '0')}.png`) });
    }
    await finish();
    await writeFile(path.join(output, 'sixel-session.json'), JSON.stringify({ raw, replies }));
  }
  await writeFile(path.join(output, 'sixel-checks.json'), JSON.stringify({ platform: process.platform, passed }, null, 2) + '\n');
  console.log(`\n${passed.length} native Sixel checks passed. Previews: ${output}`);
} finally {
  if (active) child.kill();
  await pending.catch(() => {});
  await browser.close();
}
process.exit(0);
