import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import { createRequire } from 'node:module';
import path from 'node:path';
import { setTimeout as delay } from 'node:timers/promises';
import { pty, root, app, dotnet, env as baseEnv } from './pty.mjs';
import headless from '@xterm/headless';
import { chromium } from 'playwright';

const require = createRequire(import.meta.url);
const output = path.join(root, 'artifacts/preview');
await mkdir(output, { recursive: true });
const passed = [];
const captures = [];

function check(name, assertion) {
  assertion();
  passed.push(name);
  console.log(`PASS ${name}`);
}

function run(args = [], environment = {}) {
  const result = spawnSync(dotnet, [app, ...args], {
    cwd: root, env: { ...baseEnv, ...environment }, encoding: 'utf8', timeout: 10_000,
    windowsHide: true,
  });
  if (result.error) throw result.error;
  return result;
}

async function until(predicate, description, timeout = 8_000) {
  const deadline = Date.now() + timeout;
  while (Date.now() < deadline) {
    if (await predicate()) return;
    await delay(35);
  }
  throw new Error(`Timed out: ${description}`);
}

function terminal(args = [], cols = 120, rows = 40, environment = {}, command = [app], nativeImages = false) {
  const term = new headless.Terminal({ cols, rows, allowProposedApi: true, scrollback: 100 });
  const child = pty.spawn(dotnet, [...command, ...args], {
    name: 'xterm-256color', cols, rows, cwd: root, env: { ...baseEnv, ...environment },
    ...(nativeImages && process.platform === 'win32' ? { useConptyDll: true } : {}),
  });
  let raw = '';
  let exited = false;
  const events = [];
  const started = performance.now();
  const completion = new Promise(resolve => child.onExit(event => { exited = true; resolve(event); }));
  term.onData(data => { if (!exited) child.write(data); });
  child.onData(data => {
    raw += data;
    events.push({ time: (performance.now() - started) / 1000, data });
    term.write(data);
  });
  const flush = () => new Promise(resolve => term.write('', resolve));
  const screen = () => Array.from({ length: term.rows }, (_, i) =>
    term.buffer.active.getLine(i)?.translateToString(true) ?? '').join('\n');
  return {
    term, child, completion, events, flush, screen,
    get raw() { return raw; },
    get exited() { return exited; },
    async wait(text) {
      try {
        await until(async () => { await flush(); return screen().includes(text); }, `terminal contains ${text}`);
      } catch (error) {
        throw new Error(`${error.message}\nLast screen:\n${screen()}\nExited: ${exited}`);
      }
    },
    async finish(key = 'q') {
      if (!exited) child.write(key);
      const event = await Promise.race([completion, delay(8_000).then(() => { throw new Error('Terminal did not exit'); })]);
      await flush();
      return event;
    },
    dispose() { if (!exited) child.kill(); term.dispose(); },
  };
}

function profileIsPresent(text) {
  for (const value of ['Moaid Hathot', 'Principal Software Engineer', 'Microsoft', 'Seattle',
    '.NET', 'C#', 'Cloud', 'AI', 'https://github.com/MoaidHathot', 'https://moaid.codes'])
    assert.ok(text.includes(value), `Missing ${value}`);
  assert.ok(text.toLowerCase().includes('linkedin'), 'Missing LinkedIn');
}

