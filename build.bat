@echo off
setlocal
powershell -NoProfile -ExecutionPolicy Bypass -Command "$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'; if (!(Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }; if (!(Test-Path $csc)) { Write-Error '.NET 4.x csc.exe not found'; exit 1 }; New-Item -ItemType Directory -Force -Path 'dist' | Out-Null; $outName = [string]([char]0x041B)+[char]0x0438+[char]0x0441+[char]0x0442+[char]0x043E+[char]0x043A+'.exe'; & $csc /nologo /target:winexe /utf8output /optimize+ '/win32icon:assets\leaflet.ico' ('/out:dist\' + $outName) /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll src\AssemblyInfo.cs src\Models.cs src\ThemeAndIcons.cs src\LeafletNotesForm.cs src\SidebarAndList.cs src\EditorAndFeatures.cs src\FeaturesExtras.cs; exit $LASTEXITCODE"
if errorlevel 1 exit /b 1
echo [OK] Build succeeded in dist\
