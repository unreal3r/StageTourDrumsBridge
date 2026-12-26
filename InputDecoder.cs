using System;

internal sealed class InputDecoder {
 internal const uint Snare=2,Kick=16,Colors=13,Cymbal=32,Tom=512;
 internal static readonly uint[] Masks={2,16,40,36,33,520,516,513};
 readonly bool conservative,adaptive;
 byte held,blocked;
 uint previous;
 internal long AmbiguousReports{get;private set;}
 internal long SuppressedEdges{get;private set;}
 internal InputDecoder(bool conservative=false,bool adaptive=false){this.conservative=conservative;this.adaptive=adaptive;}
 internal void Reset(){held=blocked=0;previous=0;}
 internal void Seed(uint bits){Reset();held=adaptive?Resolve(bits):Active(bits);previous=bits;}
 internal static byte Active(uint bits){byte result=0;for(int i=0;i<8;i++)if((bits&Masks[i])==Masks[i])result|=(byte)(1<<i);return result;}
 internal byte Step(uint bits,byte detail=0){
  if(adaptive){byte next=Resolve(bits);byte adaptiveRising=(byte)(next&~held);byte raw=Active(bits);if((bits&(Cymbal|Tom))==(Cymbal|Tom)&&(bits&Colors)!=0){AmbiguousReports++;for(int i=2;i<8;i++)if((raw&~next&(1<<i))!=0&&(Active(previous)&(1<<i))==0)SuppressedEdges++;}held=next;previous=bits;return adaptiveRising;}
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
 // The shared tom qualifier is also asserted by the snare. Prefer established
 // instruments and newly explained colors, never generate a hit from a held report.
 // Fourth report byte is retained by callers but its behavior for mixed colors
 // is not established, so it is deliberately not treated as an independent flag.
 byte Resolve(uint bits){
  byte raw=Active(bits);
  if((bits&(Cymbal|Tom))!=(Cymbal|Tom))return raw;
  byte result=(byte)(raw&3);
  uint newColors=(bits&Colors)&~previous;
  bool newC=(bits&Cymbal)!=0&&(previous&Cymbal)==0;
  bool newT=(bits&Tom)!=0&&(previous&Tom)==0;
  bool snare=(bits&Snare)!=0;
  for(int i=2;i<5;i++){
   byte cym=(byte)(1<<i),tom=(byte)(1<<(i+3));
   if((raw&cym)==0)continue;
   bool hc=(held&cym)!=0,ht=(held&tom)!=0;
   bool fresh=(newColors&(Masks[i]&Colors))!=0;
   if(hc)result|=cym;
   if(ht)result|=tom;
   if(hc||ht){
    if(hc&&!ht&&newT&&!snare&&newColors==0)result|=tom;
    if(ht&&!hc&&newC&&newColors==0)result|=cym;
    continue;
   }
   if(snare){result|=cym;continue;}
   if(fresh&&newT&&!newC)result|=tom;
   else if(fresh&&newC&&!newT)result|=cym;
   else if(newT&&newC){result|=cym;result|=tom;}
   else if(newT)result|=tom;
   else result|=cym;
  }
  return result;
 }
}
