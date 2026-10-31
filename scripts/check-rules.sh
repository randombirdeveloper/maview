#!/usr/bin/env bash
set -euo pipefail

MAX_LINES=300
FAILED=0

report() {
  echo "RULE VIOLATION: $1"
  FAILED=1
}

mapfile -t FILES < <(git ls-files --cached --others --exclude-standard \
  | grep -E '\.(cs|xaml|axaml|go|json|md|yml|yaml|sh|props|csproj)$' \
  | grep -vE '(^|/)(bin|obj|node_modules|vendor)/' || true)

for file in "${FILES[@]}"; do
  [ -f "$file" ] || continue
  lines=$(wc -l < "$file")
  if [ "$lines" -gt "$MAX_LINES" ]; then
    report "$file has $lines lines (max $MAX_LINES)"
  fi
done

for file in "${FILES[@]}"; do
  [ -f "$file" ] || continue
  case "$file" in
    *.cs|*.go)
      if grep -nE '^\s*(//|/\*|\*/|\*\s)' "$file" > /dev/null; then
        report "$file contains comments"
      fi
      ;;
    *.xaml|*.axaml)
      if grep -n '<!--' "$file" > /dev/null; then
        report "$file contains comments"
      fi
      ;;
  esac
done

for file in "${FILES[@]}"; do
  [ -f "$file" ] || continue
  case "$file" in
    *.cs)
      if grep -nE 'Color\.(FromRgb|FromArgb|Parse)|"#[0-9A-Fa-f]{6,8}"' "$file" > /dev/null; then
        case "$file" in
          */Schemes/*|*/Palettes/*|tests/*) ;;
          *) report "$file contains color literals outside theme files" ;;
        esac
      fi
      if grep -nE '(language|culture|lang|locale)[A-Za-z]*\s*(==|!=)\s*"(tr|en)' "$file" > /dev/null; then
        report "$file branches on language"
      fi
      ;;
  esac
done

if ! git diff --cached --name-only | grep -qx 'MEMORY.md'; then
  report "MEMORY.md is not staged"
fi

if [ "$FAILED" -ne 0 ]; then
  echo "Fix the violations above before committing."
  exit 1
fi

echo "All repository rules passed."
