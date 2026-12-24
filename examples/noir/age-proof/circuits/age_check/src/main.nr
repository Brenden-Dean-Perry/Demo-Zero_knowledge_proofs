// "I know a birth date and salt that match this commitment, and the date is on or before the cutoff."
fn main(
    birth_date: u32, // private, as YYYYMMDD
    salt: [u8; 32], // private
    commitment: pub [u8; 32],
    cutoff: pub u32,
    request_id: pub Field, // not used below, but as a public input it is still tied to the proof
) {
    // Rule 1: the private values match the commitment from the issuer.
    let date_bytes: [u8; 4] = (birth_date as Field).to_be_bytes();
    let mut message = [0; 36];
    for i in 0..4 {
        message[i] = date_bytes[i];
    }
    for i in 0..32 {
        message[4 + i] = salt[i];
    }
    assert(std::hash::blake2s(message) == commitment, "wrong date or salt for this commitment");

    // Rule 2: the birth date is on or before the cutoff.
    assert(birth_date <= cutoff, "born after the cutoff");
}
