[CmdletBinding()]
param([string]$Destination = (Join-Path $PSScriptRoot 'dist/CaretVoice-Windows'),
      [string]$ModelCache = (Join-Path $PSScriptRoot '.cache/models'))

$ErrorActionPreference = 'Stop'
if (Test-Path -LiteralPath $Destination) {
    throw 'Choose a new output directory with -Destination to avoid mixing releases.'
}
$project = Join-Path $PSScriptRoot 'src'
$publish = Join-Path $project 'bin/Release/net8.0-windows/win-x64'
$files = @{
    'ggml-base-q5_1.bin'  = '422F1AE452ADE6F30A004D7E5C6A43195E4433BC370BF23FAC9CC591F01A8898'
    'ggml-small-q5_1.bin' = 'AE85E4A935D7A567BD102FE55AFC16BB595BDB618E11B2FC7591BC08120411BB'
}

dotnet restore $project --locked-mode
if ($LASTEXITCODE -ne 0) { throw 'NuGet restore failed.' }
dotnet publish $project -c Release --no-restore -p:DebugType=None
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

New-Item -ItemType Directory -Force -Path $ModelCache | Out-Null
foreach ($file in $files.Keys) {
    $local = Join-Path $ModelCache $file
    if (!(Test-Path -LiteralPath $local)) {
        curl.exe -fsSL --retry 2 -o "$local.part" "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/$file"
        if ($LASTEXITCODE -ne 0) { throw "Download failed for $file" }
        if ((Get-FileHash -LiteralPath "$local.part").Hash -ne $files[$file]) { throw "Invalid digest for $file" }
        Rename-Item -LiteralPath "$local.part" -NewName $file
    }
    if ((Get-FileHash -LiteralPath $local).Hash -ne $files[$file]) { throw "Invalid digest for $file" }
}

New-Item -ItemType Directory -Path $Destination | Out-Null
New-Item -ItemType Directory -Path "$Destination/models","$Destination/runtimes" | Out-Null
foreach ($file in $files.Keys) { Copy-Item -LiteralPath (Join-Path $ModelCache $file) -Destination "$Destination/models" }
Copy-Item -LiteralPath "$publish/publish/CaretVoice.exe" -Destination $Destination
Copy-Item -LiteralPath "$publish/runtimes/win-x64" -Destination "$Destination/runtimes" -Recurse
Copy-Item -LiteralPath "$PSScriptRoot/licenses" -Destination $Destination -Recurse
Copy-Item -LiteralPath "$PSScriptRoot/docs/prova.html" -Destination "$Destination/Test.html"
foreach ($doc in @('README.txt','THIRD_PARTY.md','LICENSE')) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $doc) -Destination $Destination
}
$assets = Get-Content -Raw "$project/obj/project.assets.json" | ConvertFrom-Json
$packages = $assets.packageFolders.PSObject.Properties.Name | Select-Object -First 1
$version = ($assets.project.frameworks.PSObject.Properties.Value.downloadDependencies |
    Where-Object name -eq 'Microsoft.NETCore.App.Runtime.win-x64' | Select-Object -First 1).version
if ($version -match '(\d+\.\d+\.\d+)') {
    $runtime = $Matches[1]
} else {
    $runtime = (Get-Content -Raw "$publish/CaretVoice.runtimeconfig.json" | ConvertFrom-Json).runtimeOptions.includedFrameworks |
        Where-Object name -eq 'Microsoft.NETCore.App' | Select-Object -ExpandProperty version
}
Copy-Item -LiteralPath "$packages/microsoft.netcore.app.runtime.win-x64/$runtime/THIRD-PARTY-NOTICES.TXT" -Destination "$Destination/licenses"
Write-Host "Ready: $Destination"
