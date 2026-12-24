//! Prove "I was born on or before this cutoff date" without revealing the birth date.
//!
//! Dates are numbers in the form YYYYMMDD, so an earlier date is always a smaller number.

use bulletproofs::{BulletproofGens, PedersenGens, RangeProof};
use curve25519_dalek::{ristretto::CompressedRistretto, scalar::Scalar};
use merlin::Transcript;

/// The proof shows that a number fits in this many bits, so it can't be negative.
const BITS: usize = 32;

/// Issuer: lock a birth date in a Pedersen commitment.
/// Returns the public commitment and the secret salt that hides the date.
pub fn commit(birth_date: u32) -> (CompressedRistretto, Scalar) {
    let salt = Scalar::random(&mut rand::rngs::OsRng);
    let commitment = PedersenGens::default().commit(Scalar::from(birth_date), salt);
    (commitment.compress(), salt)
}

/// Holder: prove that `cutoff - birth_date` is between 0 and 2^32 - 1.
pub fn prove(birth_date: u32, salt: Scalar, cutoff: u32, request_id: &str) -> Result<RangeProof, String> {
    let difference = cutoff
        .checked_sub(birth_date)
        .ok_or("the birth date is after the cutoff, so there is nothing true to prove")?;

    // C = date*B + salt*H, so cutoff*B - C commits to (cutoff - date) with salt -salt.
    let (proof, _) = RangeProof::prove_single(
        &BulletproofGens::new(BITS, 1),
        &PedersenGens::default(),
        &mut transcript(cutoff, request_id),
        u64::from(difference),
        &-salt,
        BITS,
    )
    .map_err(|e| e.to_string())?;
    Ok(proof)
}

/// Verifier: uses only public values. The birth date and salt never appear here.
pub fn verify(commitment: CompressedRistretto, cutoff: u32, request_id: &str, proof: &RangeProof) -> bool {
    let generators = PedersenGens::default();
    let Some(commitment) = commitment.decompress() else {
        return false;
    };

    // Compute the commitment to the difference without knowing what is inside it.
    let difference = Scalar::from(cutoff) * generators.B - commitment;
    proof
        .verify_single(
            &BulletproofGens::new(BITS, 1),
            &generators,
            &mut transcript(cutoff, request_id),
            &difference.compress(),
            BITS,
        )
        .is_ok()
}

/// The transcript does Fiat-Shamir. Everything added here is tied to the proof.
fn transcript(cutoff: u32, request_id: &str) -> Transcript {
    let mut transcript = Transcript::new(b"age-proof-v1");
    transcript.append_u64(b"cutoff", u64::from(cutoff));
    transcript.append_message(b"request-id", request_id.as_bytes());
    transcript
}

#[cfg(test)]
mod tests {
    use super::*;

    const BORN: u32 = 1990_04_12;
    const CUTOFF: u32 = 2008_12_24;

    #[test]
    fn accepts_a_true_statement() {
        let (commitment, salt) = commit(BORN);
        let proof = prove(BORN, salt, CUTOFF, "request-1").unwrap();
        assert!(verify(commitment, CUTOFF, "request-1", &proof));
    }

    #[test]
    fn accepts_a_birthday_exactly_on_the_cutoff() {
        let (commitment, salt) = commit(CUTOFF);
        let proof = prove(CUTOFF, salt, CUTOFF, "request-1").unwrap();
        assert!(verify(commitment, CUTOFF, "request-1", &proof));
    }

    #[test]
    fn refuses_to_prove_a_false_statement() {
        let (_, salt) = commit(CUTOFF + 1);
        assert!(prove(CUTOFF + 1, salt, CUTOFF, "request-1").is_err());
    }

    #[test]
    fn rejects_a_lie_about_the_committed_date() {
        let (commitment, salt) = commit(2015_06_01);
        let proof = prove(BORN, salt, CUTOFF, "request-1").unwrap(); // lies about the date
        assert!(!verify(commitment, CUTOFF, "request-1", &proof));
    }

    #[test]
    fn rejects_replay_and_changed_cutoff() {
        let (commitment, salt) = commit(BORN);
        let proof = prove(BORN, salt, CUTOFF, "request-1").unwrap();
        assert!(!verify(commitment, CUTOFF, "request-2", &proof));
        assert!(!verify(commitment, CUTOFF - 1, "request-1", &proof));
    }
}
