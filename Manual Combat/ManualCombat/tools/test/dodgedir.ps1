# dodgedir.ps1 -Way into|away|back -Before 8: wait for a left or right swing at the hand-fought character, press the dodge key aimed INTO the
# blow's side, AWAY from it, or back, when the blow lands in that many ticks or fewer; step until it is over and print the hit count change.
# (Directional dodges, 0.9.37: a dodge moving into the blow fails.)
[CmdletBinding(PositionalBinding = $false)]
param([string]$Way = "into", [int]$Before = 8)
$s = Split-Path -Parent $MyInvocation.MyCommand.Path
function Rep { (& "$s\mc.ps1" report) -replace '^.*?; tick', 'tick' }
function Field($r, $name) { if ($r -match "$name (\w+)") { $Matches[1] } else { "" } }
function LandsIn($r) { if ($r -match 'lands in (-?\d+)') { [int]$Matches[1] } else { $null } }
function Cs { (& "$s\c.ps1" combat-status | ConvertFrom-Json).data.blows30 }
$side = ""
for ($t = 0; $t -lt 600; $t++) {
    $null = & "$s\c.ps1" -Timeout 10 step 1
    $r = Rep; $inc = Field $r 'incoming'; $left = LandsIn $r
    if ($inc -in @('left', 'right') -and $left -ne $null -and $left -le $Before) { $side = $inc; break }
}
if (-not $side) { "no left or right swing came in 600 ticks"; exit }
$aim = switch ($Way) { 'into' { $side } 'away' { if ($side -eq 'left') { 'right' } else { 'left' } } default { 'thrust' } }
$cs0 = Cs
$null = & "$s\mc.ps1" "dodge $aim"
$null = & "$s\c.ps1" -Timeout 20 step ($left + 20)
$cs1 = Cs
"blow from $side landing in $left ticks, dodge aimed $aim ($Way) -> hits taken +$($cs1.takenHits - $cs0.takenHits), evaded +$($cs1.evaded - $cs0.evaded), dodges +$($cs1.dodges - $cs0.dodges)"
