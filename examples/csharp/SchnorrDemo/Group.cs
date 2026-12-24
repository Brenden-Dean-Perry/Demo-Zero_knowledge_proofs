using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;

/// <summary>
/// The 2048-bit group from RFC 3526 (group 14). P is a safe prime: P = 2Q + 1 with Q also prime.
/// G = 2 generates the subgroup of prime order Q.
/// </summary>
public static class Group
{
    public static readonly BigInteger P = BigInteger.Parse(
        "0" + // keeps the parsed hex number positive
        "FFFFFFFFFFFFFFFFC90FDAA22168C234C4C6628B80DC1CD129024E088A67CC74" +
        "020BBEA63B139B22514A08798E3404DDEF9519B3CD3A431B302B0A6DF25F1437" +
        "4FE1356D6D51C245E485B576625E7EC6F44C42E9A637ED6B0BFF5CB6F406B7ED" +
        "EE386BFB5A899FA5AE9F24117C4B1FE649286651ECE45B3DC2007CB8A163BF05" +
        "98DA48361C55D39A69163FA8FD24CF5F83655D23DCA3AD961C62F356208552BB" +
        "9ED529077096966D670C354E4ABC9804F1746C08CA18217C32905E462E36CE3B" +
        "E39E772C180E86039B2783A2EC07A28FB5C55DF06F4C52C9DE2BCBF695581718" +
        "3995497CEA956AE515D2261898FA051015728E5A8AACAA68FFFFFFFFFFFFFFFF",
        NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    public static readonly BigInteger Q = (P - 1) / 2;
    public static readonly BigInteger G = 2;

    public static BigInteger Pow(BigInteger value, BigInteger exponent) =>
        BigInteger.ModPow(value, exponent, P);

    /// <summary>True if the value belongs to the subgroup of order Q (and isn't the trivial element 1).</summary>
    public static bool Contains(BigInteger value) =>
        value > 1 && value < P && Pow(value, Q).IsOne;

    /// <summary>A uniformly random exponent from 1 to Q - 1.</summary>
    public static BigInteger RandomExponent()
    {
        Span<byte> bytes = stackalloc byte[Q.GetByteCount(isUnsigned: true)];
        while (true)
        {
            RandomNumberGenerator.Fill(bytes);
            bytes[0] &= 0x7F; // Q has 2047 bits, so drop the top bit
            var candidate = new BigInteger(bytes, isUnsigned: true, isBigEndian: true);
            if (candidate > 0 && candidate < Q)
                return candidate; // reject and retry instead of using %, which would bias the result
        }
    }
}
