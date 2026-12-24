import { createHash, randomBytes } from 'node:crypto';
import { readFile } from 'node:fs/promises';
import { Barretenberg, UltraHonkBackend } from '@aztec/bb.js';
import { Noir } from '@noir-lang/noir_js';

const loadCircuit = async (name) =>
  JSON.parse(await readFile(new URL(`target/${name}.json`, import.meta.url), 'utf8'));

/** Issuer: lock a birth date in a salted hash. */
export function commit(birthDate) {
  const date = Buffer.alloc(4);
  date.writeUInt32BE(birthDate);
  const salt = randomBytes(32);
  const commitment = createHash('blake2s256').update(date).update(salt).digest();
  return { commitment: commitment.toString('hex'), salt: salt.toString('hex') };
}

/** Runs the circuit on real values. Throws if any rule fails. */
export async function createWitness({ birthDate, salt, commitment, cutoff, requestId }, circuitName = 'age_check') {
  const circuit = await loadCircuit(circuitName);
  const { witness } = await new Noir(circuit).execute({
    birth_date: birthDate,
    salt: [...Buffer.from(salt, 'hex')],
    commitment: [...Buffer.from(commitment, 'hex')],
    cutoff,
    request_id: `0x${requestId}`,
  });
  return witness;
}

/** Holder: check the rules, then turn the witness into a proof. */
export async function prove(input, circuitName = 'age_check') {
  const witness = await createWitness(input, circuitName);
  return withBackend(circuitName, async (backend) => {
    const { proof } = await backend.generateProof(witness);
    return Buffer.from(proof).toString('hex');
  });
}

/** Verifier: builds the public inputs from values it already trusts, never from the prover's copy. */
export async function verify({ commitment, cutoff, requestId, proof }, circuitName = 'age_check') {
  const publicInputs = [...Buffer.from(commitment, 'hex'), cutoff, BigInt(`0x${requestId}`)].map(toField);
  return withBackend(circuitName, (backend) =>
    backend.verifyProof({ proof: Uint8Array.from(Buffer.from(proof, 'hex')), publicInputs }));
}

const toField = (value) => `0x${BigInt(value).toString(16).padStart(64, '0')}`;

async function withBackend(circuitName, action) {
  const { bytecode } = await loadCircuit(circuitName);
  const api = await Barretenberg.new();
  try {
    return await action(new UltraHonkBackend(bytecode, api));
  } finally {
    await api.destroy();
  }
}
