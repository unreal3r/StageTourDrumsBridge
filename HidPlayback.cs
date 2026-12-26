using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading;

internal sealed class HidPlayback : NativeWindow, IDisposable {
 [StructLayout(LayoutKind.Sequential)] struct Registration {public ushort page,usage;public uint flags;public IntPtr target;}
 [StructLayout(LayoutKind.Sequential)] struct Header {public uint type,size;public IntPtr device,param;}
 [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterRawInputDevices(Registration[] devices,uint count,uint size);
 [DllImport("user32.dll",SetLastError=true)] static extern uint GetRawInputData(IntPtr raw,uint command,IntPtr data,ref uint size,uint header);
 [DllImport("winmm.dll")] static extern uint midiOutOpen(out IntPtr h,uint id,UIntPtr cb,UIntPtr instance,uint flags);
 [DllImport("winmm.dll")] static extern uint midiOutShortMsg(IntPtr h,uint msg);
 [DllImport("winmm.dll")] static extern uint midiOutClose(IntPtr h);
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern uint GetRawInputDeviceInfo(IntPtr device,uint command,System.Text.StringBuilder data,ref uint size);
 readonly bool traditional,leftHanded;
 readonly Action<string> remember;
 string identity;
 bool seed;
 readonly Action tone;
 readonly Action<DrumEvent> drums;
 readonly Action<string> status;
 readonly Stopwatch clock=Stopwatch.StartNew();
 readonly TimeSpan cpuStart;
 readonly MidiProfile profile;
 readonly InputDecoder decoder;
 readonly long[] lastStrike=new long[8];
 readonly int retriggerMs;readonly string decoderName;
 long filtered;
 readonly int[] sounding=new int[8];
 readonly long[] off=new long[8];
 readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=5};
 IntPtr device,midi,buffer; uint capacity; bool registered,wasOpen,previousPedal,previousDouble;volatile bool disposed;bool failing;
 long reports,edges,calls,sendTicks,sendMax,dispatchTicks,dispatchMax;
 public string Summary {get;private set;}="";
 public HidPlayback(string output,bool traditional,Action<string> status,Action tone=null,string identity="",Action<string> remember=null,HidOptions options=null,Action<DrumEvent> drums=null){
 options=options??new HidOptions();leftHanded=options.LeftHanded;decoder=new InputDecoder(options.Conservative,options.Adaptive);decoderName=options.Adaptive?"adaptive":options.Conservative?"conservative":"standard";this.retriggerMs=options.RetriggerMs;this.profile=options.Profile.Snapshot();this.identity=identity??"";this.remember=remember;this.tone=tone;this.drums=drums;this.traditional=traditional;this.status=status;wasOpen=traditional;
 using(var proc=Process.GetCurrentProcess())cpuStart=proc.TotalProcessorTime;
 Bridge.HitCount=0;KitActivity.Reset();
 int port=drums==null&&tone==null?Bridge.FindPort(output):-1;if(tone==null&&drums==null&&port<0)throw new Exception("MIDI port unavailable");
 if(tone==null&&drums==null&&midiOutOpen(out midi,(uint)port,UIntPtr.Zero,UIntPtr.Zero,0)!=0)throw new Exception("MIDI open failed");
 try{
 CreateHandle(new CreateParams{Caption="Stage Tour HID playback"});
 var regs=new[]{new Registration{page=1,usage=4,flags=0x2100,target=Handle},new Registration{page=1,usage=5,flags=0x2100,target=Handle},new Registration{page=1,usage=8,flags=0x2100,target=Handle}};
 if(!RegisterRawInputDevices(regs,(uint)regs.Length,(uint)Marshal.SizeOf<Registration>()))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
 registered=true;timer.Tick+=(s,e)=>{try{Expire();}catch(Exception ex){Fail(ex.Message);}};timer.Start();
 status(this.identity.Length==0?"HID: hit red snare to identify kit; release before playing.":"Waiting for remembered kit; strike any pad to wake it.");
 }catch{Dispose();throw;}
 }
 void Send(int note,int velocity){if(tone!=null||drums!=null)return;
 long start=Stopwatch.GetTimestamp();uint rc=midiOutShortMsg(midi,profile.Message(note,velocity));
 long elapsed=Stopwatch.GetTimestamp()-start;calls++;sendTicks+=elapsed;sendMax=Math.Max(sendMax,elapsed);
 if(rc!=0)throw new Exception("MIDI error "+rc);
 }
 void Expire(){long now=Stopwatch.GetTimestamp();for(int i=0;i<8;i++)if(sounding[i]!=0&&now>=off[i]){Send(sounding[i]-1,0);sounding[i]=0;}}
 void Fail(string message){if(failing||disposed)return;failing=true;status("HID stopped: "+message);timer.Stop();Application.ExitThread();}
 string DeviceName(IntPtr h){uint n=0;if(GetRawInputDeviceInfo(h,0x20000007,null,ref n)==uint.MaxValue||n==0||n>32768)return "";var b=new System.Text.StringBuilder((int)n+1);return GetRawInputDeviceInfo(h,0x20000007,b,ref n)==uint.MaxValue?"":b.ToString();}
 void Disconnect(){foreach(int n in sounding)if(n!=0)Send(n-1,0);Array.Clear(sounding,0,8);decoder.Reset();Array.Clear(lastStrike,0,8);device=IntPtr.Zero;seed=false;previousPedal=false;previousDouble=false;KitActivity.Disconnect();status("Kit disconnected; waiting for reconnect.");}
 protected override void WndProc(ref Message m){
 if(!disposed&&!failing){try{if(m.Msg==0x00FF)Read(m.LParam);else if(m.Msg==0x00FE&&m.WParam.ToInt64()==2&&device!=IntPtr.Zero&&m.LParam==device)Disconnect();}catch(Exception ex){Fail(ex.Message);}}
 base.WndProc(ref m);
 }
 void Read(IntPtr raw){
 long start=Stopwatch.GetTimestamp();uint size=0,hs=(uint)Marshal.SizeOf<Header>();
 if(GetRawInputData(raw,0x10000003,IntPtr.Zero,ref size,hs)==uint.MaxValue||size<hs+8||size>1048576)return;
 if(size>capacity){buffer=Marshal.ReAllocHGlobal(buffer,(IntPtr)size);capacity=size;}
 if(GetRawInputData(raw,0x10000003,buffer,ref size,hs)!=size)return;
 var h=Marshal.PtrToStructure<Header>(buffer);if(h.type!=2||(device!=IntPtr.Zero&&h.device!=device))return;
 int length=Marshal.ReadInt32(buffer,(int)hs),count=Marshal.ReadInt32(buffer,(int)hs+4);
 if(length!=5||count<=0||(long)length*count>size-hs-8)return;
 for(int i=0;i<count;i++){
 int p=(int)hs+8+i*length;
 byte a=Marshal.ReadByte(buffer,p),b=Marshal.ReadByte(buffer,p+1),c=Marshal.ReadByte(buffer,p+2),d=Marshal.ReadByte(buffer,p+3),e=Marshal.ReadByte(buffer,p+4);
 if(a!=0||e!=0||(b&~63)!=0||(c&~3)!=0)continue;
 uint bits=(uint)(b|(c<<8));
 if(device==IntPtr.Zero){string name=DeviceName(h.device);bool known=identity.Length>0&&String.Equals(name,identity,StringComparison.OrdinalIgnoreCase);if(!known&&(identity.Length>0||b!=2||c!=2||d!=0))continue;device=h.device;if(!known&&name.Length>0){identity=name;remember?.Invoke(name);}seed=true;KitActivity.Connect(DrumInput.IsOpen(bits,traditional));status("Kit connected — HID playing");if(!known){decoder.Seed(InputDecoder.Snare);wasOpen=traditional;seed=false;continue;}}
 if(seed){seed=false;previousPedal=(bits&256)!=0;previousDouble=tone==null&&KitActivity.DoubleKick;wasOpen=!previousDouble&&DrumInput.IsOpen(bits,traditional);KitActivity.SetPedalQuiet(wasOpen);/* Known device: decode first report, including a wake-up strike. */}
 reports++;Decode(bits,d);
 }
 long elapsed=Stopwatch.GetTimestamp()-start;dispatchTicks+=elapsed;dispatchMax=Math.Max(dispatchMax,elapsed);edges++;
 }
 void Decode(uint bits,byte detail){
 bool physical=(bits&256)!=0,dual=tone==null&&KitActivity.DoubleKick;
 bool changed=dual!=previousDouble;
 bool open=!dual&&DrumInput.IsOpen(bits,traditional);
 if(changed)KitActivity.SetPedalQuiet(open);else if(!dual)KitActivity.PedalState(open);
 if(dual&&!changed&&physical&&!previousPedal){drums?.Invoke(new DrumEvent(DrumPad.Kick,false));Send(profile.Notes[1],0);Send(profile.Notes[1],profile.Velocity);sounding[1]=profile.Notes[1]+1;off[1]=Stopwatch.GetTimestamp()+Stopwatch.Frequency*profile.Duration/1000;Interlocked.Increment(ref Bridge.HitCount);KitActivity.Hit(8);}
 previousPedal=physical;previousDouble=dual;
 if(wasOpen!=open)drums?.Invoke(new DrumEvent(DrumPad.Pedal,open));
 if(wasOpen&&!open){if(sounding[2]!=0){Send(sounding[2]-1,0);sounding[2]=0;}if(!dual){Send(profile.Notes[9],profile.Velocity);Send(profile.Notes[9],0);}}
 wasOpen=open;long now=Stopwatch.GetTimestamp();byte rising=decoder.Step(bits,detail);
 for(int i=0;i<8;i++){
 if((rising&(1<<i))!=0){if(retriggerMs>0&&lastStrike[i]!=0&&now-lastStrike[i]<Stopwatch.Frequency*retriggerMs/1000){filtered++;continue;}lastStrike[i]=now;DrumPad logical=DrumInput.MapPhysical((DrumPad)i,leftHanded);int slot=(int)logical;drums?.Invoke(new DrumEvent(logical,open));if(tone!=null&&i==0)tone();if(sounding[slot]!=0)Send(sounding[slot]-1,0);int note=profile.Notes[DrumInput.NoteIndex(logical,open)];Send(note,profile.Velocity);sounding[slot]=note+1;off[slot]=now+Stopwatch.Frequency*profile.Duration/1000;Interlocked.Increment(ref Bridge.HitCount);KitActivity.Hit(slot);}
 }
 }
 public void Dispose(){
 if(disposed)return;disposed=true;KitActivity.Disconnect();timer.Stop();timer.Dispose();
 if(registered){var regs=new[]{new Registration{page=1,usage=4,flags=1},new Registration{page=1,usage=5,flags=1},new Registration{page=1,usage=8,flags=1}};RegisterRawInputDevices(regs,(uint)regs.Length,(uint)Marshal.SizeOf<Registration>());}
 if(midi!=IntPtr.Zero){foreach(int n in sounding)if(n!=0)midiOutShortMsg(midi,profile.Message(n-1,0));midiOutClose(midi);midi=IntPtr.Zero;}
 if(buffer!=IntPtr.Zero){Marshal.FreeHGlobal(buffer);buffer=IntPtr.Zero;}
 if(Handle!=IntPtr.Zero)DestroyHandle();
 double cpu;using(var proc=Process.GetCurrentProcess())cpu=(proc.TotalProcessorTime-cpuStart).TotalMilliseconds/Math.Max(1,clock.Elapsed.TotalMilliseconds)*100;
 Summary=FormattableString.Invariant($"HID hits: {Bridge.HitCount}; decoder: {decoderName}; reports: {reports}; dispatch avg: {dispatchTicks*1000.0/Stopwatch.Frequency/Math.Max(1,edges):F3} ms; max: {dispatchMax*1000.0/Stopwatch.Frequency:F3} ms; MIDI calls: {calls}; avg: {sendTicks*1000.0/Stopwatch.Frequency/Math.Max(1,calls):F3} ms; max: {sendMax*1000.0/Stopwatch.Frequency:F3} ms; CPU: {cpu:F1}% of one logical core; ambiguous reports: {decoder.AmbiguousReports}; ambiguity-suppressed edges: {decoder.SuppressedEdges}; retrigger-filtered edges: {filtered}; retrigger setting: {retriggerMs} ms");
 }
 public bool IsDisposed=>disposed;
}
