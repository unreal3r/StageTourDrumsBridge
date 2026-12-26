using System;

// Platform-neutral logical input contract. Raw HID masks remain in InputDecoder.
internal enum DrumPad { Snare,Kick,HiHat,Crash,Ride,Tom1,Tom2,Tom3,Pedal }
internal readonly record struct DrumEvent(DrumPad Pad,bool HiHatOpen);
internal static class DrumInput {
 // Fixed physical pad order R/Y/B/G; left-handed logical order is reversed.
 // Cymbal inputs are the three existing physical positions, reversed independently.
 internal static DrumPad MapPhysical(DrumPad pad,bool leftHanded)=>!leftHanded?pad:pad switch{
  DrumPad.Snare=>DrumPad.Tom3,DrumPad.Tom3=>DrumPad.Snare,
  DrumPad.Tom1=>DrumPad.Tom2,DrumPad.Tom2=>DrumPad.Tom1,
  DrumPad.HiHat=>DrumPad.Ride,DrumPad.Ride=>DrumPad.HiHat,_=>pad
 };
 internal const int StrikeCount=8,Count=9;
 internal static int NoteIndex(DrumPad pad,bool open)=>pad==DrumPad.Pedal?9:pad==DrumPad.HiHat&&open?8:(int)pad;
 internal static bool IsOpen(uint bits,bool traditional)=>((bits&256)!=0)!=traditional;
}
internal sealed class VirtualInput {
 readonly Action<DrumEvent> emit;
 int held;
 internal bool Open{get;private set;}
 internal VirtualInput(Action<DrumEvent> emit){this.emit=emit??throw new ArgumentNullException(nameof(emit));}
 internal void Strike(DrumPad pad){if((uint)pad>=DrumInput.StrikeCount)throw new ArgumentOutOfRangeException(nameof(pad));emit(new DrumEvent(pad,Open));}
 internal void Down(DrumPad pad){
  int i=(int)pad;if(i<0||i>=DrumInput.Count)throw new ArgumentOutOfRangeException(nameof(pad));
  int flag=1<<i;if((held&flag)!=0)return;held|=flag;
  if(pad==DrumPad.Pedal)SetPedal(true);else Strike(pad);
 }
 internal void Up(DrumPad pad){int i=(int)pad;if(i<0||i>=DrumInput.Count)return;held&=~(1<<i);if(pad==DrumPad.Pedal)SetPedal(false);}
 internal void SetPedal(bool open){if(Open==open)return;Open=open;emit(new DrumEvent(DrumPad.Pedal,open));}
 internal void ReleaseAll(){held=0;SetPedal(false);}
}
