# bench.ps1 -Name n [-NoMod]: Meitou's play benchmark on mctest (segments settle, idle, orbit, fight), hidden window; results in scratchpad\bench\<n>.
param([string]$Name, [switch]$NoMod, [string]$Only = "settle,idle,orbit,fight")
$s = Split-Path -Parent $MyInvocation.MyCommand.Path
$v = (Get-ChildItem "C:\Kenshi_Meitou\versions" -Directory | Where-Object { Test-Path "$($_.FullName)\MeitouClient.exe" } | Sort-Object { (Get-Item "$($_.FullName)\MeitouClient.exe").LastWriteTime } | Select-Object -Last 1).FullName   # the newest installed Meitou
$out = Join-Path $s "bench\$Name"
New-Item -ItemType Directory -Force $out | Out-Null
$env:KENSHI_PATH = "C:\Steam Games\steamapps\common\Kenshi"
$env:MEITOU_BENCH_ONLY = $Only
$cfgArgs = @()
if ($NoMod) {
  $cfg = Join-Path $s "mods-nomc.cfg"
  # no byte-order mark (it would break the first mod's name)
  [IO.File]::WriteAllLines($cfg, [string[]](Get-Content "$env:KENSHI_PATH\data\mods.cfg" | Where-Object { $_ -ne "ManualCombat.mod" }))
  $cfgArgs = @("--mods-cfg", "`"$cfg`"")
}
$t0 = Get-Date
$p = Start-Process -FilePath "$v\MeitouClient.exe" -WorkingDirectory "C:\Kenshi_Meitou" -PassThru -Wait `
  -ArgumentList (@("--hidden-window", "--load", "`"C:\Kenshi_Meitou\save\mctest`"", "--play-bench", "`"$out`"") + $cfgArgs)
"${Name}: exit $($p.ExitCode) after $([int]((Get-Date) - $t0).TotalSeconds) s"
if (Test-Path "$out\summary.md") { Get-Content "$out\summary.md" | Select-Object -First 40 }
