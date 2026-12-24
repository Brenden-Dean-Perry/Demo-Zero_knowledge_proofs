[← Zero-Knowledge Proofs](../README.md) | [Previous: Calling Rust from C#](06-Calling-Rust-from-CSharp.md)

# Using ZK proofs safely

ZK bugs are quiet. A broken web page looks broken, but a broken circuit keeps accepting proofs, including false ones. A [study of 141 real vulnerabilities](https://arxiv.org/abs/2402.15293) in SNARK systems (a widely used family of short proofs) found that developers especially struggle to write circuits with no missing constraints.

## Common mistakes

| Mistake | What goes wrong | What to do |
| --- | --- | --- |
| A missing constraint | False statements are accepted ([lesson 5](05-Circuits-with-Noir.md#the-missing-rule-bug)) | Write tests that try to cheat, and get an audit |
| An incomplete Fiat-Shamir hash | Proofs can be forged ([lesson 3](03-Removing-the-Conversation.md#what-goes-into-the-hash)) | Use a library that handles the whole transcript |
| A reused nonce | The secret key leaks ([lesson 2](02-A-Real-Proof-Schnorr.md#the-same-three-properties)) | Fresh, secure randomness for every proof |
| No request ID | A copied proof works again | Have the verifier issue single-use IDs |
| A hash without a salt | Small sets of values can be guessed ([lesson 4](04-Commitments-and-Range-Proofs.md#commitments)) | Mix in a large random salt |
| Trusting the prover's public inputs | A true proof of the wrong statement | Have the verifier supply its own values |

## What the proof doesn't hide

Zero knowledge covers the private inputs. Information can still escape around the proof:

- **Public inputs are public.** Choose them carefully.
- **A reused commitment is a tracking ID.** Our demo shows the same commitment to every shop, so shops could compare notes and recognize the same person. Real credential systems avoid this, for example by checking the issuer's signature *inside* the proof and keeping the commitment private.
- **Repeated questions add up.** "Over 18?" reveals little. Asking about many cutoffs reveals the birth date.
- **Everything else still counts.** IP addresses, timing, and accounts can identify someone, whatever the proof hides.

The demo also doesn't stop someone from *lending* their credential. Real systems tie it to a key held on the owner's device.

## Do you need a ZKP?

A ZKP is worth its complexity when at least one of these is true:

- The verifier must not see the data.
- Many parties must check an expensive computation cheaply.

If everyone already trusts one server, a normal database check is simpler. If the issuer can be asked in advance, a signed statement that says only "over 18" may be enough. If you only need to log in without a password, passkeys already do that well.

## Choosing a tool

| Approach | Good for | Trade-off |
| --- | --- | --- |
| A specialized protocol (Schnorr, Bulletproofs) | One narrow statement, with small proofs | Each new kind of rule needs new design work |
| A circuit language (Noir, Circom) | Custom rules, with good performance | You must think in constraints |
| A **zkVM** (RISC Zero, SP1), which proves that an ordinary program ran correctly | Existing Rust code and complex logic | Creating proofs takes much more computing power |

Also compare the assumptions underneath. Schnorr, Bulletproofs, and UltraHonk all rely on the discrete logarithm problem or related ones, which a large enough quantum computer could solve. **STARKs**, another family, rely on hash functions instead. They are believed to resist quantum attacks, usually at the cost of larger proofs.

## Where to go next

Try extending the examples:

1. On Linux, macOS, or WSL, build the Noir circuit from lesson 5. Then add a country code to its commitment, and prove it is on an allowed list.
2. Add a cheating test for your new rule. Then delete the rule and confirm that the test catches it.
3. Turn the Rust tool into a small web service, and call it from C#.

Further reading:

- [Noir documentation](https://noir-lang.org/docs/)
- [ZK bug tracker](https://github.com/0xPARC/zk-bug-tracker): real bugs, with explanations
- [Zero-Knowledge Proof Frameworks: A Survey](https://arxiv.org/abs/2502.07063): a comparison of available tools
