@echo off
cd /d "%~dp0"
node --version >nul 2>&1 || (
    echo Install Node.js LTS with npm, then run this file again.
    goto failed
)
node -e "const fs=require('fs'), exe='Obfuscator.exe'; if (!fs.existsSync(exe) || ['Desktop.cs','WorkerRuntime.cs','build.bat','worker.cjs','server.js','levels.js','package.json','package-lock.json'].some(f=>fs.statSync(f).mtimeMs>fs.statSync(exe).mtimeMs)) process.exit(1)"
if errorlevel 1 call build.bat || goto failed
start "" "%~dp0Obfuscator.exe"
exit /b
:failed
pause
exit /b 1
