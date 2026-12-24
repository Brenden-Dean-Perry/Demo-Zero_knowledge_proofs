// DELIBERATELY BROKEN: nothing links birth_date to the commitment, so any date can be claimed.
fn main(
    birth_date: u32,
    salt: [u8; 32],
    commitment: pub [u8; 32],
    cutoff: pub u32,
    request_id: pub Field,
) {
    // Rule 1 is missing.
    assert(birth_date <= cutoff, "born after the cutoff");
}
