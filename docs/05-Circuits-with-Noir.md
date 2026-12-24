[← Zero-Knowledge Proofs](../README.md) | [Previous: Commitments and range proofs](04-Commitments-and-Range-Proofs.md) | [Next: Calling Rust from C# →](06-Calling-Rust-from-CSharp.md)

# Circuits with Noir

> [!NOTE]
> This lesson has no runnable example. Noir's tools don't run on Windows: the npm compiler crashes there, and the `nargo` command-line tool supports only Linux and macOS. The code below is complete, so you can try it on Linux, macOS, or WSL (see [Try it yourself](#try-it-yourself)).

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

**Noir** is a language for writing circuits, with syntax based on Rust. This is the full age check, in a file called `src/main.nr`:

```rust
// "I know a birth date and salt that match this commitment, and the date is on or before the cutoff."
fn main(
    birth_date: u32,              // private, as YYYYMMDD
    salt: [u8; 32],               // private
    commitment: pub [u8; 32],
    cutoff: pub u32,
    request_id: pub Field,        // not used below, but as a public input it is still tied to the proof
) {
    // Rule 1: the private values match the commitment from the issuer.
    let date_bytes: [u8; 4] = (birth_date as Field).to_be_bytes();
    let mut message = [0; 36];
    for i in 0..4 {
        message[i] = date_bytes[i];
    }
    for i in 0..32 {
        message[4 + i] = salt[i];
    }
    assert(std::hash::blake2s(message) == commitment, "wrong date or salt for this commitment");

    // Rule 2: the birth date is on or before the cutoff.
    assert(birth_date <= cutoff, "born after the cutoff");
}
```

- Inputs are **private by default**. `pub` marks the ones that the verifier sees.
- Each `assert` adds constraints. They are the statement being proved.
- `Field` is the circuit's native number type: whole numbers modulo a large prime.
- The commitment here is a salted hash. The Pedersen commitment from lesson 4 was needed for its arithmetic. A circuit can simply open the hash *inside* the proof.

`request_id` isn't used in any rule, so the compiler warns about it. It is still useful: public inputs go into the Fiat-Shamir hash, so a proof made for one request fails for another.

## The missing-rule bug

Here is the most important mistake in circuit programming. This version leaves out rule 1:

```rust
// DELIBERATELY BROKEN: nothing links birth_date to the commitment, so any date can be claimed.
fn main(
    birth_date: u32,
    salt: [u8; 32],
    commitment: pub [u8; 32],
    cutoff: pub u32,
    request_id: pub Field,
) {
    assert(birth_date <= cutoff, "born after the cutoff");   // the only rule
}
```

It compiles. Every honest user's proof still works, so ordinary tests pass. But nothing links `birth_date` to the commitment, so a minor can enter any date they like and get a valid proof.

A circuit like this is **under-constrained**: it accepts witnesses that it should reject. The proof system isn't broken. It has correctly proved the wrong statement. Tests of honest inputs can't find this, so **write tests that try to cheat**: give the circuit a commitment to a 2015 birth date together with a claimed 1990 date, and check that it is rejected. Against the broken version, that test fails, which is exactly what you want it to catch.

## Try it yourself

On Linux, macOS, or WSL:

1. Install `nargo` by following the [Noir quick start](https://noir-lang.org/docs/getting_started/quick_start).
2. Run `nargo new age_check`, and replace `src/main.nr` with the circuit above.
3. Run `nargo check`. It creates `Prover.toml`, where you enter the inputs.
4. Run `nargo execute` to check the rules. To create and verify real proofs, the quick start shows how to use the Barretenberg `bb` tool.

Noir also has npm packages for working from JavaScript: `@noir-lang/noir_wasm` compiles circuits, and `@noir-lang/noir_js` with `@aztec/bb.js` creates proofs. At the time of writing, the compiler package crashes on Windows too.

## Two proof systems, one statement

Noir compiles the circuit, and a separate **proving backend** creates the proof. A common choice is Barretenberg's **UltraHonk**. Compared with lesson 4, for the same age rule:

| | Rust with Bulletproofs | Noir with UltraHonk |
| --- | --- | --- |
| What it can prove | Ranges (in this library's standard use) | Any circuit |
| Proof size | 608 bytes | About 15 KB |
| Time to create | Tens of milliseconds | A few seconds |
| Trusted setup | None | Universal |
| Adding a new rule | New cryptographic design work | One more `assert` |

A **trusted setup** is a one-time ceremony that creates public parameters from secret random numbers, which must then be destroyed. Anyone who kept *all* of the secrets could forge proofs. Ceremonies have many participants, and one honest participant is enough to keep it safe. **Universal** means one ceremony serves every circuit up to a maximum size.

The specialized tool wins on size and speed for its one job. The general tool wins as soon as the rules get richer.
