using System;

internal static class DecoderTests {
 static void Equal(byte actual,byte expected,string label){if(actual!=expected)throw new Exception(label+": expected "+expected+", got "+actual);}
 static void Main(){
  var d=new InputDecoder();
  uint[] masks={2,16,40,36,33,520,516,513};
  for(int i=0;i<8;i++){d.Reset();Equal(d.Step(masks[i]),(byte)(1<<i),"single");Equal(d.Step(masks[i]),0,"held");Equal(d.Step(0),0,"release");Equal(d.Step(masks[i]),(byte)(1<<i),"retrigger");}
  d.Reset();Equal(d.Step(18),3,"snare and kick");Equal(d.Step(16),0,"partial release");Equal(d.Step(18),1,"snare while kick held");
  d.Reset();d.Seed(2);Equal(d.Step(2),0,"identification");d.Step(0);Equal(d.Step(2),1,"post identification");
  // Exhaustively compare every two-report transition in the observed 10-bit state space.
  for(uint a=0;a<1024;a++)for(uint b=0;b<1024;b++){
   d.Reset();d.Step(a);byte expected=0;
   for(int i=0;i<8;i++)if((b&masks[i])==masks[i]&&(a&masks[i])!=masks[i])expected|=(byte)(1<<i);
   Equal(d.Step(b),expected,"legacy parity");
  }
  var x=new InputDecoder(true);
  Equal(x.Step(40),4,"yellow cymbal");Equal(x.Step(40|516),64,"blue tom added without cross-product ghost edges");
  Equal(x.Step(40|516),0,"ambiguous held");Equal(x.Step(40),0,"tom released");x.Step(0);
  Equal(x.Step(40|516),108,"fully simultaneous ambiguity retained rather than guessed");
  x.Reset();Equal(x.Step(18),3,"experimental independent hits");
  var events=new System.Collections.Generic.List<DrumEvent>();var v=new VirtualInput(events.Add);
  v.Down(DrumPad.Snare);v.Down(DrumPad.Snare);v.Up(DrumPad.Snare);v.Down(DrumPad.Snare);
  if(events.Count!=2)throw new Exception("Virtual key repeat suppression");
  v.Down(DrumPad.Pedal);v.Down(DrumPad.HiHat);v.ReleaseAll();
  if(events.Count!=5||!events[3].HiHatOpen||events[4].HiHatOpen||events[4].Pad!=DrumPad.Pedal)throw new Exception("Virtual pedal state");
  for(int i=0;i<8;i++){if(DrumInput.NoteIndex((DrumPad)i,false)!=i||DrumInput.NoteIndex((DrumPad)i,true)!=(i==2?8:i))throw new Exception("Shared note mapping");}
  if(DrumInput.NoteIndex(DrumPad.Pedal,false)!=9||!DrumInput.IsOpen(256,false)||DrumInput.IsOpen(256,true))throw new Exception("Shared pedal mapping");
  var mixer=new DrumMixer(48000,100);var buffer=new float[480];
  if(mixer.Render(buffer,480))throw new Exception("Mixer idle");
  mixer.Hit(new DrumEvent(DrumPad.Snare,false));mixer.Hit(new DrumEvent(DrumPad.Kick,false));if(!mixer.Render(buffer,480)||!Array.Exists(buffer,x=>Math.Abs(x)>.01f))throw new Exception("Mixer polyphony");
  for(int i=0;i<480;i++)if(!float.IsFinite(buffer[i])||Math.Abs(buffer[i])>1)throw new Exception("Mixer bounds");
  for(int i=0;i<300;i++)mixer.Hit(new DrumEvent(DrumPad.HiHat,true));if(mixer.Dropped!=44)throw new Exception("Mixer queue bounds");mixer.Render(buffer,480);
  Console.WriteLine("Decoder, virtual input and mixer regression tests passed.");
 }
}
