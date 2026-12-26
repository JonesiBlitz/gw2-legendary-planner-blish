<#
Runs the module in the installed Blish HUD without the game and saves pictures of its window.

Isolated from your real setup: Blish HUD gets its own settings folder and a made-up Mumble link
(so it never looks for a running Guild Wars 2), and "overlays" an empty window that sits off
screen. Nothing appears on your desktop and no real mouse or keyboard input is used.

  powershell -File tools/smoke/run.ps1 -BlishHud "D:\Blish\Blish HUD.exe" -Out C:\some\empty\folder
#>
param(
    [Parameter(Mandatory)][string]$BlishHud,
    [Parameter(Mandatory)][string]$Out,
    [int]$MapId = 39, # Mount Maelstrom
    [int]$Seconds = 55
)
$ErrorActionPreference = 'Stop'
$bhm = Join-Path $PSScriptRoot '..\..\src\LegendaryPlanner\bin\Smoke\net472\LegendaryPlanner.bhm' | Resolve-Path
New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path
$log = Join-Path $Out 'smoke.log'
if (Test-Path $log) { throw "$Out already holds a run; give an empty folder" }

Add-Type -AssemblyName System.Windows.Forms, System.Drawing, System.Core
Add-Type -ReferencedAssemblies System.Windows.Forms @'
public class QuietForm : System.Windows.Forms.Form { protected override bool ShowWithoutActivation { get { return true; } } }
'@
$form = New-Object QuietForm
$form.Text = 'Legendary planner smoke test'
$form.StartPosition = 'Manual'
$form.FormBorderStyle = 'None'
$form.Location = New-Object Drawing.Point -6000, -6000
$form.Size = New-Object Drawing.Size 1100, 800
$form.Show()

# The part of Guild Wars 2's Mumble link that Blish HUD reads.
$link = [IO.MemoryMappedFiles.MemoryMappedFile]::CreateNew('LegendaryPlannerSmoke', 5460)
$view = $link.CreateViewAccessor()
$view.Write(0, [uint32]2)
$name = [Text.Encoding]::Unicode.GetBytes('Guild Wars 2'); $view.WriteArray(44, $name, 0, $name.Length)
$identity = [Text.Encoding]::Unicode.GetBytes("{`"name`":`"Smoke Test`",`"profession`":1,`"spec`":0,`"race`":0,`"map_id`":$MapId,`"world_id`":0,`"team_color_id`":0,`"commander`":false,`"fov`":0.873,`"uisz`":1}")
$view.WriteArray(592, $identity, 0, $identity.Length)
$context = 1108
$view.Write(1104, [uint32]48)
$view.Write($context + 28, [uint32]$MapId)
$view.Write($context + 32, [uint32]1)      # map type: public
$view.Write($context + 80, [uint32]$PID)   # the process to overlay: this one

$env:LEGENDARY_PLANNER_SMOKE = $Out
$arguments = '--mumble', 'LegendaryPlannerSmoke', '--settings', "`"$Out\settings`"", '--progdata', "`"$Out\progdata`"", '--module', "`"$bhm`""
$blish = Start-Process $BlishHud -ArgumentList $arguments -PassThru
try {
    $end = (Get-Date).AddSeconds($Seconds)
    $tick = 1
    while ((Get-Date) -lt $end -and -not $blish.HasExited) {
        $view.Write(4, [uint32]$tick++)
        [Windows.Forms.Application]::DoEvents()
        Start-Sleep -Milliseconds 20
        if ($tick % 25 -eq 0 -and (Test-Path $log) -and (Select-String -Path $log -Pattern '^(done|FAILED)' -Quiet)) { break }
    }
} finally {
    if (-not $blish.HasExited) { Stop-Process -Id $blish.Id -Confirm:$false }
    $view.Dispose(); $link.Dispose(); $form.Dispose()
}
if (Test-Path $log) { Get-Content $log } else { 'The module never started. Blish HUD''s log:'; Get-ChildItem "$Out\settings" -Recurse -Filter *.log | Get-Content -Tail 40 }
