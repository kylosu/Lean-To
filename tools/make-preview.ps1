# Composes About/Preview.png and work/preview-tile.png from the leanto-showcase captures (before/after form).
# Capture first: python tools/leanto_test.py run leanto-showcase --seed 1, then copy the run's evidence-root PNGs into work/showcase/.
param(
    [string]$Captures = (Join-Path $PSScriptRoot "..\work\showcase"),
    [string]$Scene = "spot",
    # x,y,w,h of the region cut from each 2560x1440 capture; the lean-to sits at the frame centre.
    [string]$Crop = "880,470,800,800"
)
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$font = "E:\Coding\Rimworld\Configurable Quality\artifacts\steam-page-mockup\RimWordFont.ttf"
python "E:\Coding\Templates\Steam\workshop-thumbnail.py" `
    --title "Lean-To" --subtitle "Sleep inside, outside" --font $font --lowercase-o --version 1.7 --accent "#E3B04B" `
    --before (Join-Path $Captures "$Scene-before.png") --after (Join-Path $Captures "$Scene-after.png") `
    --before-crop $Crop --after-crop $Crop `
    --output (Join-Path $root "About\Preview.png") --tile (Join-Path $root "work\preview-tile.png")
