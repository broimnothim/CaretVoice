[CmdletBinding()]
param([string]$Destination = (Join-Path $PSScriptRoot 'dist/CaretVoice-Windows'),
      [string]$ModelCache = (Join-Path $PSScriptRoot '.cache/models'))
$ErrorActionPreference='Stop'
if(Test-Path $Destination){throw 'Use a new output directory.'}
$project=Join-Path $PSScriptRoot 'src'
dotnet restore $project --locked-mode
if($LASTEXITCODE){throw 'Restore failed'}
dotnet publish $project -c Release --no-restore -p:DebugType=None -o $Destination
if($LASTEXITCODE){throw 'Publish failed'}
$hashes=@{v2='6FC4426B54AA549A0019B8A75B8DEA59164E71790A37AC56A045AD57F915F714';v3='A2BC508667E1016024D4A335627C1F3D866A0B9E70A2279FED299B18E756E3D1'}
New-Item -ItemType Directory -Force $ModelCache |Out-Null
foreach($version in 'v2','v3'){
    $name="sherpa-onnx-nemo-parakeet-tdt-0.6b-$version-int8"
    $archive=Join-Path $ModelCache "$version.tar.bz2"
    if(!(Test-Path $archive)){
        curl.exe -fsSL --retry 2 -o "$archive.part" "https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/$name.tar.bz2"
        if($LASTEXITCODE){throw 'Download failed'}
        Move-Item -LiteralPath "$archive.part" -Destination $archive
    }
    if((Get-FileHash $archive).Hash -ne $hashes[$version]){throw 'Wrong model digest'}
    $dir=New-Item -ItemType Directory -Force "$Destination/models/$version"
    tar.exe -xf $archive -C $dir.FullName --strip-components 1 "$name/encoder.int8.onnx" "$name/decoder.int8.onnx" "$name/joiner.int8.onnx" "$name/tokens.txt" "$name/README.md"
    if($LASTEXITCODE){throw 'Model extraction failed'}
}
Copy-Item "$PSScriptRoot/docs/prova.html" "$Destination/Test.html"
Copy-Item "$PSScriptRoot/README.txt","$PSScriptRoot/LICENSE","$PSScriptRoot/THIRD_PARTY.md" -Destination $Destination
$licenses=New-Item -ItemType Directory -Path "$Destination/licenses"
foreach($license in 'dotnet','NAudio','onnxruntime','sherpa-onnx'){
    Copy-Item "$PSScriptRoot/licenses/$license.txt" -Destination $licenses.FullName
}
$assets=Get-Content "$project/obj/project.assets.json" -Raw | ConvertFrom-Json
$packages=$assets.packageFolders.psobject.Properties.Name | Select-Object -First 1
foreach($runtime in 'microsoft.netcore.app.runtime.win-x64','microsoft.windowsdesktop.app.runtime.win-x64'){
    $version=($assets.project.frameworks.psobject.Properties.Value.downloadDependencies | Where-Object name -eq $runtime | Select-Object -First 1).version
    if($version -match '\d+\.\d+\.\d+'){
        $notice=Join-Path $packages "$runtime/$($Matches[0])/THIRD-PARTY-NOTICES.TXT"
        if(Test-Path $notice){Copy-Item $notice "$licenses/$runtime-notices.txt"}
    }
}
