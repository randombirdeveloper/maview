$ErrorActionPreference = "Stop"
$maxLines = 300
$failed = $false

function Report-Violation($msg) {
    Write-Host "RULE VIOLATION: $msg" -ForegroundColor Red
    $script:failed = $true
}

$files = git ls-files --cached --others --exclude-standard | Where-Object {
    $_ -match '\.(cs|xaml|axaml|go|json|md|yml|yaml|sh|ps1|props|csproj)$' -and
    $_ -notmatch '(^|/)(bin|obj|node_modules|vendor)/'
}

foreach ($file in $files) {
    if (Test-Path $file) {
        $lines = (Get-Content $file).Count
        if ($lines -gt $maxLines) {
            Report-Violation "$file has $lines lines (max $maxLines)"
        }
    }
}

foreach ($file in $files) {
    if (-not (Test-Path $file)) { continue }
    if ($file -match '\.(cs|go)$') {
        $found = Select-String -Path $file -Pattern '^\s*(//|/\*|\*/|\*\s)'
        if ($found) {
            Report-Violation "$file contains comments"
        }
    }
    if ($file -match '\.(xaml|axaml)$') {
        $found = Select-String -Path $file -Pattern '<!--'
        if ($found) {
            Report-Violation "$file contains comments"
        }
    }
}

foreach ($file in $files) {
    if (-not (Test-Path $file)) { continue }
    if ($file -match '\.cs$') {
        if ($file -notmatch '(/|\\)(Schemes|Palettes|tests)(/|\\)') {
            $found = Select-String -Path $file -Pattern 'Color\.(FromRgb|FromArgb|Parse)|"#[0-9A-Fa-f]{6,8}"'
            if ($found) {
                Report-Violation "$file contains color literals outside theme files"
            }
        }
        $langBranch = Select-String -Path $file -Pattern '(language|culture|lang|locale)[A-Za-z]*\s*(==|!=)\s*"(tr|en)'
        if ($langBranch) {
            Report-Violation "$file branches on language"
        }
    }
}

if ($failed) {
    Write-Host "Fix violations above." -ForegroundColor Red
    exit 1
}

Write-Host "All repository rules passed." -ForegroundColor Green
exit 0
