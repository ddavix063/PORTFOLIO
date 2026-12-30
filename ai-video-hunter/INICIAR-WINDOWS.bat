@echo off
setlocal
title AI Video Hunter
cd /d "%~dp0"
echo.
echo  ======================================
echo       AI VIDEO HUNTER - INICIANDO
echo  ======================================
echo.
where node >nul 2>nul
if errorlevel 1 (
  echo Node.js nao foi encontrado.
  echo Instale a versao LTS em: https://nodejs.org/
  echo Durante a instalacao, mantenha marcada a opcao para adicionar ao PATH.
  echo Depois feche e abra este arquivo novamente.
  pause
  exit /b 1
)
for /f "tokens=1 delims=v." %%a in ('node -v') do set NODE_MAJOR=%%a
if not exist ".env" (
  copy ".env.example" ".env" >nul
  echo Arquivo .env criado. Configure as chaves nele quando estiver pronto.
)
echo Node:
node -v
echo.
echo Iniciando servidor local...
start "" cmd /c "timeout /t 2 >nul & start http://127.0.0.1:8787"
node server.js
echo.
echo O servidor foi encerrado.
pause
