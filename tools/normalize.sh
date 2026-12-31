#!/usr/bin/env bash
# The analyzers insist on CRLF everywhere and a byte order mark in C# files.
cd "$(dirname "$0")/.." || exit 1
git ls-files -co --exclude-standard | grep -E '\.(cs|csproj|props|targets|json|md|yml|axaml|slnx|xml|config|txt|js|html|css|ps1|psm1|psd1)$|^\.' | while read -r file; do
  [ -f "$file" ] || continue
  sed -i 's/\r$//; s/$/\r/' "$file"
  case "$file" in *.cs) sed -i '1s/^\xEF\xBB\xBF//; 1s/^/\xEF\xBB\xBF/' "$file" ;; esac
done
