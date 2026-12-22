// Vitest loads itself twice, and fails, when the working directory has a lowercase Windows
// drive letter (as in terminals opened by some editors). Normalize it before starting.
import { spawnSync } from 'node:child_process';

const cwd = process.cwd().replace(/^[a-z]:/, (drive) => drive.toUpperCase());
const { status } = spawnSync(
  process.execPath,
  ['node_modules/@angular/cli/bin/ng.js', 'test', ...process.argv.slice(2)],
  { cwd, stdio: 'inherit' },
);
process.exit(status ?? 1);
