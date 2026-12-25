<#
.SYNOPSIS
    Computes the film of the mod, then assembles it in work\video\.
.DESCRIPTION
    It first goes through every picture without computing any, and stops there if something is wrong. A stopped run goes on
    where it was: start it again. It leaves the machine to the game, and never adds a third Blender.
.EXAMPLE
    tools\video\render.ps1            # film.mp4
.EXAMPLE
    tools\video\render.ps1 -Draft     # film-draft.mp4: the same film, small and rough, to judge its rhythm first
.EXAMPLE
    tools\video\render.ps1 -Check     # goes through every picture and computes none
#>
[CmdletBinding()]
param(
    [switch]$Draft,
    [switch]$Check,
    [int]$Samples,
    [string]$Game,
    [string]$Blender = $env:BLENDER
)

$ErrorActionPreference = 'Stop'
$console = [Console]::OutputEncoding
[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding $false
$env:PYTHONUTF8 = '1'

$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$scenes = Join-Path $root 'work\scenes'
$work = Join-Path $root 'work\video'
$kind = if ($Draft) { '-draft' } else { '' }
$frames = Join-Path $work "frames$kind"
$film = Join-Path $work "film$kind.mp4"
$places = 'transylvania', 'solitude', 'forge'
$paused = 4  # exit code of scene.py when the game starts

function Find-Tool([string]$Name, [string]$Given, [string]$Pattern) {
    if ($Given) { return (Resolve-Path $Given).Path }
    $found = Get-Item (Join-Path $env:LOCALAPPDATA $Pattern) -ErrorAction SilentlyContinue | Sort-Object FullName | Select-Object -Last 1
    if (-not $found) { throw "$Name introuvable dans $Pattern" }
    $found.FullName
}

# The computer must not fall asleep in the middle of the night. Windows forgets it when the script ends.
function Set-Awake {
    $power = Add-Type -Name Power -Namespace Film -PassThru -MemberDefinition '[DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint flags);'
    [void]$power::SetThreadExecutionState([uint32]2147483649)  # ES_CONTINUOUS | ES_SYSTEM_REQUIRED
}

function Test-Running([string]$Name, [int]$Count = 1) {
    @(Get-Process $Name -ErrorAction SilentlyContinue).Count -ge $Count
}

function Wait-Turn([switch]$ForBlender) {
    while ($true) {
        if (Test-Running SkyrimSE) {
            Write-Host "$(Get-Date -Format HH:mm)  Skyrim tourne : j'attends sa fermeture, puis 10 minutes."
            while (Test-Running SkyrimSE) { Start-Sleep 30 }
            Start-Sleep 600
        }
        elseif ($ForBlender -and (Test-Running blender 2)) {
            Write-Host "$(Get-Date -Format HH:mm)  Deux Blender tournent : j'attends une place."
            while (Test-Running blender 2) { Start-Sleep 30 }
        }
        else { return }
    }
}

function Invoke-Step([string]$Title, [scriptblock]$Action) {
    Wait-Turn
    Write-Host "`n== $Title" -ForegroundColor Cyan
    & $Action
    if ($LASTEXITCODE) { throw "$Title : code de sortie $LASTEXITCODE" }
}

function Get-PictureCount { @(Get-ChildItem $frames -Filter '????.png' -ErrorAction SilentlyContinue).Count }

# Runs scene.py for a place until it ends, whatever stops it meanwhile. Three failures in a row without a new picture: it gives up.
function Invoke-Place([string]$Title, [string]$Place, [switch]$CheckOnly) {
    $options = @('--quiet', '-b', '--factory-startup', '--python-exit-code', '3', '--python', (Join-Path $PSScriptRoot 'scene.py'), '--', $frames, '--place', $Place)
    if ($Draft) { $options += '--draft' }
    if ($CheckOnly) { $options += '--check' }
    if ($Samples) { $options += '--samples', $Samples }
    $failures = 0
    while ($true) {
        Wait-Turn -ForBlender
        Write-Host "`n== $Title" -ForegroundColor Cyan
        $before = Get-PictureCount
        & $Blender @options | Out-Host
        $code = $LASTEXITCODE
        if ($code -eq 0) { return }
        if ($code -eq $paused) { continue }
        if ($CheckOnly) { throw "$Title : code de sortie $code. Rien n'a été calculé." }
        if ((Get-PictureCount) -gt $before) { $failures = 0 }
        $failures++
        Write-Host "Blender s'est arrêté (code $code)." -ForegroundColor Yellow
        if ($failures -ge 3) { throw "$Title : incomplet. Relancer la même commande reprend où elle en était." }
        Write-Host 'Reprise dans 30 s, les images déjà faites sont gardées.' -ForegroundColor Yellow
        Start-Sleep 30
    }
}

try {
    $Blender = Find-Tool 'Blender 5.1' $Blender 'SkyrimAIToolkit\tools\blender-5.1*\*\blender.exe'
    $env:BLENDER = $Blender
    $env:PYNIFLY = Find-Tool 'PyNifly' $env:PYNIFLY 'SkyrimAIToolkit\tools\pynifly-*'
    $avt = Find-Tool 'avt' $null 'AIVideoToolkit\python\Scripts\avt.exe'
    $start = Get-Date

    Set-Awake
    $from = @()
    if ($Game) { $from = '--game', $Game.TrimEnd('\') }  # a final \ would swallow the quote that closes it
    $missing = @($places | Where-Object { -not (Test-Path (Join-Path $scenes "$_.blend")) })
    if ($missing) { Invoke-Step 'Assemblage des lieux' { python -I (Join-Path $root 'tools\visuals\scenes.py') --no-render @from } }
    Invoke-Step 'Copie des lettres et des sons du jeu' { python (Join-Path $PSScriptRoot 'assemble.py') --prepare @from }
    Invoke-Step 'Contrôle des temps, des caméras et des textes' { python (Join-Path $PSScriptRoot 'verify.py') }
    foreach ($place in $places) { Invoke-Place "Contrôle : $place" $place -CheckOnly }
    if ($Check) {
        Write-Host "`nContrôle terminé, aucune image calculée." -ForegroundColor Green
        return
    }

    foreach ($place in $places) { Invoke-Place "Images : $place" $place }
    Invoke-Step 'Montage' { python (Join-Path $PSScriptRoot 'assemble.py') --frames $frames }
    Invoke-Step 'Film' { & $avt hyperframes render (Join-Path $work 'film') -o $film --quality delivery --video-frame-format png }
    Write-Host "`n== Contrôle du fichier" -ForegroundColor Cyan
    & $avt check $film
    Write-Host ("`nFilm prêt en {0:h\ \h\ mm} : {1}" -f ((Get-Date) - $start), $film) -ForegroundColor Green
}
finally {
    [Console]::OutputEncoding = $console
}
