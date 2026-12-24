[← Zero-Knowledge Proofs](../README.md) | [Previous: A real proof: Schnorr](02-A-Real-Proof-Schnorr.md) | [Next: Commitments and range proofs →](04-Commitments-and-Range-Proofs.md)

# Removing the conversation

The Schnorr protocol needs both sides online at once. Often you want a proof you can put in a file or an HTTP request, for anyone to check later. That is a **non-interactive** proof.

## The Fiat-Shamir transform

The verifier has one job: pick a challenge that the prover couldn't predict when choosing the commitment. A **cryptographic hash** can do that job. The prover computes

$$e = H(\text{statement}, r, \text{context})$$

where $H$ is a hash such as SHA-256. This is the **Fiat-Shamir transform**.

The prover can't choose $r$ to suit the challenge, because any change to $r$ gives a completely different $e$. The verifier computes the same hash, so it knows the challenge wasn't handpicked.

In C#, the whole prover is four lines of math:

```csharp
BigInteger k = Group.RandomExponent();            // fresh for every proof
BigInteger r = Group.Pow(Group.G, k);             // 1. commitment
BigInteger e = Challenge(y, r, context);          // 2. the hash replaces the verifier
BigInteger s = (k + e * secret) % Group.Q;        // 3. response
```

**Size now matters more.** An online cheater gets one try per conversation. An offline cheater can try billions of commitments privately and publish only the lucky one. Eleven possible challenges would fall instantly, so real systems use very large challenge spaces. This example uses the full 256 bits of SHA-256.

## What goes into the hash

Anything left out of the hash is something an attacker may be able to change.

### Leave out the context, and proofs can be replayed

A non-interactive proof is just data, so anyone who sees it can copy it. The **context** ties a proof to one purpose, such as `login:shop.example:request-42`. The verifier should create a new request ID each time and accept it only once. A copied proof then fails for the next request.

### Leave out the statement, and proofs can be forged

This mistake is called **weak Fiat-Shamir**. Suppose the challenge is only $H(r)$, without the public key $y$. An attacker can:

1. Pick any $r$ and $s$.
2. Compute $e = H(r)$. It is now fixed, and $y$ hasn't been chosen yet.
3. Solve the verifier's equation for $y$: $\; y = (g^s \cdot r^{-1})^{1/e}$.

The result is an accepted proof for a public key whose secret *nobody* knows. When $y$ is part of the hash, step 2 is impossible, because changing $y$ changes $e$.

This is not only a classroom mistake. In 2022, Trail of Bits found it in several real proof libraries and named it [Frozen Heart](https://blog.trailofbits.com/2022/04/13/part-1-coordinated-disclosure-of-vulnerabilities-affecting-girault-bulletproofs-and-plonk/).

## Try it

The example is pure C# and uses no packages:

| File | Purpose |
| --- | --- |
| [`Group.cs`](../examples/csharp/SchnorrDemo/Group.cs) | A standard 2048-bit group, and safe random exponents |
| [`Schnorr.cs`](../examples/csharp/SchnorrDemo/Schnorr.cs) | The correct prover and verifier |
| [`WeakSchnorr.cs`](../examples/csharp/SchnorrDemo/WeakSchnorr.cs) | The broken verifier, and the forgery |

```bash
dotnet run --project examples/csharp/SchnorrDemo
```

```text
Schnorr proof of knowledge
  valid proof                   accepted
  changed response              rejected
  replayed for another request  rejected
  checked against another key   rejected

Forged proof, made without any secret
  weak verifier                 accepted
  correct verifier              rejected
```

Two details in the code are easy to overlook:

- **`Verify` checks its inputs first.** It confirms that each value belongs to the expected group before using it. Values from a prover are untrusted input.
- **`BigInteger` is not constant-time.** Its running time depends on the numbers, so careful measurement can leak a secret. This is called a **timing side channel**, and it is one reason why real systems use dedicated cryptography libraries.

Schnorr proves one kind of statement: "I know this key." The next lesson proves something about a hidden *value*.
