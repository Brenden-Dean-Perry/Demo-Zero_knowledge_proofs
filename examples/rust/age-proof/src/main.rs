//! Command-line wrapper: `age-proof demo|commit|prove|verify`.
//! Every command except `demo` reads one JSON object from stdin and writes one to stdout.

use age_proof::{commit, prove, verify};
use bulletproofs::RangeProof;
use curve25519_dalek::{ristretto::CompressedRistretto, scalar::Scalar};
use serde::Deserialize;
use serde_json::json;
use std::error::Error;

#[derive(Deserialize)]
#[serde(rename_all = "camelCase")]
struct CommitRequest {
    birth_date: u32,
}

#[derive(Deserialize)]
#[serde(rename_all = "camelCase")]
struct ProveRequest {
    birth_date: u32,
    salt: String,
    cutoff: u32,
    request_id: String,
}

#[derive(Deserialize)]
#[serde(rename_all = "camelCase")]
struct VerifyRequest {
    commitment: String,
    cutoff: u32,
    request_id: String,
    proof: String,
}

fn main() -> Result<(), Box<dyn Error>> {
    match std::env::args().nth(1).as_deref() {
        Some("demo") => demo()?,
        Some("commit") => {
            let input: CommitRequest = serde_json::from_reader(std::io::stdin())?;
            let (commitment, salt) = commit(input.birth_date);
            println!("{}", json!({
                "commitment": hex::encode(commitment.as_bytes()),
                "salt": hex::encode(salt.as_bytes()),
            }));
        }
        Some("prove") => {
            let input: ProveRequest = serde_json::from_reader(std::io::stdin())?;
            let proof = prove(input.birth_date, parse_scalar(&input.salt)?, input.cutoff, &input.request_id)?;
            println!("{}", json!({ "proof": hex::encode(proof.to_bytes()) }));
        }
        Some("verify") => {
            let input: VerifyRequest = serde_json::from_reader(std::io::stdin())?;
            let commitment = CompressedRistretto::from_slice(&hex::decode(input.commitment)?)?;
            let valid = RangeProof::from_bytes(&hex::decode(input.proof)?)
                .is_ok_and(|proof| verify(commitment, input.cutoff, &input.request_id, &proof));
            println!("{}", json!({ "valid": valid }));
        }
        _ => return Err("usage: age-proof demo|commit|prove|verify".into()),
    }
    Ok(())
}

fn parse_scalar(text: &str) -> Result<Scalar, Box<dyn Error>> {
    let bytes: [u8; 32] = hex::decode(text)?.try_into().map_err(|_| "the salt must be 32 bytes")?;
    Option::from(Scalar::from_canonical_bytes(bytes)).ok_or_else(|| "the salt is not a valid scalar".into())
}

fn demo() -> Result<(), Box<dyn Error>> {
    let (birth_date, cutoff) = (1990_04_12, 2008_12_24);
    let (commitment, salt) = commit(birth_date);
    let proof = prove(birth_date, salt, cutoff, "request-1")?;

    println!("commitment: {}", hex::encode(commitment.as_bytes()));
    println!("proof size: {} bytes", proof.to_bytes().len());
    let valid = verify(commitment, cutoff, "request-1", &proof);
    let replayed = verify(commitment, cutoff, "request-2", &proof);
    println!("born on or before {cutoff}: {valid}");
    println!("replayed for another request: {replayed}");

    let (minor_commitment, minor_salt) = commit(2015_06_01);
    let lie = prove(birth_date, minor_salt, cutoff, "request-1")?;
    let lie_accepted = verify(minor_commitment, cutoff, "request-1", &lie);
    println!("minor claiming a 1990 birth date: {lie_accepted}");

    if !valid || replayed || lie_accepted {
        return Err("unexpected result: see the output above".into());
    }
    Ok(())
}
