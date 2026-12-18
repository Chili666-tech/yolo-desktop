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
$rust='544e8c9194aee47f280dd52441d1fbc4d0aa9f1e'
$stage='e24e80ca597dbb317bcf3b5387da81a68fe802ab'
if($Latest){
 $rust=(Invoke-RestMethod https://api.github.com/repos/Lemxy/WinRust/releases/latest).tag_name
 $stage=(Invoke-RestMethod https://api.github.com/repos/e1roy/stage-manager-for-windows/releases/latest).tag_name
 if($rust -notmatch '^v?\d+\.\d+\.\d+$' -or $stage -notmatch '^v?\d+\.\d+\.\d+$'){throw 'Review release names'}
}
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
$series=@(Get-ChildItem "$repo/patches/winrust/*.patch"|Sort-Object Name)+@(Get-Item "$repo/patches/standalone.patch","$repo/patches/native-panels.patch","$repo/patches/media-events.patch","$repo/patches/chrome-profiles.patch")
New-PatchedSource $WinSource $rust "$work/rust" $series 'd0992c84b25b20c699f50eb2dfbccc880d2cf36b'
New-PatchedSource $StageSource $stage "$work/stage" @(Get-Item "$repo/patches/stage.patch","$repo/patches/stage-dialog-repaint.patch","$repo/patches/stage-qqmusic-edge.patch","$repo/patches/stage-browser-background.patch") 'a8e4feeb605799e8ad13ad161eba66d21d89db98'
if($CheckOnly){return}
Push-Location "$work/rust"
try{
 $env:RUSTFLAGS="-C target-feature=+crt-static --remap-path-prefix=$env:USERPROFILE=USER --remap-path-prefix=$pwd=SOURCE"
 cargo build --locked --release -p topbar -p rtaskmgr-win32
 cargo test --locked --release -p topbar -- chrome_profile native_panel dock_glass tray:: clock personal::motion system_group speaker_highlight language_highlight tray_highlight lang:: island::
 Copy-Item target/release/topbar.exe,target/release/rtaskmgr-win32.exe $bin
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

