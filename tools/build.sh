#!/usr/bin/env bash
# Builds one project and prints only what needs attention.
cd "$(dirname "$0")/.." || exit 1
bash tools/normalize.sh
dotnet build "$1" -v q --nologo 2>&1 | grep -E "error|warn" | sed 's/\[[A-Z]:.*//; s/[A-Z]:.kram.//' | sort -u | cut -c1-230 | head -60
exit "${PIPESTATUS[0]}"
