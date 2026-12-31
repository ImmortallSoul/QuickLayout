$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$work=Join-Path ([IO.Path]::GetTempPath()) ("QuickLayout-"+[guid]::NewGuid())
$pub="$work\publish"
$package="$work\QuickLayout"
$out="$PSScriptRoot\dist"
$name='QuickLayout-Portable-win-x64.zip'
New-Item -ItemType Directory -Path "$package\Data","$package\Licenses" | Out-Null
try {
    dotnet publish "$PSScriptRoot\QuickLayout.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:PortableBuild=true -o $pub
    if ($LASTEXITCODE) { throw 'Publish failed' }
    Copy-Item "$pub\QuickLayout.exe" $package
    foreach ($file in 'CREDITS','en','ru','uk','tech','extra') {
        Copy-Item "$pub\Data\$file.txt" "$package\Data"
    }
    New-Item -ItemType File -Path "$package\Data\custom.txt" | Out-Null
    Copy-Item "$PSScriptRoot\Portable.txt" "$package\README.txt"
    $assets=Get-Content "$PSScriptRoot\obj\project.assets.json" -Raw | ConvertFrom-Json
    foreach ($runtime in 'NETCore','WindowsDesktop') {
        $lib=$assets.project.frameworks.PSObject.Properties.Value.downloadDependencies | Where-Object name -eq "Microsoft.$runtime.App.Runtime.win-x64"
        if ($lib.version -notmatch '^\[([\d.]+),') { throw "Missing version: $runtime" }
        $relative="$($lib.name)\$($Matches[1])"
        $dir=$assets.packageFolders.PSObject.Properties.Name | ForEach-Object { Join-Path $_ $relative } | Where-Object { Test-Path $_ } | Select-Object -First 1
        if (!$dir) { throw "Missing license folder: $runtime" }
        $license=if ($runtime -eq 'NETCore') {'LICENSE.TXT'} else {'LICENSE'}
        Copy-Item "$dir\$license" "$package\Licenses\$runtime-LICENSE.txt"
        if (Test-Path "$dir\THIRD-PARTY-NOTICES.TXT") {
            Copy-Item "$dir\THIRD-PARTY-NOTICES.TXT" "$package\Licenses\$runtime-NOTICES.txt"
        }
    }
    [IO.Compression.ZipFile]::CreateFromDirectory($package,"$work\$name",[IO.Compression.CompressionLevel]::Optimal,$true)
    [IO.Compression.ZipFile]::ExtractToDirectory("$work\$name","$work\test folder")
    $check="$work\test folder\QuickLayout"
    if ((Get-Item "$check\Data\custom.txt").Length -ne 0) { throw 'Nonempty user dictionary' }
    foreach ($mode in '--test','--ui-test') {
        $p=Start-Process "$check\QuickLayout.exe" -WorkingDirectory $work -ArgumentList $mode -PassThru
        if (!$p.WaitForExit(60000)) { $p.Kill(); throw "Timeout: $mode" }
        Write-Host "Portable $mode exit=$($p.ExitCode)"
        if ($p.ExitCode -ne 0) { throw "Failed: $mode" }
    }
    New-Item -ItemType Directory -Path $out -Force | Out-Null
    Copy-Item "$work\$name" "$out\$name" -Force
    Get-FileHash "$out\$name" | Format-List Path,Hash
} finally {
    Remove-Item -LiteralPath $work -Recurse -Force
}
