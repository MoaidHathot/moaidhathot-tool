import { spawnSync } from 'node:child_process';
import { chmodSync, statSync } from 'node:fs';
import { createRequire } from 'node:module';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
export { default as pty } from 'node-pty';

// node-pty 1.1.0 ships its macOS spawn-helper without the execute bit
// (microsoft/node-pty#919). Source builds may not have a prebuild.
if (process.platform === 'darwin') {
  const require = createRequire(import.meta.url);
  const helper = path.resolve(path.dirname(require.resolve('node-pty')), '..', 'prebuilds', `darwin-${process.arch}`, 'spawn-helper');
  const info = statSync(helper, { throwIfNoEntry: false });
  if (info?.isFile() && !(info.mode & 0o100)) chmodSync(helper, (info.mode & 0o777) | 0o100);
}

export const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
export const app = path.join(root, 'src/MoaidHathot/bin/Release/net10.0/MoaidHathot.dll');
export const dotnet = process.platform === 'win32'
  ? spawnSync('where.exe', ['dotnet.exe'], { encoding: 'utf8' }).stdout.trim().split(/\r?\n/)[0] : 'dotnet';
export const env = { ...process.env, TERM: 'xterm-256color', COLORTERM: 'truecolor' };
for (const key of ['CI', 'NO_COLOR', 'NO_MOTION', 'REDUCE_MOTION', 'NUGET_API_KEY']) delete env[key];
