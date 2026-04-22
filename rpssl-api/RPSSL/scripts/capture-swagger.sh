#!/usr/bin/env bash
set -euo pipefail

API_BASE="${RPSSL_API_URL:-http://localhost:5144}"
OUT="$(dirname "$0")/../docs/api/swagger-snapshot.json"

echo "Capturing Swagger spec from $API_BASE ..."
curl -fsSk "$API_BASE/swagger/v2/swagger.json" | jq . > "$OUT"
echo "Written to $OUT"

