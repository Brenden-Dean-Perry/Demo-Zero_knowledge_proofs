[← Zero-Knowledge Proofs](../README.md) | [Previous: Circuits with Noir](05-Circuits-with-Noir.md) | [Next: Using ZK proofs safely →](07-Using-ZK-Proofs-Safely.md)

# Calling Rust and Noir from C#

Most proving tools are written in Rust, C++, or JavaScript. A .NET app can still use them: keep the business logic in C#, and hand the cryptography to an established tool.

## The design

Both tools from the last two lessons accept the same three commands. Each reads one JSON object from standard input and writes one to standard output:

| Command | Input | Output |
| --- | --- | --- |
| `commit` | `birthDate` | `commitment`, `salt` |
| `prove` | `birthDate`, `salt`, `commitment`, `cutoff`, `requestId` | `proof` |
| `verify` | `commitment`, `cutoff`, `requestId`, `proof` | `valid` |

Because the contract is the same, one C# class, [`ExternalProver`](../examples/csharp/ToolchainDemo/ExternalProver.cs), can drive both:

```csharp
var rust = new ExternalProver("Rust (Bulletproofs)", rustFolder, rustBinary);
var noir = new ExternalProver("Noir (UltraHonk)", noirFolder, "node", "cli.mjs");
```

The rest of the program doesn't know which one it is using. The proofs are not interchangeable, though: each verifier understands only its own system.

Three details matter when you start a process that handles secrets:

- **Send secrets through standard input, not arguments.** Other programs on the computer can often read command-line arguments.
- **Read the output streams while writing the input.** If a pipe fills up while nobody is reading, both processes wait forever.
- **Set a timeout.** Creating a proof can be slow, and a stuck tool shouldn't freeze your app.

## Who does what

The demo adds the missing piece from the README: *why should anyone believe the commitment?* An **issuer** checks the real document once and signs the commitment.

```mermaid
sequenceDiagram
    participant I as Issuer (licensing office)
    participant H as Holder (you)
    participant V as Verifier (shop)
    I->>H: Commitment, salt, and signature
    V->>H: Cutoff date and fresh request ID
    Note over H: Create the proof.<br/>Birth date and salt stay here
    H->>V: Commitment, signature, and proof
    Note over V: 1. Is the signature from the issuer?<br/>2. Is the proof valid for MY cutoff and request ID?
```

The verifier uses **its own** cutoff and request ID, never copies sent by the holder. Otherwise the holder could prove a true statement about a cutoff of their own choosing.

In the demo, one program plays all three roles. In a real system they are separate, and the verifier never receives the birth date or the salt.

## Try it

Build the [Rust](04-Commitments-and-Range-Proofs.md#try-it) and [Noir](05-Circuits-with-Noir.md#try-it) examples first, then:

```bash
dotnet run --project examples/csharp/ToolchainDemo
```

You should see this, with different timings:

```text
Rust (Bulletproofs)
  proof: 608 bytes, created in 24 ms
  commitment signed by issuer: True
  holder is 18 or older:       True
  replayed for a new request:  False

Noir (UltraHonk)
  proof: 14,656 bytes, created in 2,647 ms
  commitment signed by issuer: True
  holder is 18 or older:       True
  replayed for a new request:  False
```

To run only one of them, add `-- rust` or `-- noir` to the command.

## Other ways to connect them

Starting a process is the simplest option, and it keeps the tool isolated from your app. It also starts a new process for every call. If that becomes a bottleneck, there are two common alternatives:

- **A long-running service** that your app calls over HTTP or gRPC. It suits slow provers and heavy traffic.
- **P/Invoke**, which calls a native library directly inside your process. Rust can expose C-style functions for this. It is the fastest option, but you must manage memory across the boundary, and a crash in the library takes your app down with it.
