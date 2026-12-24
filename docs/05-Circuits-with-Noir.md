[← Zero-Knowledge Proofs](../README.md) | [Previous: Commitments and range proofs](04-Commitments-and-Range-Proofs.md) | [Next: Calling Rust and Noir from C# →](06-Calling-Rust-and-Noir-from-CSharp.md)

# Circuits with Noir

General-purpose proof systems can prove a statement of the form **"I know private inputs that make this program succeed."** You write the program, and the tools handle the cryptography.

## From program to constraints

The program is compiled into a **circuit**: a fixed list of equations, called **constraints**, over the inputs and all the values in between. The prover's full set of values is the **witness**. A proof shows that some witness satisfies *every* constraint.

```mermaid
flowchart LR
    A[Noir program] -->|compile| B[Circuit: constraints]
    C[Private and public inputs] --> D[Witness]
    B --> D
    D -->|prove| E[Proof]
    B -->|prove| E
    E --> F{Verify}
    G[Public inputs] --> F
    F --> H[Accept or reject]
```

An ordinary program *does* things. A circuit *checks* things. That shift is the main thing to get used to: a rule exists only if a constraint enforces it.

## The age check in Noir

**Noir** is a language for writing circuits, with syntax based on Rust. This is the core of [`age_check`](../examples/noir/age-proof/circuits/age_check/src/main.nr):

```rust
fn main(
    birth_date: u32,              // private, as YYYYMMDD
    salt: [u8; 32],               // private
    commitment: pub [u8; 32],
    cutoff: pub u32,
    request_id: pub Field,
) {
    // ... copy birth_date and salt into `message` ...
    assert(std::hash::blake2s(message) == commitment, "wrong date or salt for this commitment");
    assert(birth_date <= cutoff, "born after the cutoff");
}
```

- Inputs are **private by default**. `pub` marks the ones that the verifier sees.
- Each `assert` adds constraints. They are the statement being proved.
- `Field` is the circuit's native number type: whole numbers modulo a large prime.
- The commitment here is a salted hash. The Pedersen commitment from lesson 4 was needed for its arithmetic. A circuit can simply open the hash *inside* the proof.

`request_id` isn't used in any rule, so the compiler warns about it. It is still useful: public inputs go into the Fiat-Shamir hash, so a proof made for one request fails for another.

## The missing-rule bug

Here is the most important mistake in circuit programming. [`age_check_broken`](../examples/noir/age-proof/circuits/age_check_broken/src/main.nr) leaves out the first `assert`:

```rust
assert(birth_date <= cutoff, "born after the cutoff");   // the only rule
```

It compiles. Every honest user's proof still works, so ordinary tests pass. But nothing links `birth_date` to the commitment, so a minor can enter any date they like and get a valid proof.

A circuit like this is **under-constrained**: it accepts witnesses that it should reject. The proof system isn't broken. It has correctly proved the wrong statement. Tests of honest inputs can't find this, so **write tests that try to cheat**, as [`circuit.test.mjs`](../examples/noir/age-proof/circuit.test.mjs) does.

## Try it

From `examples/noir/age-proof`:

```bash
npm install
npm run build     # compile the circuits
npm test          # check the rules, without building proofs
npm run demo      # create and verify real proofs
```

The demo should print:

```text
proof size: 14656 bytes
born on or before 20081224: true
replayed for another request: false
minor claiming a 1990 birth date: Circuit execution failed: wrong date or salt for this commitment
same lie, broken circuit: true
```

The first run needs internet access, because the prover downloads a public setup file (explained below).

These scripts use Noir's npm packages, so Node.js is the only thing to install. The prover includes native programs for Linux and macOS, and falls back to a slower WebAssembly version elsewhere, such as on Windows. Noir's own command-line tool, `nargo`, uses the same circuit folders. See the [Noir quick start](https://noir-lang.org/docs/getting_started/quick_start) to install it.

## Two proof systems, one statement

Noir compiles the circuit, and a separate **proving backend** creates the proof. This example uses Barretenberg's **UltraHonk**. Compared with lesson 4, for the same age rule:

| | Rust with Bulletproofs | Noir with UltraHonk |
| --- | --- | --- |
| What it can prove | Ranges (in this library's standard use) | Any circuit |
| Proof size here | 608 bytes | 14,656 bytes |
| Time to create here | Tens of milliseconds | A few seconds |
| Trusted setup | None | Universal |
| Adding a new rule | New cryptographic design work | One more `assert` |

A **trusted setup** is a one-time ceremony that creates public parameters from secret random numbers, which must then be destroyed. Anyone who kept *all* of the secrets could forge proofs. Ceremonies have many participants, and one honest participant is enough to keep it safe. **Universal** means one ceremony serves every circuit up to a maximum size.

The specialized tool wins on size and speed for its one job. The general tool wins as soon as the rules get richer.
