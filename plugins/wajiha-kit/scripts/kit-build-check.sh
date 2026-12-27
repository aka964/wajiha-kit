#!/bin/bash
# Is everything the user asked for really there, in the browser? For a project the kit builds as api/ and web/ side by side.
#
#   kit-build-check.sh [folder that holds api/, web/ and PLAN.md]
#
# Prints one line per thing that is missing and exits 1, or "complete" and exits 0. It compares files, so it cannot be talked
# into a yes: every path of the API's own OpenAPI document must be called by the frontend, the demo pages must be gone, the
# frontend must not run on mock data, and every part of PLAN.md must be ticked.
#
# PLAN.md:  "- [ ] 1. Patients"  a part, ticked when it works in the browser
#           "- later: /v1/reports/{id} the reason"  a path left without a screen because the user agreed to it
set -u
ROOT="${1:-.}"
SPEC="$ROOT/api/docs/api/openapi.json"
PLAN="$ROOT/PLAN.md"
WEB="$ROOT/web"
MISSING=0
miss() { printf '%s\n' "$1"; MISSING=$((MISSING + 1)); }

command -v jq >/dev/null 2>&1 || { echo "jq is not installed" >&2; exit 64; }
# shellcheck source=jq-compat.sh
. "$(dirname "${BASH_SOURCE[0]}")/jq-compat.sh"

# One spelling for both sides: no leading slash, no version, every parameter is {}.
same_spelling() { sed -E -e 's/\$\{[^}]*\}/{}/g' -e 's/\{[^}]*\}/{}/g' -e 's#^/+##' -e 's#^v[0-9]+/##' -e 's#/+$##' | sort -u; }

# A helper that adds the id to a path, `byId('/v1/labs')`: only one this file defines as `${base}/${id}`, called with a path.
by_id() {
  local text helper
  text="$(tr -d '\r' | tr '\n' ' ')"
  printf '%s' "$text" | grep -oE 'const [A-Za-z_]+ = \([A-Za-z_]+(: string)?\) => \([A-Za-z_]+(: string)?\) => +`\$\{[A-Za-z_]+\}/\$\{[A-Za-z_]+\}`' | awk '{print $2}' \
    | while IFS= read -r helper; do
        printf '%s' "$text" | grep -oE "[^A-Za-z_]$helper\((['\"])[^'\"]*['\"]\)" | sed -E "s/^[^'\"]*['\"]([^'\"]*)['\"].*$/\1\/{}/"
      done | same_spelling
}

if [ -f "$PLAN" ]; then
  while IFS= read -r part; do
    [ -n "$part" ] && miss "part not finished: $part"
  done <<<"$(tr -d '\r' <"$PLAN" | sed -nE 's/^[[:space:]]*[-*] \[ \] +(.*)$/\1/p')"
else
  miss "PLAN.md is missing: the list of what the user asked for"
fi

ENDPOINTS=""
for file in "$WEB/src/constants/api.ts" "$WEB/src/features/admin/api/endpoints.ts"; do
  [ -f "$file" ] && ENDPOINTS="$file"
done

if [ ! -f "$SPEC" ]; then
  miss "api: no docs/api/openapi.json yet"
elif [ -z "$ENDPOINTS" ]; then
  miss "web: not built yet"
else
  SPEC_PATHS="$(jq -r '.paths | keys[]' "$SPEC" 2>/dev/null)"
  [ -n "$SPEC_PATHS" ] || miss "api: docs/api/openapi.json has no paths"
  CALLED="$(tr -d '\r' <"$ENDPOINTS" | grep -oE "'[^']*'|\"[^\"]*\"|\`[^\`]*\`" | sed -E 's/^.(.*).$/\1/' | same_spelling)
$(by_id <"$ENDPOINTS")"
  LATER="$( [ -f "$PLAN" ] && tr -d '\r' <"$PLAN" | sed -nE 's/^[[:space:]]*[-*] later: +(\/[^[:space:]]+).*$/\1/p' | same_spelling)"
  while IFS= read -r path; do
    [ -n "$path" ] || continue
    plain="$(printf '%s\n' "$path" | same_spelling)"
    printf '%s\n%s\n' "$CALLED" "$LATER" | grep -Fxq -- "$plain" || miss "no screen uses $path"
  done <<<"$SPEC_PATHS"

  # A demo page stays only when the user's own project has that resource.
  for demo in dashboard/warehouses dashboard/suppliers dashboard/units-of-measure dashboard/categories admin/suppliers; do
    if [ -d "$WEB/src/features/$demo" ] && ! printf '%s\n' "$SPEC_PATHS" | grep -Eq "/${demo##*/}(/|$)"; then
      miss "demo page still there: ${demo##*/}"
    fi
  done
fi

# The later file wins, as Vite reads them.
mock=""
for file in "$WEB/.env.development" "$WEB/.env.local" "$WEB/.env.development.local"; do
  [ -f "$file" ] || continue
  value="$(tr -d '\r" ' <"$file" | sed -nE 's/^VITE_(USE|ADMIN_API)_MOCK=(.*)$/\2/p' | tail -n 1)"
  [ -n "$value" ] && mock="$value"
done
[ "$mock" = true ] && miss "web runs on mock data, not on the API: run kit-connect-api.sh"

[ "$MISSING" -eq 0 ] || exit 1
echo complete
