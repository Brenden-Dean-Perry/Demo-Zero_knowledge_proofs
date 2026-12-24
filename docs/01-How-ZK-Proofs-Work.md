[← Zero-Knowledge Proofs](../README.md) | [Next: A real proof: Schnorr →](02-A-Real-Proof-Schnorr.md)

# How ZK proofs work

Every zero-knowledge proof involves two roles and one hidden value:

| Term | Meaning | In the ball game |
| --- | --- | --- |
| **Statement** | The public claim being proved | "These balls have different colors" |
| **Prover** | The party making the claim | You |
| **Verifier** | The party checking it | Your colorblind friend |
| **Witness** | The private information that makes the claim true | What you can see: which ball is which |

## Commit, challenge, respond

The ball game has a shape that you'll see in almost every proof in this guide:

```mermaid
sequenceDiagram
    participant P as Prover
    participant V as Verifier
    P->>V: Commitment: fixes something in advance
    V->>P: Challenge: a random question
    P->>V: Response: easy with the witness, a guess without it
    Note over V: Accept or reject
```

In the ball game, the two balls you hand over are the **commitment**: you can't repaint them later. The secret swap is the **challenge**, and "you swapped them" is the **response**.

The randomness is what makes this work. If you knew in advance which rounds would have a swap, you could answer correctly with two identical balls.

## The three properties

A proof system must have all three.

**Completeness.** If the statement is true and both sides follow the rules, the verifier accepts. You can see the colors, so you are always right.

**Soundness.** If the statement is false, a cheating prover is accepted only with a tiny probability, called the **soundness error**. With identical balls, a guess succeeds half the time. Rounds are independent, so the chance of surviving $n$ rounds is

$$\left(\frac{1}{2}\right)^n$$

In other words, each extra round halves a cheater's chances. This is a real difference from an ordinary mathematical proof: the verifier is not *absolutely* certain, but can make the doubt as small as it likes.

**Zero knowledge.** The verifier learns nothing except that the statement is true.

## How can anyone show that *nothing* was learned?

"Nothing leaks" sounds impossible to demonstrate. The definition uses a clever test called a **simulator**.

Suppose your friend films the whole game. Could they have made an equally convincing film alone, without you? Yes: decide on the swaps beforehand, then read out the matching answers. The fake film looks exactly like the real one. Since your friend could have produced it without your help, the real film can't contain anything you taught them.

That is the formal definition: a proof is zero-knowledge if a simulator that **doesn't know the witness** can produce transcripts that can't be told apart from real ones.

This raises a fair question: *if fakes are so easy, why was your friend convinced?* Because your friend was there, choosing the swaps at random in real time. The faker controls the order of events and the prover does not. A film of the game would rightly convince nobody else.

## Try it

[`color_balls.py`](../examples/python/color_balls.py) plays the game with an honest prover and with a cheater who has identical balls:

```bash
python examples/python/color_balls.py
```

```text
Honest prover, 20 rounds: accepted

Cheating prover:
rounds  simulated  theory (1/2^n)
     1   50.0430%   50.0000%
     2   25.0235%   25.0000%
     5    3.1185%    3.1250%
    10    0.0955%    0.0977%
    20  too rare   0.000095% (about 1 in 1,048,576)
```

The simulated results follow the formula closely.

Balls are fine for intuition, but a computer needs a secret made of numbers. That is the next lesson.
