$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
Write-Host 'AI Video Hunter - verificacao do ambiente' -ForegroundColor Cyan
$node = Get-Command node -ErrorAction SilentlyContinue
if (-not $node) {
  Write-Host 'Node.js nao encontrado. Instale a versao LTS: https://nodejs.org/' -ForegroundColor Yellow
  exit 1
}
node --version
Write-Host ''
Write-Host 'Verificando sintaxe e testes...' -ForegroundColor Cyan
npm run check
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
npm test
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host ''
Write-Host 'Ambiente validado. Execute INICIAR-WINDOWS.bat para abrir o painel.' -ForegroundColor Green
