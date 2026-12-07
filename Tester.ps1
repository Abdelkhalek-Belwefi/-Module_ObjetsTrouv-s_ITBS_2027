$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
dotnet build .\ObjetsTrouves.sln -c Debug
if ($LASTEXITCODE -ne 0) { throw 'Compilation échouée.' }
$exe = Join-Path $PSScriptRoot 'ObjetsTrouves\bin\Debug\net10.0-windows\ObjetsTrouves.exe'
$report = Join-Path (Split-Path $exe) 'rapport-tests.txt'
if (Test-Path $report) { Remove-Item $report }
$p = Start-Process -FilePath $exe -ArgumentList '--self-test' -Wait -PassThru
if (Test-Path $report) { Get-Content $report }
if ($p.ExitCode -ne 0) { throw "Tests en échec : $($p.ExitCode)" }
if (!(Test-Path $report)) { throw 'Rapport de tests absent.' }
