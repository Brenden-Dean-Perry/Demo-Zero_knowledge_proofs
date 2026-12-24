var (secret, publicKey) = Schnorr.CreateKey();
Proof proof = Schnorr.Prove(secret, context: "login:shop.example:request-42");

Console.WriteLine("Schnorr proof of knowledge");
Print("valid proof", Schnorr.Verify(publicKey, proof, "login:shop.example:request-42"));
Print("changed response", Schnorr.Verify(publicKey, proof with { Response = proof.Response - 1 }, "login:shop.example:request-42"));
Print("replayed for another request", Schnorr.Verify(publicKey, proof, "login:shop.example:request-43"));
Print("checked against another key", Schnorr.Verify(Schnorr.CreateKey().PublicKey, proof, "login:shop.example:request-42"));

Console.WriteLine();
Console.WriteLine("Forged proof, made without any secret");
var (forgedKey, forgedProof) = WeakSchnorr.Forge();
Print("weak verifier", WeakSchnorr.Verify(forgedKey, forgedProof));
Print("correct verifier", Schnorr.Verify(forgedKey, forgedProof, "login:shop.example:request-42"));

static void Print(string name, bool accepted) =>
    Console.WriteLine($"  {name,-29} {(accepted ? "accepted" : "rejected")}");
