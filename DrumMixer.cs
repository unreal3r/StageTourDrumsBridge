using System;
using System.Collections.Concurrent;

// Platform-neutral, bounded polyphonic sample mixer. One render consumer, multiple input producers.
internal sealed class DrumMixer {
 readonly float[][] samples=new float[10][];
 readonly ConcurrentQueue<DrumEvent> queue=new ConcurrentQueue<DrumEvent>();
 readonly Voice[] voices=new Voice[64];
 readonly int rate;
 int pending,volume, dropped,stolen;
 internal int Dropped=>System.Threading.Volatile.Read(ref dropped);
 internal int Stolen=>System.Threading.Volatile.Read(ref stolen);
 struct Voice {internal int Sample,Position,Fade;internal bool Active;internal float[] Data;}
 internal DrumMixer(int rate,int volume,float[][] recorded=null){
  this.rate=rate;Volume=volume;
  for(int i=0;i<10;i++){if(recorded!=null){samples[i]=recorded[i];continue;}var mono=Generate(i,rate);var stereo=new float[mono.Length*2];for(int j=0;j<mono.Length;j++)stereo[j*2]=stereo[j*2+1]=mono[j];samples[i]=stereo;}
 }
 internal void ReplaceSample(int index,float[] stereo){if(index<0||index>=samples.Length||stereo==null||stereo.Length<2||stereo.Length%2!=0)throw new ArgumentException("Invalid stereo sample.");System.Threading.Volatile.Write(ref samples[index],stereo);}
 internal int Volume{get=>System.Threading.Volatile.Read(ref volume);set=>System.Threading.Volatile.Write(ref volume,Math.Clamp(value,0,100));}
 internal void Hit(DrumEvent e){
  if(System.Threading.Interlocked.Increment(ref pending)>256){System.Threading.Interlocked.Decrement(ref pending);System.Threading.Interlocked.Increment(ref dropped);return;}
  queue.Enqueue(e);
 }
 internal bool Render(float[] destination,int frames){
  while(queue.TryDequeue(out var e)){
   System.Threading.Interlocked.Decrement(ref pending);
   if(e.Pad==DrumPad.Pedal&&e.HiHatOpen)continue;
   int index=DrumInput.NoteIndex(e.Pad,e.HiHatOpen);
   if(index==2||index==9)for(int i=0;i<voices.Length;i++)if(voices[i].Active&&voices[i].Sample==8&&voices[i].Fade==0)voices[i].Fade=Math.Max(1,rate/200);
   int slot=-1;for(int i=0;i<voices.Length;i++)if(!voices[i].Active){slot=i;break;}
   if(slot<0){slot=0;for(int i=1;i<voices.Length;i++)if(voices[i].Position>voices[slot].Position)slot=i;System.Threading.Interlocked.Increment(ref stolen);}
   voices[slot]=new Voice{Active=true,Sample=index,Data=System.Threading.Volatile.Read(ref samples[index])};
  }
  Array.Clear(destination,0,frames*2);
  bool active=false;float gain=Volume/100f;
  for(int j=0;j<voices.Length;j++){
   ref var v=ref voices[j];if(!v.Active)continue;active=true;var sample=v.Data;
   for(int i=0;i<frames;i++){
    if(v.Position>=sample.Length/2){v.Active=false;v.Data=null;break;}
    float f=v.Fade>0?v.Fade/(float)Math.Max(1,rate/200):1;
    destination[i*2]+=sample[v.Position*2]*f;destination[i*2+1]+=sample[v.Position*2+1]*f;v.Position++;
    if(v.Fade>0&&--v.Fade==0){v.Active=false;v.Data=null;break;}
   }
  }
  for(int i=0;i<frames*2;i++)destination[i]=Math.Clamp(destination[i]*gain,-1f,1f);
  return active;
 }
 static float[] Generate(int index,int rate){
  double[] lengths={.23,.32,.075,.95,.8,.32,.39,.46,.65,.065};
  var a=new float[(int)(rate*lengths[index])];var random=new Random(8671+index);
  double phase=0,low=0,prev=0;
  for(int i=0;i<a.Length;i++){
   double t=i/(double)rate,noise=random.NextDouble()*2-1;
   low+=.12*(noise-low);double high=noise-low;
   double v;
   if(index==1){phase+=2*Math.PI*(48+105*Math.Exp(-t*48))/rate;v=.8*Math.Sin(phase)*Math.Exp(-t*14)+.13*high*Math.Exp(-t*150);}
   else if(index==0){phase+=2*Math.PI*(165+50*Math.Exp(-t*70))/rate;v=.34*Math.Sin(phase)*Math.Exp(-t*30)+.55*high*Math.Exp(-t*19);}
   else if(index>=5&&index<=7){double hz=index==5?150:index==6?112:78;phase+=2*Math.PI*(hz+hz*.65*Math.Exp(-t*36))/rate;v=.67*(Math.Sin(phase)+.17*Math.Sin(phase*1.52))*Math.Exp(-t*11)+.13*high*Math.Exp(-t*55);}
   else {double decay=index==2?62:index==9?85:index==3?5:index==4?6:8;double metal=0;foreach(double hz in new[]{1733d,2399d,3719d,5197d,6911d})metal+=Math.Sin(2*Math.PI*hz*t);v=(.36*high+.07*metal+(index==4?.12*Math.Sin(2*Math.PI*2800*t)*Math.Exp(-t*24):0))*Math.Exp(-t*decay);}
   double envelope=Math.Min(1,Math.Min(i/(rate*.0005),(a.Length-1-i)/(rate*.004)));a[i]=(float)(v*envelope);prev=noise;
  }
  return a;
 }
}
