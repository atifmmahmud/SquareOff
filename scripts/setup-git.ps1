<#
.SYNOPSIS
  One-time git setup for a KickOff clone: Git LFS hooks and the UnityYAMLMerge driver.

.DESCRIPTION
  Reads $env:UNITY_EXE (path to Unity.exe of the 6000.0.69f1 editor), finds
  Data/Tools/UnityYAMLMerge.exe next to it, and writes the `unityyamlmerge`
  merge driver used by .gitattributes into this clone's .git/config.
  Safe to run more than once.

.EXAMPLE
  $env:UNITY_EXE = 'C:\Program Files\Unity\Hub\Editor\6000.0.69f1\Editor\Unity.exe'
  ./scripts/setup-git.ps1
#>
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
Push-Location $repoRoot
try {
    if (-not $env:UNITY_EXE) {
        throw 'UNITY_EXE is not set. Point it at the Unity 6000.0.69f1 Unity.exe.'
    }
    $editorDir = Split-Path -Parent $env:UNITY_EXE
    $yamlMerge = Join-Path $editorDir 'Data\Tools\UnityYAMLMerge.exe'
    if (-not (Test-Path $yamlMerge)) {
        throw "UnityYAMLMerge.exe not found at $yamlMerge"
    }
    $yamlMerge = $yamlMerge -replace '\\', '/'

    git lfs install --local
    if ($LASTEXITCODE -ne 0) { throw 'git lfs install failed. Is git-lfs installed?' }

    git config merge.unityyamlmerge.name 'Unity SmartMerge (UnityYAMLMerge)'
    git config merge.unityyamlmerge.driver "`"$yamlMerge`" merge -p %O %B %A %A"
    git config merge.unityyamlmerge.recursive binary

    Write-Host "Git LFS hooks installed."
    Write-Host "merge.unityyamlmerge.driver = $(git config merge.unityyamlmerge.driver)"
}
finally {
    Pop-Location
}
