# Zero-Knowledge Proofs

A hands-on guide to what zero-knowledge proofs are and how to build them, with runnable examples in Python, C#, and Rust, and a look at circuits in Noir.

## What is a zero-knowledge proof?

You show your ID to get into a bar. The person at the door needs one fact: *are you old enough?* Your ID also gives them your name, address, and exact birth date.

A **zero-knowledge proof** (ZKP) lets you prove that one fact and nothing else. More precisely, it is a method for one party, the **prover**, to convince another, the **verifier**, that a statement is true, without revealing anything beyond the fact that it is true.

A second everyday picture: your friend is colorblind and holds two balls that look identical to them. You say one is red and one is green. To test you, they hide the balls, secretly swap them or not, and show them again. You say whether they swapped. If the balls were really identical, you could only guess, and you would be wrong half the time. After 20 correct answers in a row, the chance that you were guessing is about 1 in a million. Your friend is convinced the balls differ, but still doesn't know which one is red.

## What problem does it solve?

Normally, proving something means handing over the evidence. That creates two problems:

- **Too much is revealed.** The verifier sees, and may store, sell, or leak, data it never needed.
- **Checking can be expensive.** To check a long computation, the obvious way is to run it again.

| Task | Without a ZKP | With a ZKP |
| --- | --- | --- |
| Prove you are over 18 | Show your full birth date | Prove "born on or before the cutoff" |
| Log in | Send a password to the server | Prove you know the secret; it never leaves your device |
| Make a private payment | Publish sender, receiver, and amount | Prove the payment follows the rules, and hide the details |
| Check a huge computation | Run it again | Check one short proof |

The last row uses a property called **succinctness**: some proof systems make proofs that are much smaller, and much faster to check, than the original work. It is separate from zero knowledge, but many modern systems offer both.

## Why were they developed?

In 1985, Shafi Goldwasser, Silvio Micali, and Charles Rackoff asked an unusual question: *how much knowledge does a proof give away?* A normal proof usually shows **why** something is true, which is more than the single yes-or-no fact you wanted to establish. [Their paper](https://crypto.cs.mcgill.ca/~crepeau/COMP647/2007/TOPIC02/GMR89.pdf) defined a way to measure that extra knowledge, and showed that for some problems it can be zero.

The idea was theoretical at first. It became practical in steps: in 1986, Amos Fiat and Adi Shamir showed how to replace the back-and-forth conversation with a hash function, and in the 2010s, researchers found general systems with proofs small enough for everyday use. Private payments and blockchain scaling then paid for much of the tooling this guide uses.

## What a ZKP does not do

A proof covers exactly the statement you wrote, and nothing around it. "I know a birth date that matches this commitment" says nothing about whether the birth date is *yours* or *real*. Something else, such as a signature from a licensing office, has to supply that trust. This comes up again in [lesson 6](docs/06-Calling-Rust-from-CSharp.md) and [lesson 7](docs/07-Using-ZK-Proofs-Safely.md).

## Lessons

Read them in order. Each one builds on terms from the one before.

| Lesson | What you learn | Example |
| --- | --- | --- |
| [1. How ZK proofs work](docs/01-How-ZK-Proofs-Work.md) | The three properties, and why repetition convinces | Python |
| [2. A real proof: Schnorr](docs/02-A-Real-Proof-Schnorr.md) | The math, with numbers you can check by hand | Python |
| [3. Removing the conversation](docs/03-Removing-the-Conversation.md) | Non-interactive proofs, and how one missing hash input breaks them | C#, no packages |
| [4. Commitments and range proofs](docs/04-Commitments-and-Range-Proofs.md) | Proving an age rule about a hidden date | Rust |
| [5. Circuits with Noir](docs/05-Circuits-with-Noir.md) | Writing any statement as a program | Noir, read-only* |
| [6. Calling Rust from C#](docs/06-Calling-Rust-from-CSharp.md) | Using other toolchains from a .NET app | C# |
| [7. Using ZK proofs safely](docs/07-Using-ZK-Proofs-Safely.md) | Common mistakes, choosing a tool, and next steps | |

Lessons 4 and 5 prove the **same statement** with two different kinds of proof system, so you can compare them.

\* Lesson 5 has no runnable example, because Noir's tools don't run on Windows. It shows the complete circuit, and explains how to try it on Linux, macOS, or WSL.

## Run the examples

You only need the tools for the lessons you want to try.

| Tool | Used in |
| --- | --- |
| [Python 3](https://www.python.org/downloads/) | Lessons 1 and 2 |
| [.NET 10 SDK](https://dotnet.microsoft.com/download) | Lessons 3 and 6 |
| [Rust](https://rustup.rs/) | Lessons 4 and 6 |

```bash
# Lessons 1 and 2
python examples/python/color_balls.py
python examples/python/schnorr.py

# Lesson 3
dotnet run --project examples/csharp/SchnorrDemo

# Lesson 4 (from examples/rust/age-proof)
cargo test --release
cargo run --release -- demo

# Lesson 6 (after building lesson 4)
dotnet run --project examples/csharp/ToolchainDemo
```

To run them all at once and get a pass/fail summary, run `.\run-examples.ps1` in PowerShell. Each example exits with an error if a result differs from what its lesson expects. Examples whose tool isn't installed are skipped.

> [!WARNING]
> This is teaching code. It hasn't been audited, and some of it is broken on purpose to show what goes wrong. Don't use it to protect real secrets.
