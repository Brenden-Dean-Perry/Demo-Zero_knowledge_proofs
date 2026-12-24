using System.Buffers.Binary;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

public readonly record struct Proof(BigInteger Commitment, BigInteger Response);

/// <summary>
/// A non-interactive Schnorr proof: "I know x such that y = G^x", without revealing x.
/// For learning only. BigInteger isn't constant-time, so timing can leak the secret.
/// </summary>
public static class Schnorr
{
    public static (BigInteger Secret, BigInteger PublicKey) CreateKey()
    {
        BigInteger x = Group.RandomExponent();
        return (x, Group.Pow(Group.G, x));
    }

    public static Proof Prove(BigInteger secret, string context)
    {
        BigInteger y = Group.Pow(Group.G, secret);
        BigInteger k = Group.RandomExponent();            // fresh for every proof
        BigInteger r = Group.Pow(Group.G, k);             // 1. commitment
        BigInteger e = Challenge(y, r, context);          // 2. the hash replaces the verifier
        BigInteger s = (k + e * secret) % Group.Q;        // 3. response
        return new Proof(r, s);
    }

    public static bool Verify(BigInteger publicKey, Proof proof, string context) =>
        VerifyWithChallenge(publicKey, proof, Challenge(publicKey, proof.Commitment, context));

    /// <summary>Checks G^s == r * y^e for a given challenge. Shared with <see cref="WeakSchnorr"/>,
    /// so the only difference between the two verifiers is how the challenge is computed.</summary>
    internal static bool VerifyWithChallenge(BigInteger publicKey, Proof proof, BigInteger e)
    {
        // Check untrusted input before doing arithmetic with it.
        if (!Group.Contains(publicKey) || !Group.Contains(proof.Commitment)) return false;
        if (proof.Response < 0 || proof.Response >= Group.Q) return false;

        BigInteger left = Group.Pow(Group.G, proof.Response);
        BigInteger right = proof.Commitment * Group.Pow(publicKey, e) % Group.P;
        return left == right;
    }

    /// <summary>Hashes the whole public statement: the group, the public key, the commitment, and the context.</summary>
    private static BigInteger Challenge(BigInteger publicKey, BigInteger commitment, string context) =>
        Hash("schnorr-demo-v1"u8.ToArray(), ToBytes(Group.P), ToBytes(Group.G),
             ToBytes(publicKey), ToBytes(commitment), Encoding.UTF8.GetBytes(context));

    internal static BigInteger Hash(params byte[][] parts)
    {
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> length = stackalloc byte[4];
        foreach (byte[] part in parts)
        {
            // Length prefixes keep ("ab", "c") and ("a", "bc") from hashing to the same value.
            BinaryPrimitives.WriteInt32BigEndian(length, part.Length);
            sha.AppendData(length);
            sha.AppendData(part);
        }
        return new BigInteger(sha.GetHashAndReset(), isUnsigned: true, isBigEndian: true);
    }

    internal static byte[] ToBytes(BigInteger value) => value.ToByteArray(isUnsigned: true, isBigEndian: true);
}
