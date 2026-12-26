$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$out = Join-Path $root 'dist'
New-Item -ItemType Directory -Path $out -Force | Out-Null
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $csc)) { throw 'Windows x64 .NET Framework compiler not found.' }
$exe = Join-Path $out 'MinecraftBorderless.exe'
& $csc /nologo /target:winexe /optimize+ /platform:x64 /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$exe" (Join-Path $root 'src\MinecraftBorderless.cs')
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
$test = Start-Process -FilePath $exe -ArgumentList '--self-test' -WindowStyle Hidden -Wait -PassThru
if ($test.ExitCode -ne 0) { throw 'Self-tests failed.' }
Copy-Item -LiteralPath (Join-Path $root 'Stop MinecraftBorderless.cmd') -Destination $out -Force
Copy-Item -LiteralPath (Join-Path $root 'game-titles.txt') -Destination $out -Force
Write-Host 'Build and self-tests passed.'
