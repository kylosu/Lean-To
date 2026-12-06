# Builds the mod and copies the runtime files to the local RimWorld Mods folder.
$ErrorActionPreference = "Stop"

# A git worktree lives outside the workspace, so RIMWORLD_SHARED_ROOT can point at the workspace's _Shared folder.
$sharedRoot = if ($env:RIMWORLD_SHARED_ROOT) { $env:RIMWORLD_SHARED_ROOT } else { Join-Path $PSScriptRoot "..\_Shared" }
. (Join-Path $sharedRoot "RimWorldModTools.ps1")

$project = Join-Path $PSScriptRoot "Source\LeanTo.csproj"

$folders = @("About", "1.7", "Defs", "Patches", "Languages", "Textures") |
    Where-Object { Test-Path -LiteralPath (Join-Path $PSScriptRoot $_) }

Invoke-RimWorldModDeploy `
    -ModName "Lean-To" `
    -SourceRoot $PSScriptRoot `
    -BuildPath $project `
    -Configuration "Release" `
    -Folders $folders `
    -Files @("LoadFolders.xml", "LICENSE") `
    -RemoveFilePatterns @("*.pdb")
