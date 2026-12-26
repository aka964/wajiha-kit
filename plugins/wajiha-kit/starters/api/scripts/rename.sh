#!/usr/bin/env bash
# Gives the project its name, once, before the first build:  bash scripts/rename.sh ClinicBooking
# Changes "Starter" in file names, folders and text, and "starter" (the local database, the token's issuer) to
# clinic_booking. Works in Git Bash, on Linux and on macOS. Deletes itself when it is done.
set -euo pipefail

name="${1:-}"
if [[ ! "$name" =~ ^[A-Z][A-Za-z0-9]{1,49}$ ]]; then
  echo "usage: bash scripts/rename.sh <Name>   PascalCase, letters and digits: ClinicBooking" >&2
  exit 2
fi
case "$name" in
  Starter | System | Microsoft | Npgsql | Xunit | Testcontainers)
    echo "\"$name\" is already the name of something in this project: choose another" >&2
    exit 2
    ;;
esac

cd "$(dirname "$0")/.."
[[ -f Starter.slnx ]] || { echo "Starter.slnx is not here: already renamed?" >&2; exit 1; }
lower="$(printf '%s' "$name" | sed -E 's/([a-z0-9])([A-Z])/\1_\2/g' | tr '[:upper:]' '[:lower:]')"

# Build output holds the old names; it is made again by the next build.
find . \( -name bin -o -name obj \) -type d -prune -exec rm -r {} +

find . -type f -not -path './.git/*' -not -path './scripts/rename.sh' -print0 |
  while IFS= read -r -d '' file; do
    if grep -qiI starter "$file"; then
      sed -e "s/Starter/$name/g" -e "s/starter/$lower/g" "$file" >"$file.renaming"
      cat "$file.renaming" >"$file"
      rm "$file.renaming"
    fi
  done

# Deepest first, so a folder is renamed after what is in it.
find . -depth -name '*Starter*' -not -path './.git/*' -print0 |
  while IFS= read -r -d '' path; do
    base="$(basename "$path")"
    mv "$path" "$(dirname "$path")/${base//Starter/$name}"
  done

rm scripts/rename.sh
rmdir scripts 2>/dev/null || true
echo "Renamed to $name (database and token issuer: $lower). Next: dotnet format $name.slnx (the using lines sort by the new name)"
