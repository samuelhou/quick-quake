@echo off
setlocal
pushd "%~dp0"
set "builder=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe"
if not exist "%builder%" set "builder=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe"
if not exist "%builder%" (
    echo MSBuild not found. Install .NET Framework 4.8.
    exit /b 1
)
if /i "%~1"=="test" goto test
"%builder%" src\QuickQuake.csproj /nologo /verbosity:minimal /target:Rebuild
if errorlevel 1 exit /b 1
echo Ready: src\bin\QuickQuake.exe
popd
exit /b 0

:test
"%builder%" src\QuickQuake.csproj /nologo /verbosity:minimal /target:Rebuild /p:Smoke=true
if errorlevel 1 exit /b 1
src\bin\tests\Smoke.exe src\bin\tests\results
if errorlevel 1 exit /b 1
popd
exit /b 0
