[← Zero-Knowledge Proofs](../README.md) | [Previous: Removing the conversation](03-Removing-the-Conversation.md) | [Next: Circuits with Noir →](05-Circuits-with-Noir.md)

# Commitments and range proofs

Back to the bar. We want to prove **"I was born on or before this date"** without revealing the birth date. That takes two new tools: a way to lock in a hidden value, and a way to prove that a hidden number isn't negative.

## Commitments

A **commitment** is like a sealed envelope with a value inside. It has two properties:

- **Hiding:** nobody can tell what is inside from the outside.
- **Binding:** whoever sealed it can't change the contents later.

A plain hash of the date would not be hiding. There are only about 40,000 birth dates in the last 110 years, so anyone could hash them all and compare. A commitment therefore mixes in a large random number, here called the **salt** (also known as the *blinding factor*).

This example uses a **Pedersen commitment**:

$$C = v \cdot B + t \cdot H$$

$v$ is the hidden value and $t$ is the salt. $B$ and $H$ are fixed public points on an elliptic curve. A **curve point** plays the same role as the powers of $g$ in the Schnorr lesson: multiplying a point by a number is easy, and undoing it is the discrete logarithm problem.

## Doing math on sealed envelopes

Pedersen commitments have a surprising property: you can do arithmetic on the contents without opening them. This is called being **homomorphic**.

Write dates as numbers in the form `YYYYMMDD`, so earlier dates are smaller. Given a commitment $C$ to a birth date and a public cutoff, anyone can compute

$$D = \text{cutoff} \cdot B - C$$

$D$ is a commitment to $\text{cutoff} - \text{birth date}$. The verifier can build it without knowing the birth date.

The age rule is now simple: **the difference must not be negative.**

| Born | Cutoff | Difference | Old enough? |
| --- | --- | --- | --- |
| 19900412 | 20081224 | 180812 | Yes |
| 20150601 | 20081224 | −69377 | No |

## Range proofs

"Not negative" is trickier than it looks. Cryptographic numbers wrap around, like a clock: one step below 0 is an enormous positive number. So we prove something stronger, that the difference fits in 32 bits, meaning it is between $0$ and $2^{32} - 1$. A negative difference wraps to a number around 250 bits long and can't fit.

This is a **range proof**. The idea is to write the number in binary and prove two facts about the hidden bits $b_i$:

- Each one is really a bit: $b_i \cdot (b_i - 1) = 0$, which is true only for 0 and 1.
- Together they make the number: $\sum b_i \cdot 2^i = \text{difference}$.

**Bulletproofs** is a proof system that combines all of these checks into one compact proof. It needs no special setup, and the proof grows only slowly (logarithmically) as the number of bits grows.

## The code

The example uses the `bulletproofs` crate. This is the central part of the verifier:

```rust
// Compute the commitment to the difference without knowing what is inside it.
let difference = Scalar::from(cutoff) * generators.B - commitment;
```

The prover knows both hidden values, so it proves that the same difference is in range:

```rust
let (proof, _) = RangeProof::prove_single(
    &BulletproofGens::new(BITS, 1),
    &PedersenGens::default(),
    &mut transcript(cutoff, request_id),
    u64::from(difference),
    &-salt,
    BITS,
)
```

The `transcript` is Fiat-Shamir from the previous lesson. The cutoff and request ID go into it, so they are tied to the proof.

## Try it

The proof logic is in [`lib.rs`](../examples/rust/age-proof/src/lib.rs), and the command-line wrapper is in [`main.rs`](../examples/rust/age-proof/src/main.rs). From `examples/rust/age-proof`:

```bash
cargo test --release
cargo run --release -- demo
```

```text
commitment: c8bda5a04adc7797...   (random, so yours will differ)
proof size: 608 bytes
born on or before 20081224: true
replayed for another request: false
minor claiming a 1990 birth date: false
```

The last line is soundness at work. The minor's commitment contains 2015, so a proof about 1990 doesn't match it.

Range proofs are excellent at one job. For rules like "born before the cutoff **and** living in one of these countries," you want a system that can prove any program.
