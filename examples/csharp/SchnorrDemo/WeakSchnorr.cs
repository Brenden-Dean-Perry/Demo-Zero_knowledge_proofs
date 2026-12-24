using System.Numerics;

/// <summary>
/// DELIBERATELY BROKEN. The challenge leaves out the public key, a mistake called weak Fiat-Shamir.
/// It lets anyone build an accepted proof for a public key whose secret they don't know.
/// </summary>
public static class WeakSchnorr
{
    /// <summary>The same checks as <see cref="Schnorr.Verify"/>, with a weaker challenge.</summary>
    public static bool Verify(BigInteger publicKey, Proof proof) =>
        Schnorr.VerifyWithChallenge(publicKey, proof, Challenge(proof.Commitment));

    public static (BigInteger PublicKey, Proof Proof) Forge()
    {
        // Squaring lands in the subgroup without telling us the exponent of r.
        BigInteger r = BigInteger.ModPow(Group.RandomExponent(), 2, Group.P);
        BigInteger s = Group.RandomExponent();
        BigInteger e = Challenge(r);

        // The challenge is already fixed, so solve G^s = r * y^e for y.
        BigInteger inverseOfR = Group.Pow(r, Group.P - 2);
        BigInteger inverseOfE = BigInteger.ModPow(e, Group.Q - 2, Group.Q);
        BigInteger y = Group.Pow(Group.Pow(Group.G, s) * inverseOfR % Group.P, inverseOfE);
        return (y, new Proof(r, s));
    }

    /// <summary>The mistake: only the commitment is hashed. The public key is missing.</summary>
    private static BigInteger Challenge(BigInteger commitment) => Schnorr.Hash(Schnorr.ToBytes(commitment));
}
