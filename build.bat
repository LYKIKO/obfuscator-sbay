@echo off
cd /d "%~dp0"
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ ^
  /reference:System.Web.Extensions.dll /reference:System.Net.Http.dll ^
  /resource:worker.cjs /resource:server.js /resource:levels.js /resource:package.json /resource:package-lock.json ^
  /out:Obfuscator.exe Desktop.cs WorkerRuntime.cs
exit /b %errorlevel%
