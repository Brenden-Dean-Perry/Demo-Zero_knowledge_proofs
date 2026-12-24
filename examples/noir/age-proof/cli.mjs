// Command-line wrapper: `node cli.mjs demo|commit|prove|verify`.
// Every command except `demo` reads one JSON object from stdin and writes one to stdout.
import { text } from 'node:stream/consumers';
import { commit, prove, verify } from './age-proof.mjs';

// Libraries may log progress. Keep stdout for the JSON result only.
console.log = console.error;
const write = (value) => process.stdout.write(`${JSON.stringify(value)}\n`);
const readInput = async () => JSON.parse(await text(process.stdin));

const commands = {
  commit: async () => write(commit((await readInput()).birthDate)),
  prove: async () => write({ proof: await prove(await readInput()) }),
  verify: async () => write({ valid: await verify(await readInput()) }),
  demo,
};

async function demo() {
  const say = (line) => process.stdout.write(`${line}\n`);
  const birthDate = 19900412;
  const statement = { cutoff: 20081224, requestId: '01' };

  const adult = commit(birthDate);
  const proof = await prove({ birthDate, ...adult, ...statement });
  say(`proof size: ${proof.length / 2} bytes`);
  say(`born on or before ${statement.cutoff}: ${await verify({ ...adult, ...statement, proof })}`);
  say(`replayed for another request: ${await verify({ ...adult, ...statement, requestId: '02', proof })}`);

  const minor = commit(20150601);
  const lie = { birthDate, ...minor, ...statement };
  await prove(lie).catch((error) => say(`minor claiming a 1990 birth date: ${error.message}`));

  const forged = await prove(lie, 'age_check_broken');
  say(`same lie, broken circuit: ${await verify({ ...minor, ...statement, proof: forged }, 'age_check_broken')}`);
}

const command = commands[process.argv[2]];
if (!command) {
  console.error('usage: node cli.mjs demo|commit|prove|verify');
  process.exit(2);
}
try {
  await command();
} catch (error) {
  console.error(error.message);
  process.exitCode = 1;
}
