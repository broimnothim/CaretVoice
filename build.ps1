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
New-Item -ItemType Directory -Force $ModelCache |Out-Null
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
$v2='sherpa-onnx-nemo-parakeet-tdt-0.6b-v2-int8'
Get-ExtraModelFile "https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/$v2.tar.bz2" "$ModelCache/v2.tar.bz2" '6FC4426B54AA549A0019B8A75B8DEA59164E71790A37AC56A045AD57F915F714'
$v2Dir=New-Item -ItemType Directory -Force "$Destination/models/v2"
tar.exe -xf "$ModelCache/v2.tar.bz2" -C $v2Dir.FullName --strip-components 1 "$v2/encoder.int8.onnx" "$v2/decoder.int8.onnx" "$v2/joiner.int8.onnx" "$v2/tokens.txt" "$v2/README.md"
if($LASTEXITCODE){throw 'English model extraction failed'}
$bn='sherpa-onnx-streaming-zipformer-bn-vosk-2026-02-09'
Get-ExtraModelFile "https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/$bn.tar.bz2" "$ModelCache/bn.tar.bz2" '1BC89D81EE33BA7DDEF8454736AEEB55E3CC1593274272485C6DA342202B4B18'
$bnDir=New-Item -ItemType Directory -Force "$Destination/models/bn"
tar.exe -xf "$ModelCache/bn.tar.bz2" -C $bnDir.FullName --strip-components 1 "$bn/encoder.onnx" "$bn/decoder.onnx" "$bn/joiner.onnx" "$bn/tokens.txt" "$bn/README.md"
if($LASTEXITCODE){throw 'Bangla model extraction failed'}
Get-ExtraModelFile 'https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-base-q5_1.bin' "$ModelCache/ggml-base-q5_1.bin" '422F1AE452ADE6F30A004D7E5C6A43195E4433BC370BF23FAC9CC591F01A8898'
Copy-Item "$ModelCache/ggml-base-q5_1.bin" "$Destination/models/"
Get-ExtraModelFile 'https://api.nuget.org/v3-flatcontainer/whisper.net.runtime/1.9.1/whisper.net.runtime.1.9.1.nupkg' "$ModelCache/detector.zip" 'B5224F0DAD44D5EB8233E5D83F4333A8A3FCCADC77095F50F361F06D65E0736B'
tar.exe -xf "$ModelCache/detector.zip" -C $Destination --strip-components 2 build/win-x64/whisper.dll build/win-x64/ggml-base-whisper.dll build/win-x64/ggml-cpu-whisper.dll build/win-x64/ggml-whisper.dll
if($LASTEXITCODE){throw 'Detector runtime extraction failed'}
Copy-Item "$PSScriptRoot/licenses/*whisper*.txt","$PSScriptRoot/licenses/ggml.txt" "$Destination/licenses/"
