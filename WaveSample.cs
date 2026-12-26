using System;
using System.IO;
using System.Text;

// Stereo interleaved floats, resampled before playback. No audio API dependency.
internal static class WaveSample {
 internal static float[] Read(Stream stream,int targetRate){
  using var reader=new BinaryReader(stream,Encoding.ASCII,true);
  string Id()=>Encoding.ASCII.GetString(reader.ReadBytes(4));
  if(Id()!="RIFF")throw new InvalidDataException("Expected RIFF WAV.");uint riff=reader.ReadUInt32();if(Id()!="WAVE")throw new InvalidDataException("Expected WAVE.");
  long end=Math.Min(stream.Length,8L+riff);int tag=0,ch=0,rate=0,bits=0,align=0;long data=-1;uint size=0;
  while(stream.Position+8<=end){
   string id=Id();uint n=reader.ReadUInt32();long start=stream.Position,next=start+n+(n&1);
   if(start+n>end)throw new InvalidDataException("Truncated WAV chunk.");
   if(id=="fmt "){
    if(n<16)throw new InvalidDataException("Invalid WAV format.");
    tag=reader.ReadUInt16();ch=reader.ReadUInt16();rate=reader.ReadInt32();reader.ReadUInt32();align=reader.ReadUInt16();bits=reader.ReadUInt16();
    if(tag==65534){if(n<40)throw new InvalidDataException("Invalid extensible WAV.");stream.Position=start+24;tag=reader.ReadInt32();}
   }else if(id=="data"&&data<0){data=start;size=n;}
   stream.Position=next;
  }
  if(ch<1||ch>2||rate<8000||rate>384000||targetRate<8000||targetRate>384000||data<0||align!=ch*(bits/8)||!((tag==1&&(bits==16||bits==24||bits==32))||(tag==3&&bits==32))||size%align!=0)throw new InvalidDataException("Unsupported WAV: use mono/stereo PCM16/24/32 or float32.");
  int count=checked((int)(size/align));if(count<1||count>rate*30)throw new InvalidDataException("Sample must be 0–30 seconds.");
  stream.Position=data;var source=new float[count*2];
  float Value(){
   float v;if(tag==3)v=reader.ReadSingle();else if(bits==16)v=reader.ReadInt16()/32768f;else if(bits==32)v=(float)(reader.ReadInt32()/2147483648d);else{int x=reader.ReadByte()|(reader.ReadByte()<<8)|(reader.ReadByte()<<16);if((x&0x800000)!=0)x|=unchecked((int)0xff000000);v=x/8388608f;}
   if(!float.IsFinite(v))throw new InvalidDataException("Nonfinite WAV sample.");return Math.Clamp(v,-1f,1f);
  }
  for(int i=0;i<count;i++){source[i*2]=Value();source[i*2+1]=ch==2?Value():source[i*2];}
  if(rate==targetRate)return source;
  int frames=Math.Max(1,(int)Math.Round(count*(double)targetRate/rate));var dest=new float[checked(frames*2)];
  for(int i=0;i<frames;i++){double pos=i*(double)rate/targetRate;int a=Math.Min(count-1,(int)pos),b=Math.Min(count-1,a+1);float f=(float)(pos-a);for(int c=0;c<2;c++)dest[i*2+c]=source[a*2+c]+(source[b*2+c]-source[a*2+c])*f;}
  return dest;
 }
}
