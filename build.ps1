param([switch]$Test, [switch]$Live)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    New-Item -ItemType Directory -Path build -Force | Out-Null
    $compiler = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    $speech = Get-ChildItem "$env:windir\Microsoft.NET\assembly\GAC_MSIL\System.Speech" -Recurse -Filter System.Speech.dll | Select-Object -First 1
    $meta = "$env:windir\System32\WinMetadata"
    $common = @('/nologo','/optimize+','/platform:x64','/codepage:65001','/r:System.Web.Extensions.dll',
        '/r:System.Runtime.dll','/r:System.Runtime.WindowsRuntime.dll',"/r:$meta\Windows.Data.winmd",
        "/r:$meta\Windows.Foundation.winmd","/r:$meta\Windows.Storage.winmd",
        '/r:Microsoft.VisualBasic.dll',"/r:$($speech.FullName)",'/resource:src\plan.json,plan.json')
    & $compiler @common /target:winexe /out:build\CadAI.exe src\*.cs
    if ($LASTEXITCODE) { throw 'Compilation failed' }
    if ($Test -or $Live) {
        & $compiler @common /main:Tests /out:build\Tests.exe src\*.cs tests\Tests.cs
        if ($LASTEXITCODE) { throw 'Test compilation failed' }
        $flags = @()
        if ($Live) { $flags += '--live' }
        & .\build\Tests.exe @flags
        if ($LASTEXITCODE) { throw 'Test failure' }
    }
    Get-FileHash build\CadAI.exe
} finally { Pop-Location }
