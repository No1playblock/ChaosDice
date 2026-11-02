@echo off
setlocal
set "PYTHON=%USERPROFILE%\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe"
if not exist "%PYTHON%" (
  where py >nul 2>nul
  if errorlevel 1 (
    echo Python was not found. Run balance_report.py with Python 3.
    pause
    exit /b 1
  )
  set "PYTHON=py"
)
"%PYTHON%" "%~dp0balance_report.py" --open %*
if errorlevel 1 pause
