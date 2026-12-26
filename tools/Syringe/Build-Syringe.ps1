param(
    [Parameter(Mandatory)][string]$Drawable,
    [Parameter(Mandatory)][string]$CodeWalker,
    [string]$Python='python'
)
$ErrorActionPreference='Stop'
$workspace=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$dir=(New-Item -ItemType Directory -Force (Join-Path $workspace 'artifacts/SyringeSource')).FullName
$out=(New-Item -ItemType Directory -Force (Join-Path $workspace 'artifacts/Syringe')).FullName
$pack=(New-Item -ItemType Directory -Force "$out/ls_sante").FullName
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$CodeWalker/CodeWalker.Core.dll").Path)
$ydr=[CodeWalker.GameFiles.YdrFile]::new()
$ydr.Load([IO.File]::ReadAllBytes((Resolve-Path $Drawable).Path))
[IO.File]::WriteAllText("$dir/original.ydr.xml",[CodeWalker.GameFiles.YdrXml]::GetXml($ydr,$dir))
& $Python "$PSScriptRoot/split.py" $dir $out
if($LASTEXITCODE){throw 'Mesh split failed'}
$names='ls_syringe','ls_piston'
$items=foreach($name in $names){
    $xml=[IO.File]::ReadAllText("$dir/$name.ydr.xml")
    $y=[CodeWalker.GameFiles.XmlYdr]::GetYdr($xml,$dir)
    $bytes=$y.Save()
    [IO.File]::WriteAllBytes("$out/$name.ydr",$bytes)
    $test=[CodeWalker.GameFiles.YdrFile]::new()
    $test.Load($bytes)
    [IO.File]::WriteAllText("$dir/$name.check.xml",[CodeWalker.GameFiles.YdrXml]::GetXml($test,$dir))
    $d=([xml]$xml).Drawable
    $min=$d.BoundingBoxMin.OuterXml.Replace('BoundingBoxMin','bbMin')
    $max=$d.BoundingBoxMax.OuterXml.Replace('BoundingBoxMax','bbMax')
    $center=$d.BoundingSphereCenter.OuterXml.Replace('BoundingSphereCenter','bsCentre')
    $radius=$d.BoundingSphereRadius.OuterXml.Replace('BoundingSphereRadius','bsRadius')
    @"
  <Item type="CBaseArchetypeDef">
   <lodDist value="40"/><flags value="0"/><specialAttribute value="0"/>
   $min $max $center $radius
   <hdTextureDist value="10"/><name>$name</name>
   <textureDictionary/><clipDictionary/><drawableDictionary/><physicsDictionary/>
   <assetType>ASSET_TYPE_DRAWABLE</assetType><assetName>$name</assetName><extensions/>
  </Item>
"@
}
& $Python "$PSScriptRoot/verify.py" $dir
if($LASTEXITCODE){throw 'Rebuilt drawable verification failed'}
$types=[xml]"<CMapTypes><extensions/><archetypes>$items</archetypes><name>ls_sante</name><dependencies/><compositeEntityTypes itemType='CCompositeEntityType'/></CMapTypes>"
$ytyp=[CodeWalker.GameFiles.XmlMeta]::GetRSCData($types)
[IO.File]::WriteAllBytes("$out/ls_sante.ytyp",$ytyp)
$rpf=[CodeWalker.GameFiles.RpfFile]
$open=[CodeWalker.GameFiles.RpfEncryption]::OPEN
$work=(New-Item -ItemType Directory (Join-Path $dir ([guid]::NewGuid().ToString('N')))).FullName
$archive=$rpf::CreateNew($work,'dlc.rpf',$open)
foreach($file in 'setup2.xml','content.xml'){
    [void]$rpf::CreateFile($archive.Root,$file,[IO.File]::ReadAllBytes("$PSScriptRoot/$file"),$false)
}
$x64=$rpf::CreateDirectory($archive.Root,'x64')
$models=$rpf::CreateNew($x64,'syringe.rpf',$open)
foreach($file in 'ls_syringe.ydr','ls_piston.ydr','ls_sante.ytyp'){
    [void]$rpf::CreateFile($models.Root,$file,[IO.File]::ReadAllBytes("$out/$file"),$false)
}
& "$PSScriptRoot/Test-Package.ps1" -Archive "$work/dlc.rpf" -CodeWalker $CodeWalker
Copy-Item -LiteralPath "$work/dlc.rpf" -Destination "$pack/dlc.rpf" -Force
Write-Output "Built $pack/dlc.rpf"
