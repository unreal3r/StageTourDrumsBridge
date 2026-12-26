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
  var ad=new InputDecoder(false,true);
  void Sequence(uint[] reports,byte[] expected,string label){ad.Reset();for(int i=0;i<reports.Length;i++)Equal(ad.Step(reports[i]),expected[i],label+" "+i);}
  foreach(uint color in new uint[]{8,4,1}){
   uint cym=32|color,tom=512|color;byte cb=(byte)(color==8?4:color==4?8:16),tb=(byte)(cb<<3);
   Sequence(new[]{cym,cym|514,514u,0u},new byte[]{cb,1,0,0},"cym then snare");
   Sequence(new[]{514u,cym|514,cym,0u},new byte[]{1,cb,0,0},"snare then cym");
   Sequence(new[]{cym|514,0u},new byte[]{(byte)(cb|1),0},"simultaneous snare cym");
   Sequence(new[]{16u,cym|530,530u,16u,0u},new byte[]{2,(byte)(cb|1),0,0,0},"kick snare cym");
   Sequence(new[]{cym,cym|tom,tom,0u},new byte[]{cb,tb,0,0},"same color cym then tom");
   Sequence(new[]{tom,cym|tom,cym,0u},new byte[]{tb,cb,0,0},"same color tom then cym");
   Sequence(new[]{tom,0u,tom,tom,0u,tom},new byte[]{tb,0,tb,0,0,tb},"fast roll no filter");
  }
  Sequence(new uint[]{40,40|516,40,0},new byte[]{4,64,0,0},"mixed colors");
  Sequence(new uint[]{2,514,0,2,514,0},new byte[]{1,0,0,1,0,0},"partial snare report");
  var events=new System.Collections.Generic.List<DrumEvent>();var v=new VirtualInput(events.Add);
  v.Down(DrumPad.Snare);v.Down(DrumPad.Snare);v.Up(DrumPad.Snare);v.Down(DrumPad.Snare);
  if(events.Count!=2)throw new Exception("Virtual key repeat suppression");
  v.Down(DrumPad.Pedal);v.Down(DrumPad.HiHat);v.ReleaseAll();
  if(events.Count!=5||!events[3].HiHatOpen||events[4].HiHatOpen||events[4].Pad!=DrumPad.Pedal)throw new Exception("Virtual pedal state");
  for(int i=0;i<8;i++){if(DrumInput.NoteIndex((DrumPad)i,false)!=i||DrumInput.NoteIndex((DrumPad)i,true)!=(i==2?8:i))throw new Exception("Shared note mapping");}
  if(DrumInput.NoteIndex(DrumPad.Pedal,false)!=9||!DrumInput.IsOpen(256,false)||DrumInput.IsOpen(256,true))throw new Exception("Shared pedal mapping");
  var mixer=new DrumMixer(48000,100);var buffer=new float[960];
  if(mixer.Render(buffer,480))throw new Exception("Mixer idle");
  mixer.Hit(new DrumEvent(DrumPad.Snare,false));mixer.Hit(new DrumEvent(DrumPad.Kick,false));if(!mixer.Render(buffer,480)||!Array.Exists(buffer,x=>Math.Abs(x)>.01f))throw new Exception("Mixer polyphony");
  for(int i=0;i<480;i++)if(!float.IsFinite(buffer[i])||Math.Abs(buffer[i])>1)throw new Exception("Mixer bounds");
  for(int i=0;i<300;i++)mixer.Hit(new DrumEvent(DrumPad.HiHat,true));if(mixer.Dropped!=44)throw new Exception("Mixer queue bounds");mixer.Render(buffer,480);
  using(var wav=new System.IO.MemoryStream()){
   using(var writer=new System.IO.BinaryWriter(wav,System.Text.Encoding.ASCII,true)){writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(40);writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);writer.Write((short)2);writer.Write(48000);writer.Write(192000);writer.Write((short)4);writer.Write((short)16);writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(4);writer.Write((short)16384);writer.Write((short)-8192);}
   wav.Position=0;var sample=WaveSample.Read(wav,48000);if(sample.Length!=2||sample[0]!=.5f||sample[1]!=-.25f)throw new Exception("Stereo WAV decoding");
   var bank=new float[10][];for(int i=0;i<10;i++)bank[i]=sample;var stereoMixer=new DrumMixer(48000,100,bank);stereoMixer.Hit(new DrumEvent(DrumPad.Snare,false));var pair=new float[2];stereoMixer.Render(pair,1);if(pair[0]!=.5f||pair[1]!=-.25f)throw new Exception("Stereo mixer channel preservation");
  }
  foreach(int dpi in new[]{96,120,144,168,192,240,288}){
   int D(int x)=>(int)Math.Round(x*dpi/96.0);
   var m=new EditorMetrics(D(5),D(18),D(25),D(48),D(28),D(34),D(8));
   int buttonBottom=m.Label+m.Gap+m.Combo+m.Gap+m.Label+m.Gap+m.Field+m.Gap+m.Button;
   if(buttonBottom!=m.Group)throw new Exception("Editor group clips controls at "+dpi);
   for(int slots=1;slots<=2;slots++){int lastBottom=m.Padding+m.Glyph+m.Gap+(slots-1)*(m.Group+m.Gap)+m.Group;if(lastBottom+m.Padding!=m.Card(slots))throw new Exception("Editor card clips at "+dpi);}
  }
  // Swapping a slot must not change the sample of a voice already in flight.
  var liveBank=new float[10][];for(int i=0;i<10;i++)liveBank[i]=new float[]{.1f,.2f,.3f,.4f,.1f,.2f};
  var liveMixer=new DrumMixer(48000,100,liveBank);var livePair=new float[2];
  liveMixer.Hit(new DrumEvent(DrumPad.Snare,false));liveMixer.Render(livePair,1);
  if(livePair[0]!=.1f||livePair[1]!=.2f)throw new Exception("Initial live sample");
  liveMixer.ReplaceSample(0,new float[]{.2f,.1f});
  liveMixer.Render(livePair,1);if(livePair[0]!=.3f||livePair[1]!=.4f)throw new Exception("Active voice sample changed");
  liveMixer.Hit(new DrumEvent(DrumPad.Snare,false));liveMixer.Render(livePair,1);
  if(Math.Abs(livePair[0]-.3f)>.00001f||Math.Abs(livePair[1]-.3f)>.00001f)throw new Exception("New voice does not use replacement");
  liveMixer.Render(livePair,1);if(livePair[0]!=0||livePair[1]!=0)throw new Exception("Short replacement tail");
  foreach(var range in new[]{new SliderRange(0,100),new SliderRange(0,150),new SliderRange(-12,12),new SliderRange(-100,100)}){
   if(range.At(0)!=range.Minimum||range.At(1)!=range.Maximum||range.At(-1)!=range.Minimum||range.At(2)!=range.Maximum)throw new Exception("Slider endpoints");
   for(int n=range.Minimum;n<=range.Maximum;n++)if(range.At(range.Fraction(n))!=n)throw new Exception("Slider round trip");
   if(range.Minimum<0&&(range.At(.5)!=0||range.Fraction(0)!=.5))throw new Exception("Slider center");
  }
  var config=new HidOptions(profile:new MidiProfile{Channel=16},conservative:true,retriggerMs:999,adaptive:true);
  if(config.RetriggerMs!=50||!config.Adaptive||!config.Conservative||config.Profile.Message(38,100)!=0x64269Fu)throw new Exception("HID configuration");
  var inputProfile=new MidiProfile();var configCopy=new HidOptions(profile:inputProfile);inputProfile.Notes[0]=0;if(configCopy.Profile.Notes[0]!=38)throw new Exception("HID profile snapshot");
  var slugs=new System.Collections.Generic.HashSet<string>();foreach(var pack in SoundCatalog.Packs){
   if(!slugs.Add(pack.Slug)||pack.Hash.Length!=64||Convert.FromHexString(pack.Hash).Length!=32||pack.Count<=0||pack.MB<=0||(pack.FullKit&&pack.Map.Length!=10))throw new Exception("Invalid sound catalog "+pack.Name);
  }
  var preset=new SoundPreset{Name="Test"};foreach(var slot in preset.Slots)slot.File="test.wav";preset.Validate();var copied=preset.Copy();copied.Slots[0].Pitch=12;if(preset.Slots[0].Pitch!=0)throw new Exception("Preset copy");
  string replayPath=System.IO.Path.GetTempFileName();try{
   System.IO.File.WriteAllText(replayPath,"arrival_ms,device,report_index,report_count,gap_ms,hex\n0,1,0,1,0,0028000100\n1,1,0,1,1,002A020100\n2,1,0,1,1,0002020000\n3,1,0,1,1,0000000000\n");
   string replay=HidReplay.Compare(replayPath,0);if(!replay.Contains("Yellow tom: 1 baseline / 0 conservative / 0 adaptive"))throw new Exception("Replay ghost suppression: "+replay);
  }finally{System.IO.File.Delete(replayPath);}
  DrumPad[] leftExpected={DrumPad.Tom3,DrumPad.Kick,DrumPad.Ride,DrumPad.Crash,DrumPad.HiHat,DrumPad.Tom2,DrumPad.Tom1,DrumPad.Snare,DrumPad.Pedal};
  for(int i=0;i<leftExpected.Length;i++){var p=(DrumPad)i;if(DrumInput.MapPhysical(p,false)!=p||DrumInput.MapPhysical(p,true)!=leftExpected[i]||DrumInput.MapPhysical(leftExpected[i],true)!=p)throw new Exception("Left-handed mapping "+p);}
  if(DrumInput.NoteIndex(DrumInput.MapPhysical(DrumPad.Ride,true),true)!=8||!new HidOptions(leftHanded:true).LeftHanded)throw new Exception("Left-handed hi-hat routing");
  Console.WriteLine("Decoder, virtual input, stereo mixer and WAV regression tests passed.");
 }
}
