@echo off
rem Podglad na zywo: otwiera Unity Editor z projektem (jesli nie jest otwarty) i strone http://localhost:8787
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0LiveView\server.ps1"
