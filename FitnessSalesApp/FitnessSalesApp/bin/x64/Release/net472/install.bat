@echo off
echo Installing Fitness Sales App...
mkdir "%ProgramFiles%\Fitness Sales App" 2>nul
xcopy /E /Y "%~dp0*.*" "%ProgramFiles%\Fitness Sales App\"

echo Creating Desktop Shortcut...
powershell -Command "$WshShell = New-Object -comObject WScript.Shell; $Shortcut = $WshShell.CreateShortcut('%USERPROFILE%\Desktop\Fitness Sales App.lnk'); $Shortcut.TargetPath = '%ProgramFiles%\Fitness Sales App\FitnessSalesApp.exe'; $Shortcut.WorkingDirectory = '%ProgramFiles%\Fitness Sales App'; $Shortcut.Save()"

echo Installation complete!
pause
