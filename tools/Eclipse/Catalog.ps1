# Run after loading CodeWalker and the current hospital manifest.
$catalogDir = New-Item -ItemType Directory -Force artifacts/EclipseCatalog
$manifest = [xml][IO.File]::ReadAllText("artifacts/_manifest.ymf.xml")
$wanted = @{}
foreach($node in $manifest.SelectNodes('//itypDepArray/Item')){
 if($node.InnerText -notlike 'shmann_*' -and !(Test-Path (Join-Path $catalogDir.FullName ($node.InnerText+'.ytyp.xml')))){
  $wanted[$node.InnerText+'.ytyp']=$true
 }
}
function Export-EclipseTypes($archive) {
 foreach($entry in $archive.AllEntries){
  if(!$wanted.ContainsKey($entry.Name)){continue}
  $n=''
  $xml=[CodeWalker.GameFiles.MetaXml]::GetXml($entry,$entry.File.ExtractFile($entry),[ref]$n,'')
  if(!$xml){throw $entry.Path}
  [IO.File]::WriteAllText((Join-Path $catalogDir.FullName ($entry.Name+'.xml')),$xml)
  $wanted.Remove($entry.Name)
  Write-Output $entry.Path
 }
 foreach($child in $archive.Children){Export-EclipseTypes $child}
}
$packs = @('update/x64/dlcpacks/mpheist4/dlc1.rpf','update/x64/dlcpacks/mpheist4/dlc2.rpf','update/x64/dlcpacks/mpsecurity/dlc1.rpf','x64c.rpf','x64i.rpf','x64h.rpf','x64g.rpf','update/update.rpf')
$packs += 'mpapartment','mpheist','mpvinewood','mpheist4','mptuner','mpchristmas2017','mpheist3','mpexecutive','mpsecurity','mpimportexport' | ForEach-Object {"update/x64/dlcpacks/$_/dlc.rpf"}
$packs += Get-ChildItem $Game -Filter 'x64*.rpf' | Where-Object Name -notin $packs | Select-Object -ExpandProperty Name
foreach($pack in $packs){
 if(!$wanted.Count){break}
 if(!(Test-Path -LiteralPath "$Game/$pack")){continue}
 $archive=[CodeWalker.GameFiles.RpfFile]::new("$Game/$pack",$pack)
 $archive.ScanStructure($null,$null)
 Export-EclipseTypes $archive
}
if($wanted.Count){throw ("Missing types: "+($wanted.Keys -join ', '))}