async function integrationChecks() {
  for (const [name, args, env] of [
    ['redirected output', [], {}],
    ['NO_COLOR', [], { NO_COLOR: '1' }],
    ['TERM=dumb', [], { TERM: 'dumb' }],
    ['plain override', ['--plain', '--color', 'truecolor'], {}],
    ['CI output', [], { CI: 'true' }],
    ['tiny non-scrolling snapshot fallback', ['--once', '--color', 'truecolor', '--width', '20', '--height', '8'], {}],
  ]) {
    const result = run(args, env);
    check(`${name}: complete, escape-free, successful`, () => {
      assert.equal(result.status, 0);
      assert.ok(!result.stdout.includes('\x1b'));
      profileIsPresent(result.stdout);
    });
  }
  check('JSON export parses and preserves profile', () => {
    const result = run(['--json']);
    assert.equal(result.status, 0);
    const profile = JSON.parse(result.stdout);
    assert.equal(profile.name, 'Moaid Hathot');
    assert.deepEqual(profile.interests, ['.NET', 'C#', 'Cloud', 'AI']);
    assert.equal(profile.github, 'https://github.com/MoaidHathot');
    assert.equal(profile.linkedin, 'https://www.linkedin.com/in/moaid-hathot/');
    assert.match(profile.portrait, /^https:\/\/avatars\.githubusercontent\.com\/u\/8770486/);
    assert.equal(profile.projects.length, 2);
    assert.ok(profile.bio.includes('former Azure MVP'));
  });
  for (const args of [['--bad-option'], ['--fps', '0'], ['--duration', 'NaN'], ['--theme']]) {
    const result = run(args);
    check(`invalid CLI ${args.join(' ')}: exit 2 without terminal side effects`, () => {
      assert.equal(result.status, 2);
      assert.equal(result.stdout, '');
      assert.ok(!result.stderr.includes('\x1b'));
    });
  }

  const live = terminal();
  try {
    await live.wait('AURORA');
    await live.wait('https://moaid.codes');
    check('real PTY starts a complete, colorful alternate-screen card', () => {
      assert.equal(live.term.buffer.active.type, 'alternate');
      profileIsPresent(live.screen());
      assert.ok(live.raw.includes('38;2;'));
      assert.ok(live.screen().includes('02 PRISM'), 'Prism must be the default');
      const portrait = live.screen().split('\n').slice(6, 17).map(line => line.slice(6, 28)).join('');
      assert.match(portrait, /[\u2580-\u259f]/, 'A terminal without image support must retain the block portrait');
    });
    captures.push({ name: 'live-conpty', cols: 120, rows: 40, raw: live.raw });
    const initial = live.raw.length;
    await delay(400);
    check('animation emits new frames', () => assert.ok(live.raw.length > initial + 500));

    live.child.write(' ');
    await live.wait('PAUSED');
    await delay(120);
    const paused = live.raw.length;
    await delay(450);
    check('pause produces zero idle output', () => assert.equal(live.raw.length, paused));

    live.child.write('t');
    await live.wait('EMBER');
    check('theme switching works while paused', () => assert.ok(live.screen().includes('PAUSED')));
    live.child.write('\t');
    await live.wait('Enter to open');
    check('Tab focuses a link with a visible Enter hint', () => assert.ok(live.screen().includes('Enter to open')));
    live.child.write('?');
    await live.wait('THE LITTLE DETAILS');
    captures.push({ name: 'help', cols: 120, rows: 40, raw: live.raw });
    live.child.write('\x1b');
    await until(async () => { await live.flush(); return !live.screen().includes('THE LITTLE DETAILS'); }, 'help closes');
    check('Escape closes help without quitting', () => assert.equal(live.exited, false));

    for (const [cols, rows] of [[80, 24], [40, 18], [120, 40]]) {
      live.term.resize(cols, rows);
      live.child.resize(cols, rows);
      await live.wait('https://moaid.codes');
      await delay(200);
      await live.flush();
      check(`live resize to ${cols}x${rows} preserves the whole profile`, () => profileIsPresent(live.screen()));
    }
    live.term.resize(24, 10);
    live.child.resize(24, 10);
    await live.wait('scroll');
    live.child.write('\x1b[F');
    await live.wait('LINKEDIN');
    check('tiny-window End scrolling reaches LinkedIn', () => assert.ok(live.screen().includes('LINKEDIN')));
    const exit = await live.finish();
    check('Q exits and restores the normal screen and cursor', () => {
      assert.equal(exit.exitCode, 0);
      assert.equal(live.term.buffer.active.type, 'normal');
      assert.ok(live.raw.includes('\x1b[?25h'));
      assert.ok(live.raw.includes('\x1b[?1049l'));
    });
  } finally { live.dispose(); }

  for (const [name, args, env, key] of [
    ['reduced motion', ['--no-motion'], {}, 'q'],
    ['NO_MOTION', [], { NO_MOTION: '1' }, 'q'],
    ['Ctrl+C', [], {}, '\x03'],
    ['Escape', [], {}, '\x1b'],
    ['ASCII', ['--ascii', '--color', '16'], {}, 'q'],
    ['256 colors', ['--color', '256'], {}, 'q'],
  ]) {
    const p = terminal(args, 80, 24, env);
    try {
      await p.wait('https://moaid.codes');
      if (name === 'reduced motion' || name === 'NO_MOTION') {
        await delay(120);
        const size = p.raw.length;
        await delay(350);
        assert.equal(p.raw.length, size, `${name} must not animate`);
      }
      if (name === 'ASCII') assert.match(p.screen(), /^[\x20-\x7e\n]*$/);
      if (name === '256 colors') assert.ok(p.raw.includes('38;5;'));
      const result = await p.finish(key);
      check(`${name}: PTY rendering and clean exit`, () => {
        assert.ok(result.exitCode === 0 || (name === 'Ctrl+C' && result.exitCode === 130));
        assert.equal(p.term.buffer.active.type, 'normal');
      });
    } finally { p.dispose(); }
  }

  const timed = terminal(['--duration', '0.5']);
  try {
    const result = await Promise.race([timed.completion, delay(8_000).then(() => { throw new Error('Duration limit did not exit'); })]);
    await timed.flush();
    check('bounded preview exits by itself and restores the terminal', () => {
      assert.equal(result.exitCode, 0);
      assert.equal(timed.term.buffer.active.type, 'normal');
    });
  } finally { timed.dispose(); }
}

