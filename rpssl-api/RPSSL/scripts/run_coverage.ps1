Write-Host "Cleaning previous coverage results..." -ForegroundColor Cyan

Get-ChildItem -Recurse -Directory -Filter "TestResults" | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
Get-ChildItem -Recurse -Filter "coverage.cobertura.xml" | Remove-Item -Force -ErrorAction SilentlyContinue
Remove-Item -Recurse -Force coverage-report -ErrorAction SilentlyContinue

Write-Host "Running tests with coverage..." -ForegroundColor Cyan

dotnet test `
  /p:CollectCoverage=true `
  /p:CoverletOutputFormat=cobertura

Write-Host "Ensuring ReportGenerator is installed..." -ForegroundColor Cyan

dotnet tool install -g dotnet-reportgenerator-globaltool | Out-Null

Write-Host "Generating merged report..." -ForegroundColor Cyan

reportgenerator `
  -reports:"**/coverage.cobertura.xml" `
  -targetdir:"coverage-report" `
  -reporttypes:"Html;Cobertura"
  
# Full path to the generated HTML report
$reportPath = Join-Path -Path (Get-Location) -ChildPath "coverage-report/index.html"
Write-Host "Coverage report generated at: $reportPath" -ForegroundColor Green