@echo off
setlocal
set "ROOT=%~dp0."
set "EDITOR=%UNITY_EDITOR%"
if not defined EDITOR set "EDITOR=%ProgramFiles%\Unity\Hub\Editor\2022.3.62f3c1\Editor\Unity.exe"
if not exist "%EDITOR%" set "EDITOR=%ProgramFiles%\Unity China\Hub\Editor\2022.3.62f3c1\Editor\Unity.exe"
if not exist "%EDITOR%" for %%D in (C D E F G) do if exist "%%D:\2022.3.62f3c1\Editor\Unity.exe" set "EDITOR=%%D:\2022.3.62f3c1\Editor\Unity.exe"
if not exist "%EDITOR%" for %%D in (C D E F G) do if exist "%%D:\Program Files\Unity\2022.3.62f3c1\Editor\Unity.exe" set "EDITOR=%%D:\Program Files\Unity\2022.3.62f3c1\Editor\Unity.exe"
if not exist "%EDITOR%" (
 echo Set UNITY_EDITOR to the full path of Unity.exe or use Unity Hub.
 exit /b 1
)
if /I "%~1"=="check" goto check
start "" "%EDITOR%" -projectPath "%ROOT%"
exit /b 0
:check
if exist "%ROOT%\Temp\UnityLockfile" (
 echo Close the editor for this project before testing.
 exit /b 1
)
if not exist "%ROOT%\Logs" mkdir "%ROOT%\Logs"
"%EDITOR%" -batchmode -projectPath "%ROOT%" -logFile "%ROOT%\Logs\team.log" -executeMethod PoseCheck.Run
if errorlevel 1 exit /b 1
findstr /C:"POSE PLAY PASS" "%ROOT%\Logs\team.log"
exit /b %errorlevel%
