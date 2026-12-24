bool allAsExpected = true;

var (secret, publicKey) = Schnorr.CreateKey();
Proof proof = Schnorr.Prove(secret, context: "login:shop.example:request-42");

Console.WriteLine("Schnorr proof of knowledge");
Print("valid proof", Schnorr.Verify(publicKey, proof, "login:shop.example:request-42"), expected: true);
Print("changed response", Schnorr.Verify(publicKey, proof with { Response = proof.Response - 1 }, "login:shop.example:request-42"), expected: false);
Print("replayed for another request", Schnorr.Verify(publicKey, proof, "login:shop.example:request-43"), expected: false);
Print("checked against another key", Schnorr.Verify(Schnorr.CreateKey().PublicKey, proof, "login:shop.example:request-42"), expected: false);

Console.WriteLine();
Console.WriteLine("Forged proof, made without any secret");
var (forgedKey, forgedProof) = WeakSchnorr.Forge();
Print("weak verifier", WeakSchnorr.Verify(forgedKey, forgedProof), expected: true);
Print("correct verifier", Schnorr.Verify(forgedKey, forgedProof, "login:shop.example:request-42"), expected: false);

if (!allAsExpected)
    Console.Error.WriteLine("\nUnexpected result: see the output above.");
return allAsExpected ? 0 : 1;

void Print(string name, bool accepted, bool expected)
{
    Console.WriteLine($"  {name,-29} {(accepted ? "accepted" : "rejected")}");
    allAsExpected &= accepted == expected;
}
