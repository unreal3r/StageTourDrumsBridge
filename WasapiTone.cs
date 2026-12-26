using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Diagnostics;

internal interface ITestTone : IDisposable {
 int Played {get;}
 int Skipped {get;}
 string Details {get;}
 string Diagnostics {get;}
 void Hit();
}

internal sealed partial class WasapiTone : ITestTone {
 [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator {}
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IEnum {
  [PreserveSig] int EnumAudioEndpoints(int flow,uint state,out ICollection devices);
  [PreserveSig] int GetDefaultAudioEndpoint(int flow,int role,out IDevice device);
  [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id,out IDevice device);
 }
 [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface ICollection {
  [PreserveSig] int GetCount(out uint count);
  [PreserveSig] int Item(uint index,out IDevice device);
 }
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IDevice {
  [PreserveSig] int Activate(ref Guid iid,uint clsctx,IntPtr activation,[MarshalAs(UnmanagedType.IUnknown)] out object result);
  [PreserveSig] int OpenPropertyStore(uint access,out IStore store);
  [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
 }
 [StructLayout(LayoutKind.Sequential)] struct Key {public Guid fmtid;public uint pid;}
 [StructLayout(LayoutKind.Explicit,Size=24)] struct Variant {[FieldOffset(0)]public ushort type;[FieldOffset(8)]public IntPtr ptr;}
 [DllImport("ole32.dll")] static extern int PropVariantClear(ref Variant value);
 [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IStore {
  [PreserveSig] int GetCount(out uint count);
  [PreserveSig] int GetAt(uint index,out Key key);
  [PreserveSig] int GetValue(ref Key key,out Variant value);
 }
 // IAudioClient3 includes the inherited vtable slots in exact native order.
 [ComImport,Guid("7ED4EE07-8E67-4CD4-8C1A-2B7A5987AD42"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IClient {
  [PreserveSig] int Initialize(int mode,uint flags,long duration,long periodicity,IntPtr format,IntPtr session);
  [PreserveSig] int GetBufferSize(out uint frames);
  [PreserveSig] int GetStreamLatency(out long latency);
  [PreserveSig] int GetCurrentPadding(out uint frames);
  [PreserveSig] int IsFormatSupported(int mode,IntPtr format,IntPtr closest);
  [PreserveSig] int GetMixFormat(out IntPtr format);
  [PreserveSig] int GetDevicePeriod(out long normal,out long minimum);
  [PreserveSig] int Start();
  [PreserveSig] int Stop();
  [PreserveSig] int Reset();
  [PreserveSig] int SetEventHandle(IntPtr evt);
  [PreserveSig] int GetService(ref Guid iid,[MarshalAs(UnmanagedType.IUnknown)] out object result);
  [PreserveSig] int IsOffloadCapable(int category,[MarshalAs(UnmanagedType.Bool)] out bool capable);
  [PreserveSig] int SetClientProperties(IntPtr properties);
  [PreserveSig] int GetBufferSizeLimits(IntPtr format,[MarshalAs(UnmanagedType.Bool)] bool eventDriven,out long min,out long max);
  [PreserveSig] int GetSharedModeEnginePeriod(IntPtr format,out uint normal,out uint fundamental,out uint min,out uint max);
  [PreserveSig] int GetCurrentSharedModeEnginePeriod(out IntPtr format,out uint frames);
  [PreserveSig] int InitializeSharedAudioStream(uint flags,uint period,IntPtr format,IntPtr session);
 }
 [ComImport,Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IRender {
  [PreserveSig] int GetBuffer(uint frames,out IntPtr data);
  [PreserveSig] int ReleaseBuffer(uint frames,uint flags);
 }
 [ComImport,Guid("CD63314F-3FBA-4A1B-812C-EF96358728E7"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IClock {
  [PreserveSig] int GetFrequency(out ulong frequency);
  [PreserveSig] int GetPosition(out ulong position,out ulong qpcPosition);
  [PreserveSig] int GetCharacteristics(out uint characteristics);
 }
 [DllImport("avrt.dll",CharSet=CharSet.Unicode)] static extern IntPtr AvSetMmThreadCharacteristics(string task,out uint index);
 [DllImport("avrt.dll")] static extern bool AvRevertMmThreadCharacteristics(IntPtr handle);
 internal sealed record Device(string Id,string Name){public override string ToString()=>Name;}
 static void Check(int hr,string action){if(hr<0)throw new Exception(action+" failed (0x"+unchecked((uint)hr).ToString("X8")+").");}
 static void Release(object obj){if(obj!=null&&Marshal.IsComObject(obj))Marshal.ReleaseComObject(obj);}
 internal static Device[] Devices(Action<string> warning=null){
  var list=new List<Device>{new Device(null,"Windows default output")};
  IEnum en=null;ICollection collection=null;
  try{
   en=(IEnum)new Enumerator();Check(en.EnumAudioEndpoints(0,1,out collection),"Enumerate audio");Check(collection.GetCount(out uint count),"Count audio");
   for(uint i=0;i<count;i++){IDevice device=null;IStore store=null;try{
    Check(collection.Item(i,out device),"Get audio device");Check(device.GetId(out string id),"Get endpoint ID");Check(device.OpenPropertyStore(0,out store),"Get properties");
    var key=new Key{fmtid=new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),pid=14};
    Check(store.GetValue(ref key,out Variant v),"Get endpoint name");string name;try{name=v.type==31?Marshal.PtrToStringUni(v.ptr):id;}finally{PropVariantClear(ref v);}
    list.Add(new Device(id,name??id));
   }catch(Exception ex){warning?.Invoke("WASAPI endpoint "+i+": "+ex.Message);}finally{Release(store);Release(device);}}
  }catch(Exception ex){warning?.Invoke("WASAPI enumeration: "+ex.Message);}finally{Release(collection);Release(en);}
  return list.ToArray();
 }
 readonly AutoResetEvent audioEvent=new AutoResetEvent(false);
 readonly ManualResetEvent stopEvent=new ManualResetEvent(false),ready=new ManualResetEvent(false);
 readonly Thread worker;
 readonly string endpoint;readonly int mode,volume,queuePeriods;readonly bool stereo,raw;
 volatile string error;
 int pending,busy,played,skipped,disposed;
 long triggerTicks;
 public string Diagnostics{get;private set;}="Audio diagnostics unavailable until stop.";
 public int Played=>Volatile.Read(ref played);
 public int Skipped=>Volatile.Read(ref skipped);
 public string Details{get;private set;}="";
 internal WasapiTone(string endpoint,int mode,int volume,int queuePeriods=1,bool stereo=false,bool raw=false){
  this.endpoint=endpoint;this.mode=mode;this.volume=volume;this.queuePeriods=queuePeriods;this.stereo=stereo;this.raw=raw;
  worker=new Thread(Run){IsBackground=true,Name="WASAPI test renderer"};worker.SetApartmentState(ApartmentState.MTA);worker.Start();
  if(!ready.WaitOne(8000)){Dispose();throw new Exception("WASAPI initialization timed out.");}
  if(error!=null){string message=error;string detail=Details;Dispose();throw new Exception(message+(detail.Length>0&&!message.Contains(detail)?Environment.NewLine+detail:""));}
 }
 public void Hit(){
  if(error!=null)throw new Exception(error);
  if(Volatile.Read(ref disposed)!=0)return;
  if(Interlocked.CompareExchange(ref busy,1,0)!=0){Interlocked.Increment(ref skipped);return;}
  Interlocked.Exchange(ref triggerTicks,Stopwatch.GetTimestamp());Volatile.Write(ref pending,1);Interlocked.Increment(ref played);
 }
 void Run(){
  IEnum en=null;IDevice device=null;IClient client=null;IRender render=null;IClock audioClock=null;ulong clockFrequency=0;IntPtr format=IntPtr.Zero,mmcss=IntPtr.Zero;bool started=false;
  var callbackGap=new TimingStats();var renderWait=new TimingStats();var submitWait=new TimingStats();var queued=new TimingStats();var clockAge=new TimingStats();
  var session=Stopwatch.StartNew();TimeSpan cpuStart;using(var proc=Process.GetCurrentProcess())cpuStart=proc.TotalProcessorTime;
  long lastCallback=0;uint actualPeriod=0;long emptyPadding=0,shortPadding=0,callbacks=0;uint targetFrames=0;int clockSamples=0;ulong lastPosition=0,lastQpc=0;string extra="";
  try{
   en=(IEnum)new Enumerator();
   if(endpoint==null)Check(en.GetDefaultAudioEndpoint(0,0,out device),"Default endpoint");else Check(en.GetDevice(endpoint,out device),"Selected endpoint");
   Guid iid=typeof(IClient).GUID;Check(device.Activate(ref iid,23,IntPtr.Zero,out object obj),"Activate IAudioClient3");client=(IClient)obj;
   if(mode==4&&raw){
    IntPtr properties=Marshal.AllocHGlobal(16);
    try{Marshal.WriteInt32(properties,0,16);Marshal.WriteInt32(properties,4,0);Marshal.WriteInt32(properties,8,0);Marshal.WriteInt32(properties,12,1);Check(client.SetClientProperties(properties),"Request RAW audio (not supported on every endpoint)");}finally{Marshal.FreeHGlobal(properties);}
   }
   Check(client.GetMixFormat(out format),"Mix format");
   if(mode==4&&stereo){
    int sampleRate=Marshal.ReadInt32(format,4);
    Marshal.FreeCoTaskMem(format);format=IntPtr.Zero;format=Marshal.AllocCoTaskMem(18);
    Marshal.WriteInt16(format,0,3);Marshal.WriteInt16(format,2,2);Marshal.WriteInt32(format,4,sampleRate);Marshal.WriteInt32(format,8,sampleRate*8);Marshal.WriteInt16(format,12,8);Marshal.WriteInt16(format,14,32);Marshal.WriteInt16(format,16,0);
   }
   if(mode==3){
    var probes=new List<string>();
    IntPtr selected=IntPtr.Zero;
    int mixResult=client.IsFormatSupported(1,format,IntPtr.Zero);
    probes.Add("native mix: "+(mixResult==0?"supported":"0x"+unchecked((uint)mixResult).ToString("X8")));
    // Prefer stereo at 48 kHz; probe both WAVEFORMATEX and EXTENSIBLE representations.
    foreach(int hz in new[]{48000,44100,96000}){
     foreach(int precision in new[]{16,24,32,-32,20}){
      foreach(bool extensible in new[]{false,true}){
       if(precision==20&&!extensible)continue; // 24 valid bits in a 32-bit container
       int container=precision==20?32:Math.Abs(precision),valid=precision==20?24:container,subtype=precision<0?3:1;
       IntPtr candidate=Marshal.AllocCoTaskMem(extensible?40:18);
       try{
        for(int i=0;i<(extensible?40:18);i++)Marshal.WriteByte(candidate,i,0);
        Marshal.WriteInt16(candidate,0,unchecked((short)(extensible?0xfffe:subtype)));Marshal.WriteInt16(candidate,2,2);
        Marshal.WriteInt32(candidate,4,hz);Marshal.WriteInt32(candidate,8,hz*2*(container/8));Marshal.WriteInt16(candidate,12,(short)(2*(container/8)));Marshal.WriteInt16(candidate,14,(short)container);
        if(extensible){Marshal.WriteInt16(candidate,16,22);Marshal.WriteInt16(candidate,18,(short)valid);Marshal.WriteInt32(candidate,20,3);byte[] guid=new Guid(subtype==3?"00000003-0000-0010-8000-00AA00389B71":"00000001-0000-0010-8000-00AA00389B71").ToByteArray();Marshal.Copy(guid,0,IntPtr.Add(candidate,24),16);}
        int result=client.IsFormatSupported(1,candidate,IntPtr.Zero);
        string label=hz+" Hz stereo "+valid+(valid!=container?"/"+container:"")+(subtype==3?" float":" PCM")+(extensible?" extensible":" basic");
        probes.Add(label+": "+(result==0?"supported":"0x"+unchecked((uint)result).ToString("X8")));
        if(result==0&&selected==IntPtr.Zero){selected=candidate;candidate=IntPtr.Zero;}
       }finally{if(candidate!=IntPtr.Zero)Marshal.FreeCoTaskMem(candidate);}
      }
     }
    }
    Details="Exclusive format probes: "+string.Join("; ",probes);
    if(selected!=IntPtr.Zero){Marshal.FreeCoTaskMem(format);format=selected;}
    else if(mixResult!=0)throw new Exception("No tested exclusive audio format supported. "+Details);
   }
   int channels=Marshal.ReadInt16(format,2),rate=Marshal.ReadInt32(format,4),align=Marshal.ReadInt16(format,12),bits=Marshal.ReadInt16(format,14);
   int tag=(ushort)Marshal.ReadInt16(format);if(tag==0xfffe){tag=Marshal.ReadInt32(format,24);}
   if(channels<1||channels>32||rate<8000||rate>384000||align!=channels*(bits/8)||!((tag==3&&bits==32)||(tag==1&&(bits==16||bits==24||bits==32))))throw new Exception("Unsupported endpoint mix format.");
   const uint flags=0x00040000; // EVENTCALLBACK
   Check(client.GetDevicePeriod(out long normal,out long minimum),"Get device period");
   uint period=0;
   if(mode==4&&stereo){Check(client.Initialize(0,flags|0x80000000u|0x08000000u,0,0,format,IntPtr.Zero),"Initialize stereo shared with format conversion");}
   else if(mode==2||mode==4){Check(client.GetSharedModeEnginePeriod(format,out uint standard,out uint fundamental,out uint min,out uint max),"Get shared periods");period=min;Check(client.InitializeSharedAudioStream(flags,period,format,IntPtr.Zero),"Initialize low-latency shared");}
   else if(mode==3){
    Check(client.IsFormatSupported(1,format,IntPtr.Zero),"Exclusive format support");
    int hr=client.Initialize(1,flags,minimum,minimum,format,IntPtr.Zero);
    if(unchecked((uint)hr)==0x88890019){Check(client.GetBufferSize(out uint aligned),"Aligned buffer");Release(client);client=null;Check(device.Activate(ref iid,23,IntPtr.Zero,out obj),"Reactivate client");client=(IClient)obj;long duration=(long)Math.Round(aligned*10000000.0/rate);hr=client.Initialize(1,flags,duration,duration,format,IntPtr.Zero);}
    Check(hr,"Initialize exclusive");
   }else Check(client.Initialize(0,flags,0,0,format,IntPtr.Zero),"Initialize shared");
   Check(client.GetBufferSize(out uint bufferFrames),"Get buffer size");
   Check(client.SetEventHandle(audioEvent.SafeWaitHandle.DangerousGetHandle()),"Set audio event");
   iid=typeof(IRender).GUID;Check(client.GetService(ref iid,out obj),"Get render client");render=(IRender)obj;
   Check(client.GetStreamLatency(out long latency),"Get reported stream latency");
   Details+=(Details.Length==0?"":Environment.NewLine)+FormattableString.Invariant($"WASAPI {(mode==3?"exclusive":mode==4?"optimised shared":mode==2?"low-latency shared":"shared")}; {rate} Hz, {channels} channels, {bits} bit; buffer {bufferFrames} frames ({bufferFrames*1000.0/rate:F2} ms); requested engine period {(period==0?"default/device":(period*1000.0/rate).ToString("F2")+" ms")}; reported stream latency {latency/10000.0:F2} ms");
   if(mode!=3){IntPtr activeFormat=IntPtr.Zero;try{int hr=client.GetCurrentSharedModeEnginePeriod(out activeFormat,out actualPeriod);if(hr<0)extra+="; actual period unavailable (0x"+unchecked((uint)hr).ToString("X8")+")";else{int activeRate=activeFormat==IntPtr.Zero?rate:Marshal.ReadInt32(activeFormat,4);extra+=FormattableString.Invariant($"; actual engine period {actualPeriod} frames ({actualPeriod*1000.0/activeRate:F3} ms)");}}finally{if(activeFormat!=IntPtr.Zero)Marshal.FreeCoTaskMem(activeFormat);}}
   else extra+="; exclusive buffer period (nominal): "+(bufferFrames*1000.0/rate).ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+" ms";
   iid=typeof(IClock).GUID;if(client.GetService(ref iid,out obj)>=0){audioClock=(IClock)obj;if(audioClock.GetFrequency(out clockFrequency)<0)clockFrequency=0;}
   extra+=FormattableString.Invariant($"; device default/minimum period {normal/10000.0:F3}/{minimum/10000.0:F3} ms; audio clock frequency {clockFrequency} units/s");Details+=extra;
   uint schedulingFrames=actualPeriod!=0?actualPeriod:(uint)Math.Max(1,Math.Round(rate*normal/10000000.0));
   targetFrames=mode==4?Math.Min(bufferFrames,(uint)Math.Min(uint.MaxValue,(ulong)schedulingFrames*(uint)Math.Clamp(queuePeriods,1,4))):bufferFrames;
   if(mode==4)Details+=FormattableString.Invariant($"; RAW requested {raw}; stereo conversion {stereo}; target queue {targetFrames} frames ({targetFrames*1000.0/rate:F3} ms), {queuePeriods} period(s)");
   int length=(int)Math.Round(rate*0.04);byte[] tone=new byte[length*align];byte[] block=new byte[checked((int)bufferFrames*align)];
   for(int i=0;i<length;i++){
    double env=Math.Min(1,Math.Min(i/(rate*0.0005),(length-1-i)/(rate*0.005)));
    double v=Math.Sin(2*Math.PI*2400*i/rate)*env*Math.Clamp(volume,1,50)/100.0;
    for(int c=0;c<channels;c++){int p=i*align+c*(bits/8);if(tag==3){int x=BitConverter.SingleToInt32Bits((float)v);for(int b=0;b<4;b++)tone[p+b]=(byte)(x>>(8*b));}else{long x=(long)(v*(bits==16?32767:bits==24?8388607:2147483647));for(int b=0;b<bits/8;b++)tone[p+b]=(byte)(x>>(8*b));}}
   }
   Check(render.GetBuffer(targetFrames,out IntPtr ptr),"Prime buffer");Check(render.ReleaseBuffer(targetFrames,2),"Prime silence");
   mmcss=AvSetMmThreadCharacteristics("Pro Audio",out _);
   Check(client.Start(),"Start audio");started=true;ready.Set();
   int cursor=length;
   WaitHandle[] handles={stopEvent,audioEvent};
   while(true){
    int signaled=WaitHandle.WaitAny(handles,2000);if(signaled==0)break;if(signaled==WaitHandle.WaitTimeout)throw new Exception("WASAPI render event timed out.");
    long callback=Stopwatch.GetTimestamp();if(lastCallback!=0)callbackGap.Add(TimingStats.Ms(callback-lastCallback));lastCallback=callback;
    uint frames=bufferFrames,padding=0;
    if(mode!=3){Check(client.GetCurrentPadding(out padding),"Get padding");frames=bufferFrames-padding;if(mode==4){callbacks++;if(padding==0)emptyPadding++;if(padding<schedulingFrames)shortPadding++;frames=padding>=targetFrames?0:Math.Min(frames,targetFrames-padding);}}
    if(frames==0)continue;
    bool onset=Interlocked.Exchange(ref pending,0)!=0;long trigger=0;if(onset){cursor=0;trigger=Interlocked.Read(ref triggerTicks);renderWait.Add(TimingStats.Ms(Stopwatch.GetTimestamp()-trigger));if(mode!=3)queued.Add(padding*1000.0/rate);if(audioClock!=null&&clockFrequency!=0&&audioClock.GetPosition(out ulong pos,out ulong qpc)>=0){clockSamples++;lastPosition=pos;lastQpc=qpc;double age=TimingStats.Ms(Stopwatch.GetTimestamp())-qpc/10000.0;clockAge.Add(age);}}
    Check(render.GetBuffer(frames,out ptr),"Get render buffer");
    if(cursor>=length)Check(render.ReleaseBuffer(frames,2),"Render silence");
    else{
     int take=Math.Min((int)frames,length-cursor);Array.Clear(block,0,(int)frames*align);Buffer.BlockCopy(tone,cursor*align,block,0,take*align);Marshal.Copy(block,0,ptr,(int)frames*align);Check(render.ReleaseBuffer(frames,0),"Render tone");if(onset)submitWait.Add(TimingStats.Ms(Stopwatch.GetTimestamp()-trigger));cursor+=take;
     if(cursor>=length)Volatile.Write(ref busy,0);
    }
   }
  }catch(Exception ex){error=ex.Message;}
  finally{
   if(started&&client!=null){client.Stop();client.Reset();}
   if(mmcss!=IntPtr.Zero)AvRevertMmThreadCharacteristics(mmcss);
   if(format!=IntPtr.Zero)Marshal.FreeCoTaskMem(format);
   Release(audioClock);Release(render);Release(client);Release(device);Release(en);
   double cpu;using(var proc=Process.GetCurrentProcess())cpu=(proc.TotalProcessorTime-cpuStart).TotalMilliseconds/Math.Max(1,session.Elapsed.TotalMilliseconds)*100;
   Diagnostics=string.Join(Environment.NewLine,new[]{Details,callbackGap.Report("Render event interval"),renderWait.Report("Trigger to render selection"),submitWait.Report("Trigger to first tone submission"),queued.Report("Shared padding before tone (exclusive n/a)"),clockAge.Report("Audio clock QPC sample age"),FormattableString.Invariant($"Clock samples {clockSamples}; last position {lastPosition} units; last QPC {lastQpc} (100 ns); process CPU {cpu:F1}% of one logical core"),FormattableString.Invariant($"Optimised queue observations: callbacks {callbacks}; empty padding {emptyPadding}; padding below one period {shortPadding} (risk indicators, not confirmed underruns)"),"Render error: "+(error??"none")});ready.Set();
  }
 }
 public void Dispose(){
  if(Interlocked.Exchange(ref disposed,1)!=0)return;
  stopEvent.Set();if(worker.Join(3000)){audioEvent.Dispose();stopEvent.Dispose();ready.Dispose();}
 }
}
