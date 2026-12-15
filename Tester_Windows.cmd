@echo off
setlocal
cd /d "%~dp0Windows-x64"
echo Tests WinForms et SQL Server LocalDB - ITBS Sprint 1
echo Les bases temporaires ObjetsTrouvesTest_GUID sont isolees.
start "" /wait "ObjetsTrouves.exe" --self-test
set "res=%errorlevel%"
if exist rapport-tests.txt type rapport-tests.txt
echo Code de sortie : %res%
pause
exit /b %res%
