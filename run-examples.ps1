# Runs every example and reports which ones passed.
# Each example exits with a non-zero code if a result differs from what its lesson expects.
# Examples whose tool isn't installed are skipped, not failed.
#
# Usage, from the repository root:  .\run-examples.ps1

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$results = [System.Collections.Generic.List[object]]::new()

$python = @('python', 'python3') | Where-Object { Get-Command $_ -ErrorAction SilentlyContinue } | Select-Object -First 1

function Invoke-Example {
    param(
        [string] $Name,
        [string] $Tool,
        [string] $Folder,
        [scriptblock[]] $Commands
    )

    Write-Host "`n=== $Name" -ForegroundColor Cyan
    if (-not $Tool -or -not (Get-Command $Tool -ErrorAction SilentlyContinue)) {
        Write-Host "skipped: '$Tool' is not installed" -ForegroundColor Yellow
        $results.Add([pscustomobject]@{ Example = $Name; Result = 'skipped' })
        return
    }

    Push-Location (Join-Path $root $Folder)
    try {
        $result = 'passed'
        foreach ($command in $Commands) {
            & $command
            if ($LASTEXITCODE -ne 0) { $result = 'FAILED'; break }
        }
    }
    finally {
        Pop-Location
    }
    $color = if ($result -eq 'passed') { 'Green' } else { 'Red' }
    Write-Host $result -ForegroundColor $color
    $results.Add([pscustomobject]@{ Example = $Name; Result = $result })
}

Invoke-Example 'Lesson 1: colorblind friend (Python)' $python 'examples/python' @({ & $python color_balls.py })
Invoke-Example 'Lesson 2: Schnorr by hand (Python)' $python 'examples/python' @({ & $python schnorr.py })
Invoke-Example 'Lesson 3: Schnorr with Fiat-Shamir (C#)' 'dotnet' 'examples/csharp/SchnorrDemo' @({ dotnet run })
Invoke-Example 'Lesson 4: range proof (Rust)' 'cargo' 'examples/rust/age-proof' @(
    { cargo test --release --locked --quiet },
    { cargo run --release --locked --quiet -- demo }
)

# Lesson 6 calls the Rust program built for lesson 4.
$rustBuilt = ($results | Where-Object { $_.Example -like 'Lesson 4*' }).Result -eq 'passed'
if ($rustBuilt) {
    Invoke-Example 'Lesson 6: calling Rust from C#' 'dotnet' 'examples/csharp/ToolchainDemo' @({ dotnet run })
}
else {
    Write-Host "`n=== Lesson 6: calling Rust from C#`nskipped: needs lesson 4 to pass first" -ForegroundColor Yellow
    $results.Add([pscustomobject]@{ Example = 'Lesson 6: calling Rust from C#'; Result = 'skipped' })
}

Write-Host "`n=== Summary" -ForegroundColor Cyan
$results | Format-Table -AutoSize | Out-String | Write-Host

$failed = @($results | Where-Object { $_.Result -eq 'FAILED' }).Count
exit [int]($failed -gt 0)