async function renderPreviews() {
  const browser = await chromium.launch({ headless: true, channel: process.env.MASRAH_BROWSER || undefined });
  try {
    const page = await browser.newPage({ viewport: { width: 1600, height: 1100 }, deviceScaleFactor: 1 });
    const xtermJs = require.resolve('@xterm/xterm');
    const css = await readFile(path.resolve(path.dirname(xtermJs), '../css/xterm.css'), 'utf8');
    await page.setContent(`<style>${css}\nbody{margin:0;background:#080c18}#terminal{display:inline-block}.xterm-viewport{overflow:hidden!important}</style><div id="terminal"></div>`);
    await page.addScriptTag({ path: xtermJs });
    async function reset(cols, rows) {
      await page.evaluate(({ cols, rows }) => {
        window.term?.dispose();
        window.term = new window.Terminal({
          cols, rows, allowProposedApi: true, fontFamily: '"Cascadia Mono", "Consolas", monospace',
          fontSize: 18, lineHeight: 1, cursorBlink: false, scrollback: 0,
          theme: { background: '#080c18', foreground: '#eef3ff' },
        });
        window.term.open(document.getElementById('terminal'));
      }, { cols, rows });
      await page.evaluate(() => document.fonts.ready);
    }
    const write = data => page.evaluate(data => new Promise(resolve => window.term.write(data, resolve)), data);
    const shot = name => page.locator('.xterm-screen').screenshot({ path: path.join(output, `${name}.png`) });

    for (const [name, cols, rows, args] of [
      ['aurora', 120, 40, ['--demo', '1', '--theme', 'aurora']],
      ['ember', 120, 40, ['--demo', '1', '--theme', 'ember']],
      ['glacier', 120, 40, ['--demo', '1', '--theme', 'glacier']],
      ['compact-80x24', 80, 24, ['--demo', '1']],
      ['compact-40x18', 40, 18, ['--demo', '1']],
      ['ascii-80x24', 80, 24, ['--demo', '1', '--ascii']],
      ['color-256', 120, 40, ['--demo', '1', '--color', '256']],
      ['color-16', 80, 24, ['--demo', '1', '--color', '16']],
      ['demo2-aurora', 120, 40, ['--demo', '2']],
      ['demo2-ember', 120, 40, ['--demo', '2', '--theme', 'ember']],
      ['demo2-glacier', 120, 40, ['--demo', '2', '--theme', 'glacier']],
      ['demo2-80x24', 80, 24, ['--demo', '2']],
      ['demo2-72x24', 72, 24, ['--demo', '2']],
      ['demo2-40x18', 40, 18, ['--demo', '2']],
      ['demo2-ascii', 80, 24, ['--demo', '2', '--ascii']],
      ['demo2-256', 120, 40, ['--demo', '2', '--color', '256']],
      ['demo2-16', 80, 24, ['--demo', '2', '--color', '16']],
      ['demo2-default', 120, 40, []],
      ['demo2-about', 120, 40, ['--about']],
    ]) {
      if (process.argv.includes('--demo2') && !name.startsWith('demo2')) continue;
      const result = run(['--once', '--color', 'truecolor', '--width', `${cols}`, '--height', `${rows}`, ...args]);
      assert.equal(result.status, 0, result.stderr);
      await reset(cols, rows);
      await write(result.stdout.replace(/\r?\n$/, ''));
      const text = await page.evaluate(() => Array.from({ length: window.term.rows }, (_, i) =>
        window.term.buffer.active.getLine(i)?.translateToString(true) ?? '').join('\n'));
      check(`xterm.js ${name}: profile survives ANSI decoding`, () => profileIsPresent(text));
      await shot(name);
    }
    for (const capture of captures) {
      await reset(capture.cols, capture.rows);
      await write(capture.raw);
      await shot(capture.name);
    }

    if (process.argv.includes('--record')) {
      const demo2 = process.argv.includes('--demo2');
      const recording = demo2 ? 'demo2' : 'demo';
      const p = terminal(['--demo', demo2 ? '2' : '1', '--tour', '--fps', demo2 ? '60' : '20']);
      try {
        await p.wait('AURORA');
        await Promise.race([p.completion, delay(20_000).then(() => { throw new Error('Demo did not exit'); })]);
        await p.flush();
        check(`12-second ${recording} visits all three palettes`, () => {
          for (const theme of ['AURORA', 'EMBER', 'GLACIER']) assert.ok(p.raw.includes(theme));
        });
        await writeFile(path.join(output, `${recording}-events.json`), JSON.stringify(p.events));
        const frames = demo2 ? 'demo2-frames' : 'frames';
        await mkdir(path.join(output, frames), { recursive: true });
        await reset(120, 40);
        let event = 0;
        const recordingFps = demo2 ? 20 : 8;
        for (let frame = 0; frame < recordingFps * 11; frame++) {
          const time = 0.6 + frame / recordingFps;
          let data = '';
          while (event < p.events.length && p.events[event].time <= time) data += p.events[event++].data;
          if (data) await write(data);
          await page.locator('.xterm-screen').screenshot({ path: path.join(output, frames, `frame-${String(frame).padStart(3, '0')}.png`) });
        }
      } finally { p.dispose(); }
    }
  } finally { await browser.close(); }
}

