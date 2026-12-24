// Compiles both circuits to target/*.json. `nargo compile` does the same job.
import { mkdir, writeFile } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';
import { compile, createFileManager } from '@noir-lang/noir_wasm';

const root = fileURLToPath(new URL('.', import.meta.url));
await mkdir(`${root}target`, { recursive: true });

for (const name of ['age_check', 'age_check_broken']) {
  const { program } = await compile(createFileManager(`${root}circuits/${name}`));
  await writeFile(`${root}target/${name}.json`, JSON.stringify(program));
  console.log(`compiled ${name}`);
}
