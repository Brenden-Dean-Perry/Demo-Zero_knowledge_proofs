"""Schnorr's proof with numbers small enough to check by hand. For learning only."""

import sys
from collections import Counter

# Public parameters. Powers of G modulo P repeat after Q steps, so exponents work modulo Q.
P, Q, G = 23, 11, 2


def verify(y: int, r: int, e: int, s: int) -> bool:
    """Accept if G^s == r * y^e (mod P)."""
    return pow(G, s, P) == r * pow(y, e, P) % P


def honest_run() -> bool:
    x = 7                       # secret
    y = pow(G, x, P)            # public key
    k = 5                       # one-time secret nonce (must be random in real life)
    r = pow(G, k, P)            # 1. commitment, sent to the verifier
    e = 3                       # 2. challenge, chosen at random by the verifier
    s = (k + e * x) % Q         # 3. response, sent to the verifier
    print("1. Honest proof")
    print(f"   public key y = {y}, commitment r = {r}, challenge e = {e}, response s = {s}")
    print(f"   left side  G^s     = {pow(G, s, P)}")
    print(f"   right side r * y^e = {r * pow(y, e, P) % P}")
    accepted = verify(y, r, e, s)
    print(f"   accepted: {accepted}")
    return accepted


def cheater() -> bool:
    """Without x, a cheater can prepare for exactly one challenge."""
    y = 13
    guess, s = 4, 6
    r = pow(G, s, P) * pow(y, -guess, P) % P     # built backward from the guess
    accepted = [e for e in range(Q) if verify(y, r, e, s)]
    print("\n2. Cheater who guesses the challenge in advance")
    print(f"   prepared for e = {guess}; accepted for e in {accepted} out of {Q} possible challenges")
    return accepted == [guess]


def reused_nonce() -> bool:
    """Two answers from the same nonce give away the secret."""
    x, k = 7, 5
    e1, e2 = 3, 8
    s1, s2 = (k + e1 * x) % Q, (k + e2 * x) % Q
    recovered = (s1 - s2) * pow(e1 - e2, -1, Q) % Q
    print("\n3. Reused nonce")
    print(f"   answers {s1} and {s2} to challenges {e1} and {e2} reveal x = {recovered}")
    return recovered == x


def simulator() -> bool:
    """Fake transcripts, made without x, match the real ones exactly."""
    x = 7
    y = pow(G, x, P)
    real = Counter((pow(G, k, P), e, (k + e * x) % Q) for k in range(Q) for e in range(Q))
    fake = Counter((pow(G, s, P) * pow(y, -e, P) % P, e, s) for s in range(Q) for e in range(Q))
    print("\n4. Simulator")
    print(f"   {len(real)} possible real transcripts, {len(fake)} fake ones, identical: {real == fake}")
    return real == fake


if __name__ == "__main__":
    # Run every part, then fail if any result differs from what the lesson expects.
    results = [honest_run(), cheater(), reused_nonce(), simulator()]
    if not all(results):
        sys.exit("\nUnexpected result: see the output above.")
