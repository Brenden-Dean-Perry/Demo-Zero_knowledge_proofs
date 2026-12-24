using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;

public sealed record Credential(string Commitment, string Salt);

/// <summary>
/// Runs a proving tool as a separate process. The Rust and Noir tools accept the same commands and the
/// same JSON, so one class can call both.
/// </summary>
public sealed class ExternalProver(string name, string workingDirectory, string fileName, params string[] arguments)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(2);

    public string Name => name;

    public async Task<Credential> CommitAsync(int birthDate)
    {
        JsonElement output = await RunAsync("commit", new { birthDate });
        return new Credential(GetString(output, "commitment"), GetString(output, "salt"));
    }

    public async Task<string> ProveAsync(int birthDate, Credential credential, int cutoff, string requestId)
    {
        JsonElement output = await RunAsync("prove", new
        {
            birthDate, salt = credential.Salt, commitment = credential.Commitment, cutoff, requestId,
        });
        return GetString(output, "proof");
    }

    public async Task<bool> VerifyAsync(string commitment, int cutoff, string requestId, string proof)
    {
        JsonElement output = await RunAsync("verify", new { commitment, cutoff, requestId, proof });
        return output.GetProperty("valid").GetBoolean();
    }

    private async Task<JsonElement> RunAsync(string command, object input)
    {
        var startInfo = new ProcessStartInfo(fileName)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (string argument in arguments) startInfo.ArgumentList.Add(argument);
        startInfo.ArgumentList.Add(command);

        using var timeout = new CancellationTokenSource(Timeout);
        using Process process = Start(startInfo);
        try
        {
            // Read both streams while writing. Otherwise a full pipe can make both processes wait forever.
            Task<string> stdout = process.StandardOutput.ReadToEndAsync(timeout.Token);
            Task<string> stderr = process.StandardError.ReadToEndAsync(timeout.Token);

            // Secrets go through stdin. Command-line arguments are visible in the system's process list.
            await process.StandardInput.WriteAsync(JsonSerializer.Serialize(input).AsMemory(), timeout.Token);
            process.StandardInput.Close();
            await process.WaitForExitAsync(timeout.Token);

            if (process.ExitCode != 0)
                throw new InvalidOperationException($"{name} {command} failed: {(await stderr).Trim()}");
            return JsonSerializer.Deserialize<JsonElement>(await stdout);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"{name} {command} took longer than {Timeout.TotalMinutes} minutes.");
        }
    }

    private Process Start(ProcessStartInfo startInfo)
    {
        try
        {
            return Process.Start(startInfo) ?? throw new InvalidOperationException($"{name} did not start.");
        }
        catch (Win32Exception e)
        {
            throw new InvalidOperationException($"Could not start '{fileName}'. Is it installed and built?", e);
        }
    }

    private static string GetString(JsonElement output, string property) =>
        output.GetProperty(property).GetString()
            ?? throw new InvalidOperationException($"The tool returned no value for '{property}'.");
}
