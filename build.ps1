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
$extra=Join-Path $Destination 'models/ultra'
New-Item -ItemType Directory -Force $extra|Out-Null
$ultra='https://huggingface.co/leogaudin/sherpa-onnx-nemo-parakeet-ultra-int8/resolve/f7bc472677ff70be95cdb0ef9df509fee6f5ec0b'
$files=@{
'encoder.int8.onnx'='8bd3b8dc07056def6dfd19910e9f90c9e1a4e7e20901f58bdfe2a570a8081a2a'
'decoder.int8.onnx'='94373c6405c8149d1c9d1e9862514e0e3e88dab1c7de18fac9d5df9c6ba5efdd'
'joiner.int8.onnx'='8a71aaccfdba3d451775507a889afd2257d2e754463fd81095a8c8f290f924c2'
'tokens.txt'='d58544679ea4bc6ac563d1f545eb7d474bd6cfa467f0a6e2c1dc1c7d37e3c35d'
}
function Get-ExtraModelFile($url,$file,$hash){
 if(!(Test-Path $file)){
  curl.exe -fsSL --retry 3 "$url" -o "$file.part"
  if($LASTEXITCODE -or (Get-FileHash "$file.part").Hash -ne $hash){throw "Download or checksum failed for $file"}
  Move-Item "$file.part" $file
 }
 if((Get-FileHash $file).Hash -ne $hash){throw "Invalid checksum for $file"}
}
foreach($file in $files.Keys){
 Get-ExtraModelFile "$ultra/$file" "$ModelCache/ultra-$file" $files[$file]
 Copy-Item "$ModelCache/ultra-$file" "$extra/$file"
}
$bn='sherpa-onnx-streaming-zipformer-bn-vosk-2026-02-09'
Get-ExtraModelFile "https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/$bn.tar.bz2" "$ModelCache/bn.tar.bz2" '1BC89D81EE33BA7DDEF8454736AEEB55E3CC1593274272485C6DA342202B4B18'
$bnDir=New-Item -ItemType Directory -Force "$Destination/models/bn"
tar.exe -xf "$ModelCache/bn.tar.bz2" -C $bnDir.FullName --strip-components 1 "$bn/encoder.onnx" "$bn/decoder.onnx" "$bn/joiner.onnx" "$bn/tokens.txt" "$bn/README.md"
if($LASTEXITCODE){throw 'Bangla model extraction failed'}
