"""The colorblind-friend game: why repeating a challenge convinces a skeptic."""

import random
import sys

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

    honest_accepted = passes(True, 20)
    print("Honest prover, 20 rounds:", "accepted" if honest_accepted else "rejected")
    print()
    print("Cheating prover:")
    print("rounds  simulated  theory (1/2^n)")
    largest_gap = 0.0
    for rounds in (1, 2, 5, 10):
        wins = sum(passes(False, rounds) for _ in range(TRIALS))
        print(f"{rounds:>6}  {wins / TRIALS:>9.4%}  {0.5 ** rounds:>9.4%}")
        largest_gap = max(largest_gap, abs(wins / TRIALS - 0.5 ** rounds))
    print(f"    20  too rare   {0.5 ** 20:.6%} (about 1 in {2 ** 20:,})")

    # The honest prover must pass, and the simulation must land close to the theory.
    if not honest_accepted or largest_gap > 0.01:
        sys.exit("\nUnexpected result: see the output above.")


if __name__ == "__main__":
    main()