async function demoChecks() {
  for (const [name, args, env] of [
    ['Demo 2 redirected', ['--demo', '2'], {}],
    ['Demo 2 NO_COLOR', ['--demo', '2', '--color', 'truecolor'], { NO_COLOR: '1' }],
  ]) {
    const result = run(args, env);
    check(`${name}: complete plain profile`, () => {
      assert.equal(result.status, 0);
      assert.ok(!result.stdout.includes('\x1b'));
      profileIsPresent(result.stdout);
    });
  }
  for (const value of ['0', '3', 'unknown']) {
    const result = run(['--demo', value]);
    check(`invalid demo ${value}: exit 2 before terminal setup`, () => {
      assert.equal(result.status, 2);
      assert.equal(result.stdout, '');
    });
  }
  const live = terminal(['--demo', '2']);
  try {
    await live.wait('02 PRISM');
    await live.wait('https://moaid.codes');
    check('Demo 2 starts directly with all profile information', () => profileIsPresent(live.screen()));
    const initial = live.raw.length;
    await delay(450);
    check('Prism shaded graphics and lights animate', () => assert.ok(live.raw.length > initial + 500));
    captures.push({ name: 'demo2-live-conpty', cols: 120, rows: 40, raw: live.raw });
    live.child.write(' ');
    await live.wait('PAUSED');
    await delay(120);
    const frozen = live.raw.length;
    await delay(400);
    check('Prism pause stops all scene output', () => assert.equal(live.raw.length, frozen));
    live.child.write('t');
    await live.wait('EMBER');
    check('Prism palette can change independently while paused', () => {
      assert.ok(live.screen().includes('02 PRISM'));
      assert.ok(live.screen().includes('PAUSED'));
    });
    live.child.write('\x1b[D');
    await live.wait('DEMO 01');
    check('Left switches to Demo 1 and preserves theme and pause', () => {
      assert.ok(live.screen().includes('EMBER'));
      assert.ok(live.screen().includes('PAUSED'));
      assert.ok(!live.screen().includes('02 PRISM'));
      profileIsPresent(live.screen());
    });
    live.child.write('\x1b[C');
    await live.wait('02 PRISM');
    live.child.write('\t');
    await live.wait('Enter to open');
    check('Right switches back and Prism links receive keyboard focus', () => {
      assert.ok(live.screen().includes('EMBER'));
      assert.ok(live.screen().includes('Enter to open'));
    });
    live.child.write('?');
    await live.wait('Switch demo');
    live.child.write('d');
    await live.wait('DEMO 01');
    check('D switches demos from help and closes the overlay', () => assert.ok(!live.screen().includes('THE LITTLE DETAILS')));
    live.child.write('d');
    await live.wait('02 PRISM');
    for (const [cols, rows] of [[80, 24], [40, 18], [120, 40]]) {
      live.term.resize(cols, rows);
      live.child.resize(cols, rows);
      await live.wait('02 PRISM');
      await delay(180);
      await live.flush();
      check(`Prism resizes to ${cols}x${rows} with complete profile`, () => profileIsPresent(live.screen()));
    }
    await delay(120);
    const settled = live.raw.length;
    await delay(350);
    check('Switching/resizing a paused demo does not restart animation', () => assert.equal(live.raw.length, settled));
    const result = await live.finish();
    check('Prism Q restores normal screen and cursor', () => {
      assert.equal(result.exitCode, 0);
      assert.equal(live.term.buffer.active.type, 'normal');
      assert.ok(live.raw.includes('\x1b[?25h'));
    });
  } finally { live.dispose(); }

  for (const [name, args, key] of [
    ['Prism reduced motion', ['--no-motion'], 'q'],
    ['Prism ASCII / 16 colors', ['--ascii', '--color', '16'], 'q'],
    ['Prism 256 colors / Ctrl+C', ['--color', '256'], '\x03'],
  ]) {
    const p = terminal(['--demo', '2', ...args], 80, 24);
    try {
      await p.wait('https://moaid.codes');
      profileIsPresent(p.screen());
      if (args.includes('--no-motion')) {
        await delay(100);
        const frozen = p.raw.length;
        await delay(350);
        assert.equal(p.raw.length, frozen);
      }
      if (args.includes('--ascii')) assert.match(p.screen(), /^[\x20-\x7e\n]*$/);
      const result = await p.finish(key);
      check(`${name}: correct rendering and clean exit`, () => {
        assert.ok(result.exitCode === 0 || result.exitCode === 130);
        assert.equal(p.term.buffer.active.type, 'normal');
      });
    } finally { p.dispose(); }
  }
}

