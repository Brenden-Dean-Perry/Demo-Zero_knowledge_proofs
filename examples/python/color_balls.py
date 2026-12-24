"""The colorblind-friend game: why repeating a challenge convinces a skeptic."""

import random

TRIALS = 200_000


def play_round(prover_sees_color: bool) -> bool:
    """One round. The verifier secretly swaps the balls or not. Returns True if the prover is right."""
    swapped = random.choice([True, False])
    if prover_sees_color:
        answer = swapped                       # the colors reveal the swap
    else:
        answer = random.choice([True, False])  # identical balls: only a guess is possible
    return answer == swapped


def passes(prover_sees_color: bool, rounds: int) -> bool:
    return all(play_round(prover_sees_color) for _ in range(rounds))


def main() -> None:
    random.seed(1)  # repeatable output for the lesson; never seed randomness in real cryptography

    print("Honest prover, 20 rounds:", "accepted" if passes(True, 20) else "rejected")
    print()
    print("Cheating prover:")
    print("rounds  simulated  theory (1/2^n)")
    for rounds in (1, 2, 5, 10):
        wins = sum(passes(False, rounds) for _ in range(TRIALS))
        print(f"{rounds:>6}  {wins / TRIALS:>9.4%}  {0.5 ** rounds:>9.4%}")
    print(f"    20  too rare   {0.5 ** 20:.6%} (about 1 in {2 ** 20:,})")


if __name__ == "__main__":
    main()
