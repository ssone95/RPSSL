#!/usr/bin/env bash

set -e

echo "Cleaning previous coverage results..."
find . -type d -name "TestResults" -exec rm -rf {} +
find . -name "coverage.cobertura.xml" -delete
rm -rf coverage-report

echo "Running tests with coverage..."
dotnet test \
  /p:CollectCoverage=true \
  /p:CoverletOutputFormat=cobertura

echo "Installing ReportGenerator if missing..."
dotnet tool install -g dotnet-reportgenerator-globaltool >/dev/null 2>&1 || true

echo "Generating merged report..."
reportgenerator \
  -reports:"**/coverage.cobertura.xml" \
  -targetdir:"coverage-report" \
  -reporttypes:"HtmlInline;Cobertura"

# Full html report path
full_path="$(pwd)/coverage-report/index.html"
echo "Coverage report generated at: $full_path"