@echo off
set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe
"%CSC%" /nologo /target:winexe /out:MuseStandard.exe MuseStandard.cs
if %ERRORLEVEL% NEQ 0 (
  echo Build failed.
  pause
  exit /b 1
)
echo Built MuseStandard.exe
pause
