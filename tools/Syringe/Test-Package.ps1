param(
    [Parameter(Mandatory)][string]$Archive,
    [Parameter(Mandatory)][string]$CodeWalker
)
$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$CodeWalker/CodeWalker.Core.dll").Path)
$pack=[CodeWalker.GameFiles.RpfFile]::new((Resolve-Path -LiteralPath $Archive).Path,'dlc.rpf')
$pack.ScanStructure($null,$null)

function Read-PackXml([string]$name) {
    $entry=$pack.AllEntries | Where-Object Name -eq $name
    if(!$entry){throw "Missing $name"}
    return [xml][Text.Encoding]::UTF8.GetString($pack.ExtractFile($entry))
}

$setup=(Read-PackXml 'setup2.xml').SSetupData
$content=(Read-PackXml $setup.datFile).CDataFileMgr__ContentsOfDataFileXml
$stream=$content.contentChangeSets.Item | Where-Object changeSetName -ceq 'LS_SANTE_STREAM'
if(!$stream){throw 'Missing LS_SANTE_STREAM'}
foreach($group in 'GROUP_MAP','GROUP_MAP_SP'){
    $binding=$setup.contentChangeSetGroups.Item | Where-Object NameHash -ceq $group
    if($binding.ContentChangeSets.Item -cnotcontains $stream.changeSetName){
        throw "$group does not enable LS_SANTE_STREAM"
    }
}
$rpfPath="$($setup.deviceName):/%PLATFORM%/syringe.rpf"
$required=@{RPF_FILE=$rpfPath; DLC_ITYP_REQUEST="$rpfPath/ls_sante.ytyp"}
foreach($type in $required.Keys){
    $file=$content.dataFiles.Item | Where-Object fileType -ceq $type
    if($file.filename -cne $required[$type] -or $stream.filesToEnable.Item -cnotcontains $required[$type]){
        throw "Missing stream registration for $type"
    }
}
$nested=$pack.Children | Where-Object Path -eq 'dlc.rpf\x64\syringe.rpf'
if(!$nested){throw 'Missing x64/syringe.rpf'}
$entry=$nested.AllEntries | Where-Object Name -eq 'ls_sante.ytyp'
$catalog=[CodeWalker.GameFiles.YtypFile]::new()
$catalog.Load($nested.ExtractFile($entry),$entry)
if($catalog.AllArchetypes.Count -ne 2){throw 'Expected two drawable archetypes'}
foreach($name in 'ls_syringe','ls_piston'){
    $hash=[CodeWalker.GameFiles.JenkHash]::GenHash($name)
    $type=$catalog.AllArchetypes | Where-Object {
        $_.BaseArchetypeDef.name.Hash -eq $hash -and $_.BaseArchetypeDef.assetName.Hash -eq $hash
    }
    if(!$type){throw "Missing archetype for $name"}
    $entry=$nested.AllEntries | Where-Object Name -eq "$name.ydr"
    $model=[CodeWalker.GameFiles.YdrFile]::new()
    $model.Load($nested.ExtractFile($entry),$entry)
    if($model.Drawable.Name -cne "$name.#dr"){throw "Wrong drawable for $name"}
}
Write-Output 'Verified GROUP_MAP and GROUP_MAP_SP, stream paths, both archetypes and drawables.'
