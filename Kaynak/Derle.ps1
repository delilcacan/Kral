$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /win32icon:Kral.ico /resource:Radio.ps1,Radio.ps1 /resource:tick.wav,tick.wav /r:Microsoft.CSharp.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /out:Kral.exe App.cs Core.cs Voice.cs Picker.cs Startup.cs Volume.cs Media.cs Website.cs ChromeWindow.cs
    if ($LASTEXITCODE) { throw 'Derleme başarısız.' }
} finally { Pop-Location }
