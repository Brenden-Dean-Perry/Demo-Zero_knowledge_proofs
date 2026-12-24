using System.Numerics;

/// <summary>
/// DELIBERATELY BROKEN. The challenge leaves out the public key, a mistake called weak Fiat-Shamir.
/// It lets anyone build an accepted proof for a public key whose secret they don't know.
/// </summary>
public static class WeakSchnorr
{
    public static bool Verify(BigInteger publicKey, Proof proof)
    {
        if (!Group.Contains(publicKey) || !Group.Contains(proof.Commitment)) return false;
        BigInteger e = Schnorr.Hash(Schnorr.ToBytes(proof.Commitment)); // the public key is missing
        return Group.Pow(Group.G, proof.Response)
            == proof.Commitment * Group.Pow(publicKey, e) % Group.P;
    }

    public static (BigInteger PublicKey, Proof Proof) Forge()
    {
        // Squaring lands in the subgroup without telling us the exponent of r.
        BigInteger r = BigInteger.ModPow(Group.RandomExponent(), 2, Group.P);
        BigInteger s = Group.RandomExponent();
        BigInteger e = Schnorr.Hash(Schnorr.ToBytes(r));

        // The challenge is already fixed, so solve G^s = r * y^e for y.
        BigInteger inverseOfR = Group.Pow(r, Group.P - 2);
        BigInteger inverseOfE = BigInteger.ModPow(e, Group.Q - 2, Group.Q);
        BigInteger y = Group.Pow(Group.Pow(Group.G, s) * inverseOfR % Group.P, inverseOfE);
        return (y, new Proof(r, s));
    }
}
