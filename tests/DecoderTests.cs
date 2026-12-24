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
  Console.WriteLine("Decoder regression tests passed.");
 }
}
