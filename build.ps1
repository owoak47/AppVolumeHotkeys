$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    Write-Error "找不到 .NET Framework 4.x 編譯器: $csc"
    exit 1
}

& $csc /nologo /target:winexe /optimize+ `
    /win32icon:"$PSScriptRoot\app.ico" `
    /out:"$PSScriptRoot\AppVolumeHotkeys.exe" `
    /r:System.Windows.Forms.dll `
    /r:System.Drawing.dll `
    /r:System.Core.dll `
    "$PSScriptRoot\Program.cs"

if ($LASTEXITCODE -eq 0) {
    Write-Host "編譯成功: $PSScriptRoot\AppVolumeHotkeys.exe" -ForegroundColor Green
} else {
    exit $LASTEXITCODE
}
