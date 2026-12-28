#!/bin/bash
# Gives a new project its own local ports, so two projects of the kit can run at the same time. Run once, right after the
# foundations are copied and renamed, before anything is installed or started.
#
#   kit-ports.sh <folder that holds api/ and web/, or the api project itself>
#
# One number NN per project, from its path: web 30NN, the browser tests 31NN, API 52NN, database 55NN. A number is skipped when
# one of its ports answers now, or when a Docker container of another project, running or stopped, has its database port.
# Prints the four ports. Run again, it changes nothing and prints them again.
set -u
ROOT="$(cd "${1:-.}" 2>/dev/null && pwd)" || { echo "usage: kit-ports.sh <project folder>" >&2; exit 64; }
API="$ROOT/api"
[ -f "$API/compose.yaml" ] || API="$ROOT"
WEB="$ROOT/web"
[ -f "$API/compose.yaml" ] || { echo "no api foundation of the kit in $ROOT" >&2; exit 64; }

report() { echo "web $1, browser tests $2, api $3, database $4"; }
DB_NOW="$(sed -nE 's/.*127\.0\.0\.1:([0-9]+):5432.*/\1/p' "$API/compose.yaml" | head -n 1)"
if [ "$DB_NOW" != 5433 ]; then
  case "$DB_NOW" in
    55[0-9][0-9]) nn="${DB_NOW#55}"; report "30$nn" "31$nn" "52$nn" "$DB_NOW"; exit 0 ;;
    *) echo "compose.yaml has a port of its own ($DB_NOW): left as it is" >&2; exit 0 ;;
  esac
fi

answers() { (exec 3<>"/dev/tcp/127.0.0.1/$1") 2>/dev/null; }
TAKEN=""
if command -v docker >/dev/null 2>&1; then
  ids="$(docker ps -aq 2>/dev/null)"
  # shellcheck disable=SC2086 # one id per word
  [ -n "$ids" ] && TAKEN="$(docker inspect -f '{{json .HostConfig.PortBindings}}' $ids 2>/dev/null)"
fi
n=$(($(printf '%s' "$ROOT" | cksum | cut -d' ' -f1) % 99))
for _ in $(seq 99); do
  nn="$(printf '%02d' $((n + 1)))"
  n=$(((n + 1) % 99))
  case "$TAKEN" in *"\"55$nn\""*) continue ;; esac
  answers "30$nn" || answers "52$nn" || answers "55$nn" || break
done
W="30$nn" E="31$nn" A="52$nn" D="55$nn"

# change <sed script> <file>...: only the files that exist, written through so their mode stays.
change() {
  local script="$1" file text
  shift
  for file in "$@"; do
    [ -f "$file" ] || continue
    text="$(sed -E "$script" "$file"; printf x)" && printf '%s' "${text%x}" >"$file"
  done
}
change "s/5433/$D/g; s/5080/$A/g; s#localhost:(3000|5190)#localhost:$W#g; s#(\"http://localhost:$W\"), \"http://localhost:$W\"#\\1#" \
  "$API"/{compose.yaml,CLAUDE.md,README.md} "$API"/src/*/appsettings.Development.json "$API"/src/*/Properties/launchSettings.json \
  "$API"/tests/*/HttpTests.cs
if [ -f "$WEB/package.json" ]; then
  # strictPort: on another port the API would refuse the page (CORS), so a busy port is said, not dodged.
  change "s/^( *)port: 3000,/\\1port: $W,\\
\\1strictPort: true,/; s/DEV_PORT = 5190/DEV_PORT = $W/" "$WEB/vite.config.ts"
  change "s/:(3000|5190)/:$W/g; s/(3100|5191)/$E/g" \
    "$WEB"/{CLAUDE.md,README.md,STRUCTURE.md,playwright.config.ts,.env.example} "$WEB/.claude/rules/testing.md" "$WEB/e2e/fixtures/app.ts" \
    "$WEB/scripts/e2e-server.mjs"
  change "s#localhost:5190#localhost:$W#g" "$WEB"/src/shared/env/{origin.ts,public-env.test.ts,schema.test.ts} "$WEB/vitest.config.ts"
fi
report "$W" "$E" "$A" "$D"
