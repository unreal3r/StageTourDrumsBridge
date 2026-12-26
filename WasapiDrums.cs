using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Diagnostics;

internal sealed partial class WasapiTone {
 internal sealed class DrumRenderer:IDisposable {
  readonly AutoResetEvent audio=new AutoResetEvent(false);
  readonly ManualResetEvent stop=new ManualResetEvent(false),ready=new ManualResetEvent(false);
  readonly Thread worker;
  readonly string endpoint;readonly bool lowLatency;
  readonly int volume;readonly bool acoustic;readonly SoundPreset preset;
  volatile DrumMixer mixer;
  volatile string error;
  int disposed,sampleRate;
  long callbacks;
  internal string Error=>error;
  internal string Details{get;private set;}="";
  internal string Summary=>Details+FormattableString.Invariant($"; callbacks {Interlocked.Read(ref callbacks)}; dropped events {mixer?.Dropped??0}; stolen voices {mixer?.Stolen??0}; error {error??"none"}");
  internal DrumRenderer(string endpoint,int volume,bool lowLatency,bool acoustic=false,SoundPreset preset=null){
   this.endpoint=endpoint;this.volume=volume;this.lowLatency=lowLatency;this.acoustic=acoustic;this.preset=preset?.Copy();
   worker=new Thread(Run){IsBackground=true,Name="WASAPI drum renderer"};worker.SetApartmentState(ApartmentState.MTA);worker.Start();
   if(!ready.WaitOne(8000)){Dispose();throw new InvalidOperationException("Drum audio initialization timed out.");}
   if(error!=null){string message=error;Dispose();throw new InvalidOperationException(message);}
  }
  internal int SampleRate=>Volatile.Read(ref sampleRate);
  internal void ReplaceSample(int index,float[] data){if(Volatile.Read(ref disposed)!=0||error!=null)throw new InvalidOperationException(error??"Audio renderer stopped.");var target=mixer??throw new InvalidOperationException("Audio renderer is not ready.");target.ReplaceSample(index,data);}
  internal void SetVolume(int value){if(mixer!=null)mixer.Volume=value;}
  internal void Hit(DrumEvent e){if(error!=null)throw new InvalidOperationException(error);if(Volatile.Read(ref disposed)==0)mixer?.Hit(e);}
  void Run(){
   IEnum en=null;IDevice device=null;IClient client=null;IRender render=null;IntPtr format=IntPtr.Zero,mmcss=IntPtr.Zero;bool started=false;
   try{
    en=(IEnum)new Enumerator();
    if(endpoint==null)Check(en.GetDefaultAudioEndpoint(0,0,out device),"Default audio");else Check(en.GetDevice(endpoint,out device),"Selected audio");
    Guid iid=typeof(IClient).GUID;Check(device.Activate(ref iid,23,IntPtr.Zero,out object obj),"Activate audio client");client=(IClient)obj;
    Check(client.GetMixFormat(out format),"Mix format");
    int channels=Marshal.ReadInt16(format,2),rate=Marshal.ReadInt32(format,4),align=Marshal.ReadInt16(format,12),bits=Marshal.ReadInt16(format,14);
    int tag=(ushort)Marshal.ReadInt16(format);if(tag==0xfffe)tag=Marshal.ReadInt32(format,24);
    if(channels<1||channels>32||rate<8000||rate>384000||align!=channels*(bits/8)||!((tag==3&&bits==32)||(tag==1&&(bits==16||bits==24||bits==32))))throw new InvalidOperationException("Unsupported audio mix format.");
    const uint flags=0x40000;uint period=0;bool low=false;string fallback="";
    if(lowLatency){
     int hr=client.GetSharedModeEnginePeriod(format,out _,out _,out uint min,out _);
     if(hr>=0){period=min;hr=client.InitializeSharedAudioStream(flags,period,format,IntPtr.Zero);}
     if(hr>=0)low=true;
     else{fallback="; low-latency unavailable (0x"+unchecked((uint)hr).ToString("X8")+")";Release(client);client=null;Check(device.Activate(ref iid,23,IntPtr.Zero,out obj),"Reactivate shared audio client");client=(IClient)obj;}
    }
    if(!low)Check(client.Initialize(0,flags,0,0,format,IntPtr.Zero),"Initialize shared audio");
    Check(client.GetBufferSize(out uint capacity),"Buffer size");Check(client.SetEventHandle(audio.SafeWaitHandle.DangerousGetHandle()),"Set audio event");
    iid=typeof(IRender).GUID;Check(client.GetService(ref iid,out obj),"Render service");render=(IRender)obj;
    IntPtr active=IntPtr.Zero;uint actual=0;try{client.GetCurrentSharedModeEnginePeriod(out active,out actual);}finally{if(active!=IntPtr.Zero)Marshal.FreeCoTaskMem(active);}
    Details=FormattableString.Invariant($"Drum audio: {(low?"low-latency shared":"shared")}; {rate} Hz, {channels} channels, {bits} bit; buffer {capacity*1000.0/rate:F2} ms; engine period {(actual==0?"unknown":(actual*1000.0/rate).ToString("F2")+" ms")}")+fallback;
    var mix=new DrumMixer(rate,volume,preset!=null?preset.Bank(rate):acoustic?SoundPack.Load(rate):null);mixer=mix;Volatile.Write(ref sampleRate,rate);Details+=preset!=null?"; "+preset.Name:acoustic?"; Big Rusty acoustic samples":"; generated test sounds";var stereo=new float[checked((int)capacity*2)];var block=new byte[checked((int)capacity*align)];
    Check(render.GetBuffer(capacity,out IntPtr ptr),"Prime buffer");Check(render.ReleaseBuffer(capacity,2),"Prime silence");
    mmcss=AvSetMmThreadCharacteristics("Pro Audio",out _);Check(client.Start(),"Start audio");started=true;ready.Set();
    WaitHandle[] handles={stop,audio};
    while(true){
     int signaled=WaitHandle.WaitAny(handles,2000);if(signaled==0)break;if(signaled==WaitHandle.WaitTimeout)throw new InvalidOperationException("Audio render timed out.");
     Interlocked.Increment(ref callbacks);Check(client.GetCurrentPadding(out uint padding),"Get padding");if(padding>=capacity)continue;uint frames=capacity-padding;
     bool sound=mix.Render(stereo,(int)frames);Check(render.GetBuffer(frames,out ptr),"Get render buffer");
     if(!sound){Check(render.ReleaseBuffer(frames,2),"Render silence");continue;}
     int bytes=bits/8;Array.Clear(block,0,(int)frames*align);
     for(int i=0;i<(int)frames;i++){
      for(int ch=0;ch<Math.Min(2,channels);ch++){float value=channels==1?(stereo[i*2]+stereo[i*2+1])*.5f:stereo[i*2+ch];int raw=tag==3?BitConverter.SingleToInt32Bits(value):(int)(value*(bits==16?32767d:bits==24?8388607d:2147483647d));int p=i*align+ch*bytes;for(int b=0;b<bytes;b++)block[p+b]=(byte)(raw>>(8*b));}
     }
     Marshal.Copy(block,0,ptr,(int)frames*align);Check(render.ReleaseBuffer(frames,0),"Render drums");
    }
   }catch(Exception ex){error=ex.Message;}
   finally{if(started&&client!=null){client.Stop();client.Reset();}if(mmcss!=IntPtr.Zero)AvRevertMmThreadCharacteristics(mmcss);if(format!=IntPtr.Zero)Marshal.FreeCoTaskMem(format);Release(render);Release(client);Release(device);Release(en);ready.Set();}
  }
  public void Dispose(){if(Interlocked.Exchange(ref disposed,1)!=0)return;stop.Set();if(worker.Join(3000)){audio.Dispose();stop.Dispose();ready.Dispose();}}
 }
}
