@echo off
setlocal
cd /d "%~dp0"
set "PYTHON=%USERPROFILE%\Desktop\WeaveSign-B\.venv\Scripts\python.exe"
if not exist "%PYTHON%" set "PYTHON=%~dp0.venv\Scripts\python.exe"
if not exist "%PYTHON%" (
 echo Python sanal ortami bulunamadi. WeaveSign-B klasorunu kontrol edin.
 pause
 exit /b 1
)
echo WeaveSign sunucusu baslatiliyor. Kapatmak icin Ctrl+C.
"%PYTHON%" -m uvicorn src.recognition_server:app --host 127.0.0.1 --port 8000
pause
