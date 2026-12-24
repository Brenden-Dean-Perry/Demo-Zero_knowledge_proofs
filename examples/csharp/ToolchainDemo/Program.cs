using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

string examples = FindExamplesFolder();
string rustFolder = Path.Combine(examples, "rust", "age-proof");
string rustBinary = Path.Combine(rustFolder, "target", "release", OperatingSystem.IsWindows() ? "age-proof.exe" : "age-proof");
string noirFolder = Path.Combine(examples, "noir", "age-proof");

var rust = new ExternalProver("Rust (Bulletproofs)", rustFolder, rustBinary);
var noir = new ExternalProver("Noir (UltraHonk)", noirFolder, "node", "cli.mjs");

ExternalProver[]? provers = args switch
{
    [] => [rust, noir],
    ["rust"] => [rust],
    ["noir"] => [noir],
    _ => null,
};
if (provers is null)
{
    Console.Error.WriteLine("usage: dotnet run [rust|noir]");
    return 2;
}

try
{
    bool allPassed = true;
    foreach (ExternalProver prover in provers)
        allPassed &= await RunDemoAsync(prover);
    return allPassed ? 0 : 1;
}
catch (Exception e) when (e is InvalidOperationException or TimeoutException)
{
    Console.Error.WriteLine(e.Message);
    return 1;
}

static async Task<bool> RunDemoAsync(ExternalProver prover)
{
    Console.WriteLine(prover.Name);

    // ISSUER, such as a licensing office: checks the birth date once, commits to it, and signs the commitment.
    using ECDsa issuerKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    const int birthDate = 19900412;
    Credential credential = await prover.CommitAsync(birthDate);
    byte[] signature = issuerKey.SignData(Encoding.UTF8.GetBytes(credential.Commitment), HashAlgorithmName.SHA256);

    // VERIFIER, such as a shop: picks the rule and a fresh request ID.
    int cutoff = LatestBirthDateForAge(18);
    string requestId = RandomNumberGenerator.GetHexString(32, lowercase: true);

    // HOLDER: creates the proof. The birth date and salt stay on this side.
    var timer = Stopwatch.StartNew();
    string proof = await prover.ProveAsync(birthDate, credential, cutoff, requestId);
    Console.WriteLine($"  proof: {proof.Length / 2:N0} bytes, created in {timer.ElapsedMilliseconds:N0} ms");

    // VERIFIER: checks the issuer's signature first, then the proof, using its own cutoff and request ID.
    bool signed = issuerKey.VerifyData(Encoding.UTF8.GetBytes(credential.Commitment), signature, HashAlgorithmName.SHA256);
    bool valid = await prover.VerifyAsync(credential.Commitment, cutoff, requestId, proof);
    string otherRequest = RandomNumberGenerator.GetHexString(32, lowercase: true);
    bool replayed = await prover.VerifyAsync(credential.Commitment, cutoff, otherRequest, proof);

    Console.WriteLine($"  commitment signed by issuer: {signed}");
    Console.WriteLine($"  holder is 18 or older:       {valid}");
    Console.WriteLine($"  replayed for a new request:  {replayed}");
    Console.WriteLine();
    return signed && valid && !replayed;
}

/// Someone is 18 or older today if they were born on or before this date.
static int LatestBirthDateForAge(int years)
{
    DateTime today = DateTime.UtcNow;
    return (today.Year - years) * 10_000 + today.Month * 100 + today.Day;
}

static string FindExamplesFolder()
{
    for (DirectoryInfo? folder = new(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        if (Directory.Exists(Path.Combine(folder.FullName, "rust", "age-proof")))
            return folder.FullName;
    throw new DirectoryNotFoundException("Could not find the examples folder.");
}
