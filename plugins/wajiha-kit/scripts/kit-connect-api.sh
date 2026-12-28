#!/bin/bash
# Points a frontend the kit built at a backend on this machine. The connection is part of what the user asked for: setup runs this
# without a question, and build-gate.sh runs it when setup did not. Claude's own tools stay away from .env* files, which can hold
# secrets; this writes known, public values for this machine and prints nothing else of the file.
#
#   kit-connect-api.sh <frontend folder> [http://localhost:<port>]     without the address: the one of ../api
#
# dashboard: .env.development (committed: `npm run dev` then talks to the API for everyone who clones the project).
# fullstack: .env.local, made from .env.example when missing (`npm run dev:api` reads it).
set -u
WEB="${1:-}"
API="${2:-}"
if [ -z "$API" ]; then
  API="$(cat "$WEB"/../api/src/*/Properties/launchSettings.json 2>/dev/null | sed -nE 's/.*"applicationUrl": *"(http:[^";]+).*/\1/p' | head -n 1)"
fi
API="${API:-http://localhost:5080}"
API="${API%/}"
[ -f "$WEB/package.json" ] || { echo "usage: kit-connect-api.sh <frontend folder> [http://localhost:<port>]" >&2; exit 64; }
# Only this machine: a real host is the user's own decision, in their own env file or CI variables.
printf '%s' "$API" | grep -Eq '^http://(localhost|127\.0\.0\.1):[0-9]{2,5}$' || { echo "only a backend on this machine: http://localhost:<port>" >&2; exit 64; }

# set_key <file> <KEY> <value>: replaces the line of KEY, or adds it. Everything else in the file stays.
set_key() {
  local text
  text="$(awk -v key="$2" -v line="$2=\"$3\"" '
    index($0, key "=") == 1 { if (!done) print line; done = 1; next }
    { print }
    END { if (!done) print line }' "$1")" && [ -n "$text" ] && printf '%s\n' "$text" >"$1"
}

if grep -q '^VITE_USE_MOCK=' "$WEB/.env.development" 2>/dev/null; then
  set_key "$WEB/.env.development" VITE_USE_MOCK false
  set_key "$WEB/.env.development" VITE_API_BASE_URL "$API"
  set_key "$WEB/.env.development" VITE_AUTH_BASE_URL ""
  echo "connected: npm run dev uses $API"
elif grep -q '^VITE_ADMIN_API_URL=' "$WEB/.env.example" 2>/dev/null; then
  [ -f "$WEB/.env.local" ] || cat "$WEB/.env.example" >"$WEB/.env.local"
  set_key "$WEB/.env.local" VITE_ADMIN_API_MOCK false
  set_key "$WEB/.env.local" VITE_ADMIN_API_URL "$API/v1"
  echo "connected: npm run dev:api uses $API/v1"
else
  echo "no env file of the kit's dashboard or fullstack foundation in $WEB" >&2
  exit 1
fi