async function packageChecks() {
  const feed = process.env.MOAID_PACKAGE_FEED ?? path.join(root, 'artifacts/packages');
  const project = await readFile(path.join(root, 'src/MoaidHathot/MoaidHathot.csproj'), 'utf8');
  const version = process.env.MOAID_PACKAGE_VERSION ?? project.match(/<Version>([^<]+)<\/Version>/)?.[1];
  assert.ok(version, 'No package version specified');
  for (const id of ['MoaidHathot', 'MoaidHathot.Tool']) {
    const reference = `${id}@${version}`;
    const p = terminal(['--source', feed, reference, '--', '--no-motion'], 120, 40, {}, ['tool', 'exec']);
    try {
      let accepted = false;
      await until(async () => {
        await p.flush();
        // The confirmation is for the local package we just built, not a remote feed.
        if (!accepted && /Proceed\?|\[y\/n\]/i.test(p.raw)) {
          accepted = true;
          p.child.write('y\r');
        }
        return p.term.buffer.active.type === 'alternate' && p.screen().includes('https://moaid.codes');
      }, `DNX runs ${reference}: ${p.screen()}`, 30_000);
      check(`DNX ${reference}: default Prism with embedded portrait`, () => {
        profileIsPresent(p.screen());
        assert.ok(p.screen().includes('02 PRISM'));
      });
      p.child.write('a');
      await p.wait('ABOUT MOAID');
      await p.wait('https://www.linkedin.com/in/moaid-hathot/');
      check(`DNX ${reference}: complete About view with LinkedIn`, () => {
        assert.ok(p.screen().includes('Code.Digest()'));
        assert.ok(p.screen().includes('Dumpify'));
      });
      p.child.write('\x1b');
      await p.wait('A / THE REST OF THE STORY');
      p.child.write('d');
      await p.wait('DEMO 01');
      check(`DNX ${reference}: keyboard switches back to Demo 1`, () => profileIsPresent(p.screen()));
      const result = await p.finish();
      check(`DNX ${reference}: clean exit`, () => {
        assert.equal(result.exitCode, 0);
        assert.equal(p.term.buffer.active.type, 'normal');
      });
      const reported = spawnSync(dotnet, ['tool', 'exec', '--source', feed, reference, '--', '--version'], {
        cwd: root, env: baseEnv, encoding: 'utf8', timeout: 20_000, windowsHide: true,
      });
      check(`DNX ${reference}: reports the requested release`, () => {
        assert.equal(reported.status, 0, reported.stderr);
        assert.equal(reported.stdout.trim(), `MoaidHathot ${version}`);
      });
      const json = spawnSync(dotnet, ['tool', 'exec', '--source', feed, reference, '--', '--json'], {
        cwd: root, env: baseEnv, encoding: 'utf8', timeout: 20_000, windowsHide: true,
      });
      check(`DNX ${reference}: forwarded --json is pipe-friendly`, () => {
        assert.equal(json.status, 0, json.stderr);
        assert.equal(JSON.parse(json.stdout).name, 'Moaid Hathot');
        assert.equal(JSON.parse(json.stdout).linkedin, 'https://www.linkedin.com/in/moaid-hathot/');
      });
    } finally { p.dispose(); }
    const native = terminal(['--source', feed, reference, '--', '--image', 'sixel', '--cell-size', '10x20', '--no-motion'],
      120, 40, {}, ['tool', 'exec'], true);
    try {
      await native.wait('https://moaid.codes');
      await until(() => /\x1bP[0-9;]*q/.test(native.raw), 'packaged native portrait');
      const result = await native.finish();
      check(`DNX ${reference}: native Sixel encoder and portrait are packaged`, () => {
        assert.ok(native.raw.includes('q"1;1;220;220'));
        assert.equal(result.exitCode, 0);
        assert.equal(native.term.buffer.active.type, 'normal');
      });
    } finally { native.dispose(); }
  }
}

