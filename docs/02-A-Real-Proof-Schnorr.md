[← Zero-Knowledge Proofs](../README.md) | [Previous: How ZK proofs work](01-How-ZK-Proofs-Work.md) | [Next: Removing the conversation →](03-Removing-the-Conversation.md)

# A real proof: Schnorr

The Schnorr protocol proves the statement **"I know the secret key behind this public key"** without revealing the key. It is small enough to follow by hand, and its three moves appear inside many larger systems.

## The hard problem underneath

We need something easy to do and hard to undo. Take powers of a number and keep only the remainder after dividing by $p$, written "mod $p$":

$$y = g^x \bmod p$$

Going from $x$ to $y$ is fast, even for enormous numbers. Going back from $y$ to $x$ is the **discrete logarithm problem**, and for well-chosen large numbers nobody knows a practical way to do it on an ordinary computer. So $x$ can be a **secret key** and $y$ a **public key**.

We'll use tiny numbers: $p = 23$ and $g = 2$. The powers of 2 mod 23 repeat after 11 steps, since $2^{11} \bmod 23 = 1$. That count, $q = 11$, is the **order** of $g$. Exponents therefore work mod 11, while the results work mod 23.

With the secret $x = 7$, the public key is $y = 2^7 \bmod 23 = 13$.

## The three moves

| Step | Formula | Example |
| --- | --- | --- |
| 1. The prover picks a random one-time number $k$, the **nonce**, and sends the commitment $r$ | $r = g^k \bmod p$ | $k = 5$, so $r = 2^5 \bmod 23 = 9$ |
| 2. The verifier sends a random challenge $e$ | $e$ from 0 to $q - 1$ | $e = 3$ |
| 3. The prover sends the response $s$ | $s = k + e \cdot x \bmod q$ | $s = 5 + 3 \cdot 7 \bmod 11 = 4$ |

The verifier accepts if

$$g^s = r \cdot y^e \pmod p$$

Here $2^4 = 16$, and $9 \cdot 13^3 \bmod 23 = 16$. They match.

**Why it works:** replace each public value with what it was made from. The right side is $g^k \cdot (g^x)^e = g^{k + ex}$, which is $g^s$. The verifier has checked an equation about $x$ without ever seeing $x$.

## The same three properties

**Completeness** is the equation above.

**Soundness.** Without $x$, a cheater can guess the challenge first and build a matching $r$ backward, but that prepares them for only one challenge out of $q$. With $q = 11$ they succeed 1 time in 11. With the 2048-bit group in the next lesson, guessing is hopeless.

There is a deeper reason too. Suppose a prover could answer **two** different challenges, $e_1$ and $e_2$, for the same $r$. Then anyone holding both answers could compute

$$x = \frac{s_1 - s_2}{e_1 - e_2} \bmod q$$

So being able to answer more than one challenge *is* knowing $x$. This is why Schnorr is called a **proof of knowledge**: it shows that the prover knows the secret, not only that one exists.

> [!CAUTION]
> The same formula is a real danger. If a prover ever uses the same nonce $k$ for two proofs, anyone can compute the secret key. The nonce must be fresh and unpredictable every time.

**Zero knowledge.** The response $s$ contains $x$, but it is masked by $k$, which is random and never revealed. A simulator can pick $s$ and $e$ first, then compute the $r$ that fits: $r = g^s \cdot y^{-e}$. It never uses $x$.

<details>
<summary>A precise note: honest verifiers</summary>

This simulator assumes that the verifier picks $e$ at random, as it should. The basic protocol is therefore **honest-verifier zero-knowledge**. The next lesson replaces the verifier's choice with a hash, which also takes that choice away from a dishonest verifier.

</details>

## Try it

[`schnorr.py`](../examples/python/schnorr.py) runs all of this. Its numbers are small enough to list every possible transcript, so it can check the zero-knowledge claim completely instead of sampling:

```bash
python examples/python/schnorr.py
```

```text
1. Honest proof
   public key y = 13, commitment r = 9, challenge e = 3, response s = 4
   left side  G^s     = 16
   right side r * y^e = 16
   accepted: True

2. Cheater who guesses the challenge in advance
   prepared for e = 4; accepted for e in [4] out of 11 possible challenges

3. Reused nonce
   answers 4 and 6 to challenges 3 and 8 reveal x = 7

4. Simulator
   121 possible real transcripts, 121 fake ones, identical: True
```

Part 4 is the simulator argument from lesson 1, made exact: transcripts made *with* the secret and *without* it are the same set.
