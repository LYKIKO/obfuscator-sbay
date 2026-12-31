@echo off
cd /d "%~dp0"
node --version >nul 2>&1 || (
    echo Install Node.js LTS with npm, then run this file again.
    goto failed
)
rem Check that both engines and their dependencies actually load.
node -e "require('javascript-obfuscator'); require('css-tree')" >nul 2>&1
if errorlevel 1 (
    echo Installing or repairing dependencies...
    call npm ci --ignore-scripts || goto failed
    node -e "require('javascript-obfuscator'); require('css-tree')" || goto failed
)
node -e "const fs = require('fs'); if (!fs.existsSync('Obfuscator.exe') || fs.statSync('Desktop.cs').mtimeMs > fs.statSync('Obfuscator.exe').mtimeMs) process.exit(1)"
if errorlevel 1 call build.bat || goto failed
start "" "%~dp0Obfuscator.exe"
exit /b
:failed
pause
exit /b 1
