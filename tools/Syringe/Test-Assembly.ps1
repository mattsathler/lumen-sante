$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom("$PWD\Dependencies\ScriptHookVDotNet3.dll")
$a=[Reflection.Assembly]::LoadFrom("$PWD\artifacts\Legacy\LumenSante.dll")
$t=$a.GetType("LumenSante.Runtime.Syringe")
$flags=[Reflection.BindingFlags]'NonPublic,Instance,Public'
$ctor=$t.GetConstructors($flags)[0]
$v=[GTA.Math.Vector3]
$approach=$a.GetType("LumenSante.Runtime.BloodDraw").GetMethod("LeftApproach",[Reflection.BindingFlags]'NonPublic,Static')
$puncture=$a.GetType("LumenSante.Runtime.BloodDraw").GetMethod("PuncturePoint",[Reflection.BindingFlags]'NonPublic,Static')
$align=$t.GetMethod('Align',$flags)
$bevel=$v::new(-.0009765625,0,-.132324219)
$seat=$v::new(-663.865,314.544,87.918)
function Read-Field($o,$n){$o.GetType().GetField($n,$flags).GetValue($o)}
$checks=0
foreach($degrees in 0..35){
 $angle=$degrees*[Math]::PI/18
 $front=$v::new(-[Math]::Sin($angle),[Math]::Cos($angle),0)
 $right=$v::Cross($front,$v::WorldUp)
 $center=$seat+$front*([float].55)
 $left=$center-$right*([float].4)
 foreach($player in @($left,$center,($center+$right*([float].4)))){
   $point=$approach.Invoke($null,[object[]]@($player,$seat,$front))
   $expected=if($player.Equals($center)){$center}else{$left}
   if($point.DistanceTo($expected) -gt .0002){throw "Wrong left arm approach at heading $angle"}
 }
 $facing=$front*([float]-1)
 $shoulder=$seat+$v::WorldUp*([float].30)
 $hand=$seat-$right*([float].19)+$facing*([float].12)-$v::WorldUp*([float].14)
 $inputs=[object[]]@($shoulder,$seat,$hand,$facing,$v::Zero)
 $target=$puncture.Invoke($null,$inputs)
 $outward=$inputs[4]
 if($v::Dot($outward,$facing) -le 0){throw "Anchor behind arm"}
 $skin=$target.DistanceTo($seat+($hand-$seat)*([float].14))
 if($skin -lt .0308 -or $skin -gt .0392){throw "Unexpected bare-arm offset $skin"}
 $obj=$ctor.Invoke([object[]]@($right,$front,$target,$v::Zero,$null,$null,$outward))
 $rot=Read-Field $obj 'rotation'
 $axis=Read-Field $obj 'axis'
 if(($rot*$v::WorldUp).DistanceTo($axis) -gt .000001){throw 'Axis mismatch'}
 if($v::Dot($outward,$axis) -lt .55){throw 'Barrel intersects the arm'}
 $procedure=Read-Field $obj 'procedure'
 $procedure.GetType().GetMethod('Locate',$flags).Invoke($procedure,@([float].006))
 $align.Invoke($obj,@($target))
 $point=(Read-Field $obj 'origin')+$rot*$bevel
 if($point.DistanceTo($target) -gt .0001){throw 'Needle bevel misses the marker'}
 $procedure.GetType().GetMethod('Drag',$flags).Invoke($procedure,@([float].013))
 $align.Invoke($obj,@($target))
 $point=(Read-Field $obj 'origin')+$rot*$bevel
 if($point.DistanceTo($target-$axis*([float].013)) -gt .0001){throw 'Off-axis insertion'}
 $parts=Read-Field (Read-Field $obj 'embedded') 'parts'
 $triangles=0
 foreach($part in $parts){$triangles+=(Read-Field $part 'Faces').Length}
 if($triangles -ne 898){throw "wrong triangles $triangles"}
 foreach($step in 0..55){
   $extension=[float]($step*.001)
   $seal=$rot*($v::WorldUp*([float](-.04638672+$extension)))
   $surface=$axis*([float](-.04638672+$extension))
   if($seal.DistanceTo($surface) -gt .000001){throw 'Seal mismatch'}
   $checks++
 }
}
"$checks orientation and stroke samples passed"
"108 left, center and right approach samples passed"
"36 bevel alignment and insertion checks passed"
