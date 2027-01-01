#!/usr/bin/env bash
# The same line endings everywhere: LF and a byte order mark in C# files, CRLF in all others.
cd "$(dirname "$0")/.." || exit 1
git ls-files -co --exclude-standard | grep -E '\.(cs|csproj|props|targets|json|md|yml|axaml|slnx|xml|config|txt|js|html|css|ps1|psm1|psd1)$|^\.' | perl -ne '
  chomp; my $file = $_;
  next unless -f $file;
  open(my $in, "<:raw", $file) or die "$file: $!"; local $/; my $before = <$in> // ""; close $in;
  my $after = $before =~ s/\r*\n/\n/gr;
  $after = $file =~ /\.cs$/ ? "\xEF\xBB\xBF" . ($after =~ s/^(?:\xEF\xBB\xBF)+//r) : $after =~ s/\n/\r\n/gr;
  next if $after eq $before;
  open(my $out, ">:raw", $file) or die "$file: $!"; print $out $after; close $out;'
