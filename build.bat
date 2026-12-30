@echo off
cd /d "%~dp0"
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /reference:System.Web.Extensions.dll /out:Obfuscator.exe Desktop.cs
exit /b %errorlevel%
