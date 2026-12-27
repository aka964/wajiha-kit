#!/bin/bash
# Stop: while the kit is building a backend and a frontend together, Claude does not finish with half of it. The user asked once
# and expects to open a browser and find everything; "the API is ready" is not that.
#
# Active only in a folder whose PLAN.md says "Status: building" (setup writes it, and changes it to "done" at the end).
# The connection of the frontend to the local API is made here when it is all or part of what is missing: no question, no env file for the user.
# It asks again as long as each stretch of work leaves less to do. A stop with nothing done since the last one goes through,
# so a question to the user, or a real obstacle, never loops.
set -u
. "$(dirname "$0")/lib.sh"
hook_read_input

PLAN="$HOOK_ROOT/PLAN.md"
[ -f "$PLAN" ] || exit 0
grep -Eiq '^Status:[[:space:]]*building' "$PLAN" || exit 0
if [ -f "$HOOK_STATE_DIR/task-mode.json" ] && [ "$(jq -r '.mode // empty' "$HOOK_STATE_DIR/task-mode.json" 2>/dev/null)" = read-only ]; then exit 0; fi
# An agent is still working: its result comes back to the session by itself.
[ -n "$(hook_field '.background_tasks[]? | select(.type == "subagent") | .id')" ] && exit 0

LEFT="$(bash "$(dirname "$0")/kit-build-check.sh" "$HOOK_ROOT" 2>&1)"
[ $? -eq 0 ] && exit 0
CONNECTED=""
if printf '%s\n' "$LEFT" | grep -q '^web runs on mock data'; then
  CONNECTED="$(bash "$(dirname "$0")/kit-connect-api.sh" "$HOOK_ROOT/web" 2>/dev/null)"
  if [ -n "$CONNECTED" ]; then
    LEFT="$(bash "$(dirname "$0")/kit-build-check.sh" "$HOOK_ROOT" 2>&1)"
    if [ $? -eq 0 ]; then
      echo "The kit has just connected web/ to the API ($CONNECTED). Nothing else is missing. Restart the dev server, sign in and open each part once in the browser on the real API, fix what fails, then write \"Status: done\" in PLAN.md and report. Do not ask the user about the connection: it is made." >&2
      exit 2
    fi
  fi
fi
COUNT="$(printf '%s\n' "$LEFT" | grep -c .)"

mkdir -p "$HOOK_STATE_DIR" 2>/dev/null
STATE="$HOOK_STATE_DIR/build-gate"
BEFORE=""
[ -f "$STATE" ] && BEFORE="$(tr -cd '0-9' <"$STATE")"
printf '%s\n' "$COUNT" >"$STATE" 2>/dev/null

if [ "$(hook_field '.stop_hook_active')" = true ] && [ -n "$BEFORE" ] && [ "$COUNT" -ge "$BEFORE" ]; then
  jq -nc --arg m "The project is not finished: $COUNT things are still missing (PLAN.md). Write \"continue\" to go on." '{systemMessage: $m}'
  exit 0
fi

{
  [ -n "$CONNECTED" ] && echo "The kit has just connected web/ to the API ($CONNECTED): do not ask the user about it."
  echo "The project the user asked for is not finished. Still missing ($COUNT):"
  printf '%s\n' "$LEFT" | head -n 25
  [ "$COUNT" -gt 25 ] && echo "... and $((COUNT - 25)) more: run kit-build-check.sh"
  echo "Go on with the next part of PLAN.md now, its API and its screens, without asking. Only when something needs an answer that the user alone can give: ask it and end the turn again."
} >&2
exit 2