async function extendedProfileChecks() {
  const p = terminal();
  try {
    await p.wait('02 PRISM');
    await p.wait('LINKEDIN');
    check('Default card includes LinkedIn and open-source projects', () => {
      assert.ok(p.screen().includes('Dumpify'));
      assert.ok(p.screen().includes('Zakira.Imprint'));
      assert.ok(p.screen().includes('ex-Azure MVP'));
    });
    p.child.write('\t\t\t');
    await until(async () => { await p.flush(); return /LINKEDIN\s+Enter/.test(p.screen()); }, 'Tab selects LinkedIn');
    check('Third Tab focuses LinkedIn', () => assert.ok(p.screen().includes('Enter to open')));
    p.child.write('\x1b[Z');
    await until(async () => { await p.flush(); return /WEBSITE\s+Enter/.test(p.screen()); }, 'Shift+Tab selects website');
    check('Shift+Tab traverses social links backwards', () => assert.ok(/WEBSITE\s+Enter/.test(p.screen())));
    p.child.write('a');
    await p.wait('ABOUT MOAID');
    await p.wait('Code.Digest()');
    await p.wait('https://www.linkedin.com/in/moaid-hathot/');
    check('A opens the complete biography, project URLs, and LinkedIn', () => {
      profileIsPresent(p.screen());
      assert.ok(p.screen().includes('https://github.com/MoaidHathot/Dumpify'));
      assert.ok(p.screen().includes('former Azure MVP'));
    });
    captures.push({ name: 'profile-about-live', cols: 120, rows: 40, raw: p.raw });
    await delay(120);
    const reading = p.raw.length;
    await delay(350);
    check('Reading About produces no animation traffic', () => assert.equal(p.raw.length, reading));
    p.child.write('?');
    await p.wait('THE LITTLE DETAILS');
    p.child.write('\x1b');
    await until(async () => { await p.flush(); return !p.screen().includes('THE LITTLE DETAILS'); }, 'help closes over About');
    check('Escape from help returns to About', () => assert.ok(p.screen().includes('ABOUT MOAID')));
    p.term.resize(40, 18);
    p.child.resize(40, 18);
    await p.wait('ABOUT MOAID');
    p.child.write('\t');
    await p.wait('LINKEDIN');
    check('Link navigation scrolls the small About view to LinkedIn', () => assert.ok(p.screen().includes('LINKEDIN')));
    p.child.write('\x1b');
    await until(async () => { await p.flush(); return !p.screen().includes('ABOUT MOAID'); }, 'About closes');
    p.term.resize(120, 40);
    p.child.resize(120, 40);
    await p.wait('02 PRISM');
    await p.wait('https://moaid.codes');
    const resumed = p.raw.length;
    await delay(350);
    check('Closing About resumes the animated card', () => assert.ok(p.raw.length > resumed + 500));
    const exit = await p.finish();
    check('Extended profile session restores the terminal', () => {
      assert.equal(exit.exitCode, 0);
      assert.equal(p.term.buffer.active.type, 'normal');
    });
  } finally { p.dispose(); }
}

const packagesOnly = process.argv.includes('--packages-only');
if (packagesOnly) {
  await packageChecks();
} else {
  if (!process.argv.includes('--snapshots-only')) {
    await integrationChecks();
    await demoChecks();
    await extendedProfileChecks();
  }
  await renderPreviews();
}
const report = packagesOnly ? 'package-checks.json'
  : process.argv.includes('--record') ? (process.argv.includes('--demo2') ? 'demo2-recording-checks.json' : 'recording-checks.json')
  : process.argv.includes('--snapshots-only') ? 'snapshot-checks.json' : 'terminal-checks.json';
await writeFile(path.join(output, report), JSON.stringify({
  platform: process.platform, date: new Date().toISOString(), passed, screenshots: output,
}, null, 2) + '\n');
console.log(`\n${passed.length} terminal checks passed. Previews: ${output}`);
// Some node-pty/Node combinations retain their Windows pipe worker after onExit.
// Every child has already exited and every artifact write has been awaited here.
process.exit(0);
