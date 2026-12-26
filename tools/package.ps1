# Builds HerdrRing.lplug4 in the repository root and checks it.
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot)

function Invoke-Checked([scriptblock] $Command) {
    & $Command
    if ($LASTEXITCODE -ne 0) { throw "Failed: $Command" }
}

if (-not (Test-Path .tools/logiplugintool.exe)) {
    Invoke-Checked { dotnet tool install --tool-path .tools logiplugintool --version 6.5.0.3944 }
}

# Start clean, because everything in this folder goes into the package.
if (Test-Path src/HerdrRingPlugin/bin/Release) { Remove-Item src/HerdrRingPlugin/bin/Release -Recurse -Force }
if (Test-Path HerdrRing.lplug4) { Remove-Item HerdrRing.lplug4 }
Invoke-Checked { dotnet build src/HerdrRingPlugin -c Release }
Invoke-Checked { .tools/logiplugintool pack src/HerdrRingPlugin/bin/Release HerdrRing.lplug4 }
Invoke-Checked { .tools/logiplugintool verify HerdrRing.lplug4 }
