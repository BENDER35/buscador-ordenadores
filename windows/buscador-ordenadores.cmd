@echo off
rem Lanzador Windows para buscador ordenadores (delega en el .ps1 de esta carpeta)
setlocal
powershell -ExecutionPolicy Bypass -File "%~dp0buscador-ordenadores.ps1" %*
exit /b %ERRORLEVEL%
