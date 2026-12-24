#requires -Version 7.3
[CmdletBinding()]
param([switch]$Latest,[switch]$CheckOnly,[string]$WinSource='https://github.com/Lemxy/WinRust.git',[string]$StageSource='https://github.com/e1roy/stage-manager-for-windows.git',[string]$Maker='makensis.exe')
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
$repo=$PSScriptRoot
$work=Join-Path $env:TEMP ("YD-"+[guid]::NewGuid().ToString('N'))
New-Item $work -ItemType Directory|Out-Null
$bin=Join-Path $work 'bin'
New-Item $bin -ItemType Directory|Out-Null
# chill fork: always build against the WinRust/Stage commits the patch series was made for.
# The upstream compatibility workflow still passes -Latest when a newer upstream tag appears;
# ignoring that switch here keeps the v0.2.6 patches reproducible.
$rust='70c5360e770ff2616b840f557eab0f437c14b1c4'
$stage='e24e80ca597dbb317bcf3b5387da81a68fe802ab'
function New-PatchedSource($source,$ref,$folder,$patches,$expected){
 Write-Host "Checking $ref in $folder"
 git init -q $folder
 Push-Location $folder
 try{
  git -c core.autocrlf=false fetch --quiet --depth=1 $source $ref
  git -c core.autocrlf=false checkout -q --detach FETCH_HEAD
  foreach($patch in $patches){
   $file=$patch.FullName
   Write-Host $patch.Name
   try { git apply --index --binary --whitespace=nowarn $file }
   catch {
    if(!$Latest){throw}
    git apply --reverse --check --binary $file
    Write-Host 'Already applied in upstream'
   }
  }
  $tree=git write-tree
  if(!$Latest -and $tree -ne $expected){throw "Tree mismatch $tree"}
 }finally{Pop-Location}
}
$series=Get-ChildItem "$repo/patches/winrust-main/*.patch" | Sort-Object Name
New-PatchedSource $WinSource $rust "$work/rust" $series '97244c1eb937c343aa096ae5dcaabafd3637c657'
New-PatchedSource $StageSource $stage "$work/stage" @(Get-Item "$repo/patches/stage.patch","$repo/patches/stage-dialog-repaint.patch","$repo/patches/stage-qqmusic-edge.patch","$repo/patches/stage-browser-background.patch","$repo/patches/stage-strip-click-through.patch") '8cc920e330316c88235e768cdbd7f37dd2768a52'
if($CheckOnly){return}
Push-Location "$work/rust"
try{
 $outDir='target/release'
 if($env:YD_SHARED_TARGET){
  # Local builds reuse one Cargo target folder so dependencies are not recompiled for every version.
  $env:CARGO_TARGET_DIR=$env:YD_SHARED_TARGET
  $outDir=Join-Path $env:YD_SHARED_TARGET 'release'
  $env:RUSTFLAGS="-C target-feature=+crt-static --remap-path-prefix=$env:USERPROFILE=USER"
 }else{
  $env:RUSTFLAGS="-C target-feature=+crt-static --remap-path-prefix=$env:USERPROFILE=USER --remap-path-prefix=$pwd=SOURCE"
 }
 cargo build --locked --release -p topbar -p rtaskmgr-win32 -p oxid-settings
 cargo test --locked --release -p topbar -- liquid:: fade:: chrome_profile pinmatch native_panel dock_glass tray:: shelf:: clock personal::motion system_group speaker_highlight language_highlight tray_highlight lang:: island::
 Copy-Item (Join-Path $outDir 'topbar.exe'),(Join-Path $outDir 'oxid-settings.exe'),(Join-Path $outDir 'rtaskmgr-win32.exe') $bin
}finally{Pop-Location}
Push-Location "$work/stage/stage_mgr_go"
try{
 $env:STAGEMANAGER_DATA_DIR="$work/stage-test"
 go test ./...
 go vet ./...
 go tool mygo build
 Copy-Item build/windows-amd64/StageManagerForWindows.exe $bin
}finally{Pop-Location}
& "$repo/Package.ps1" -Bin $bin -Maker $Maker
