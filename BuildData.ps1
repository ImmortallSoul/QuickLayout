# Rebuild the three frequency lists from the original UTF-8 files.
$ErrorActionPreference = 'Stop'
foreach ($lang in 'en','ru','uk') {
    $source = Join-Path $PSScriptRoot "${lang}_full.txt"
    if (!(Test-Path $source)) {
        Invoke-WebRequest -UseBasicParsing "https://raw.githubusercontent.com/hermitdave/FrequencyWords/master/content/2018/$lang/${lang}_full.txt" -OutFile $source
    }
    $pattern = switch ($lang) {
        en { "^[a-z']{3,24} ([0-9]+)$" }
        ru { '^[\u0430-\u044f\u0451]{3,24} ([0-9]+)$' }
        uk { '^[\u0430-\u0449\u044c\u044e\u044f\u0454\u0456\u0457\u0491]{3,24} ([0-9]+)$' }
    }
    $limit = @{en=250000;ru=500000;uk=250000}[$lang]
    $list = [Collections.Generic.List[string]]::new()
    foreach ($line in [IO.File]::ReadLines($source)) {
        if ($line -cmatch $pattern) {
            if ([int]$Matches[1] -lt 2) { break }
            $list.Add($line)
            if ($list.Count -ge $limit) { break }
        }
    }
    if ($list.Count -lt 50000) { throw "Incomplete dictionary: $lang" }
    [IO.File]::WriteAllLines((Join-Path $PSScriptRoot "Data/$lang.txt"),$list)
    "$lang $($list.Count)"
}
