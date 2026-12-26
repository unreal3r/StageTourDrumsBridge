using System;
// Named, validated configuration shared by physical playback and editor audition.
internal sealed class HidOptions{
 internal MidiProfile Profile{get;}
 internal bool Conservative{get;}
 internal bool Adaptive{get;}
 internal bool LeftHanded{get;}
 internal int RetriggerMs{get;}
 internal HidOptions(MidiProfile profile=null,bool conservative=false,int retriggerMs=0,bool adaptive=false,bool leftHanded=false){
  Profile=(profile??MidiProfile.Default()).Snapshot();Conservative=conservative;Adaptive=adaptive;LeftHanded=leftHanded;RetriggerMs=Math.Clamp(retriggerMs,0,50);
 }
}
