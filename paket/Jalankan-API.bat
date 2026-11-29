@echo off
cd /d "%~dp0api"
echo SunSaver Web API berjalan di http://localhost:5080 (tutup jendela ini untuk berhenti)
SunSaver.Api.exe --urls http://localhost:5080
