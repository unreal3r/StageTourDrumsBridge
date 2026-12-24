using System;

internal sealed class InputDecoder {
 internal const uint Snare=2,Kick=16,Colors=13,Cymbal=32,Tom=512;
 internal static readonly uint[] Masks={2,16,40,36,33,520,516,513};
 readonly bool conservative;
 byte held,blocked;
 uint previous;
 internal long AmbiguousReports{get;private set;}
 internal long SuppressedEdges{get;private set;}
 internal InputDecoder(bool conservative=false){this.conservative=conservative;}
 internal void Reset(){held=blocked=0;previous=0;}
 internal void Seed(uint bits){Reset();held=Active(bits);previous=bits;}
 internal static byte Active(uint bits){byte result=0;for(int i=0;i<8;i++)if((bits&Masks[i])==Masks[i])result|=(byte)(1<<i);return result;}
 internal byte Step(uint bits){
  byte active=Active(bits),rising=(byte)(active&~held);
  blocked&=active;
  uint colors=bits&Colors;
  if((bits&(Cymbal|Tom))==(Cymbal|Tom)&&colors!=0){
   AmbiguousReports++;
   if(conservative){
    // Shared qualifiers make simultaneous tom/cymbal assignment ambiguous.
    // Preserve established instruments; when exactly one new qualifier arrives,
    // a previously held color is not enough evidence for another strike.
    uint newQual=(bits&~previous)&(Cymbal|Tom);
    uint newColors=colors&~previous;
    for(int i=2;i<8;i++){
     byte flag=(byte)(1<<i);
     if((rising&flag)==0)continue;
     uint qualifier=i<5?Cymbal:Tom,color=Masks[i]&Colors;
     bool oppositeHeld=(held&(1<<(i<5?i+3:i-3)))!=0;
     if((oppositeHeld&&(newColors&color)==0)||(newQual!=0&&newQual!=(Cymbal|Tom)&&(newColors&color)!=0&&qualifier!=newQual)){
      blocked|=flag;SuppressedEdges++;
     }
    }
   }
  }
  held=active;previous=bits;
  return (byte)(rising&~blocked);
 }
}
