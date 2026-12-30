@echo off
cd /d "%~dp0"
if not exist node_modules\css-tree\package.json call npm ci --ignore-scripts || goto failed
if not exist Obfuscator.exe call build.bat || goto failed
start "" "%~dp0Obfuscator.exe"
exit /b
:failed
pause
exit /b 1
