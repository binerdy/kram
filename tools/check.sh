#!/usr/bin/env bash
# Builds everything, then runs the tests; prints only what needs attention.
cd "$(dirname "$0")/.." || exit 1
bash tools/normalize.sh
dotnet build "${1:-Kram.slnx}" -v q --nologo 2>&1 | grep -E "error|warning" | sed 's/\[[A-Z]:.*//; s/[A-Z]:.kram.//' | sort -u | cut -c1-260 | head -60
[ "${PIPESTATUS[0]}" -eq 0 ] || exit 1
dotnet test --solution Kram.slnx --no-build --no-ansi 2>&1 | grep -vE '^\s*$|Running tests' | tail -"${LINES_SHOWN:-40}"
exit "${PIPESTATUS[0]}"
