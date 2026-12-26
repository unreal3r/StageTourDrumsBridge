using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
public static class Bridge {
 public const string Version="0.18.10";
 public static volatile bool StopRequested;
 public static long HitCount;
 public static bool BoostPriority;
 static long midiCalls,midiTicks,midiMax;
 static readonly long[] midiHistogram=new long[2001];
 public static string Summary="";
 public static string Error="";
 public static uint ReadButtons(uint id){Joy j;return Read(id,out j)?j.buttons:0;}
 public static string RawState(uint id){Joy j;if(!Read(id,out j))return "Disconnected";return String.Format("buttons=0x{0:X8} axes={1},{2},{3},{4},{5},{6} pov={7}",j.buttons,j.x,j.y,j.z,j.r,j.u,j.v,j.pov);}
 public static uint[] Devices(){var ids=new System.Collections.Generic.List<uint>();for(uint i=0;i<joyGetNumDevs();i++){Joy j;if(Read(i,out j))ids.Add(i);}return ids.ToArray();}
 public static int FindPort(string name){for(uint i=0;i<midiOutGetNumDevs();i++){MidiCaps c;if(midiOutGetDevCaps((UIntPtr)i,out c,(uint)Marshal.SizeOf(typeof(MidiCaps)))==0&&c.name==name)return (int)i;}return -1;}
 public static Thread Start(uint id,string output,bool traditional,bool fast,Action tone=null){return Start(id,output,traditional,fast,tone,MidiProfile.Default());}
 internal static Thread Start(uint id,string output,bool traditional,bool fast,Action tone,MidiProfile profile){StopRequested=false;HitCount=0;Summary="";Error="";Thread t=new Thread(delegate(){try{if(BoostPriority)Thread.CurrentThread.Priority=ThreadPriority.AboveNormal;Play(id,output,traditional,fast,false,tone,profile);}catch(Exception ex){Error=ex.Message;}});t.IsBackground=true;t.Start();return t;}
 public static void Stop(){StopRequested=true;}

 [StructLayout(LayoutKind.Sequential)] public struct Joy { public uint size, flags,x,y,z,r,u,v,buttons,number,pov,a,b; }
 [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)] public struct MidiCaps { public ushort mid,pid; public uint version; [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string name; public ushort technology,voices,notes,channelMask; public uint support; }
 [DllImport("winmm.dll")] static extern uint joyGetNumDevs();
 [DllImport("winmm.dll")] static extern uint joyGetPosEx(uint id,ref Joy j);
 [DllImport("winmm.dll")] static extern uint midiOutGetNumDevs();
 [DllImport("winmm.dll",CharSet=CharSet.Unicode)] static extern uint midiOutGetDevCaps(UIntPtr id,out MidiCaps c,uint size);
 [DllImport("winmm.dll")] static extern uint midiOutOpen(out IntPtr h,uint id,UIntPtr cb,UIntPtr instance,uint flags);
 [DllImport("winmm.dll")] static extern uint midiOutShortMsg(IntPtr h,uint msg);
 [DllImport("winmm.dll")] static extern uint midiOutClose(IntPtr h);
 [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
 [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);
 static bool Read(uint id,out Joy j){j=new Joy();j.size=(uint)Marshal.SizeOf(typeof(Joy));j.flags=255;return joyGetPosEx(id,ref j)==0;}
 static bool Down(uint bits,int button){return (bits & (1u<<(button-1)))!=0;}
 static void Send(IntPtr h,int note,int velocity,MidiProfile profile){if(h==IntPtr.Zero)return;long start=Stopwatch.GetTimestamp();uint rc=midiOutShortMsg(h,profile.Message(note,velocity));long elapsed=Stopwatch.GetTimestamp()-start;midiCalls++;midiTicks+=elapsed;if(elapsed>midiMax)midiMax=elapsed;midiHistogram[Bin(elapsed*1000.0/Stopwatch.Frequency)]++;if(rc!=0)throw new Exception("MIDI error "+rc);}
 static int Bin(double ms){return (int)Math.Min(2000,Math.Max(0,Math.Ceiling(ms*100)));}
 static string Percentile(long[] bins,long count,double fraction){if(count==0)return "n/a";long limit=(long)Math.Ceiling(count*fraction),sum=0;for(int i=0;i<bins.Length;i++){sum+=bins[i];if(sum>=limit)return i==2000?">=19.99 ms":(i/100.0).ToString("F2")+" ms";}return "n/a";}
 public static void Play(uint id,string output,bool traditional,bool fast,bool console,Action tone=null){Play(id,output,traditional,fast,console,tone,MidiProfile.Default());}
 internal static void Play(uint id,string output,bool traditional,bool fast,bool console,Action tone,MidiProfile profile){
 profile=profile.Snapshot();
 KitActivity.Reset();
 int port=FindPort(output);
 if(tone==null&&port<0)throw new Exception("MIDI port unavailable: "+output);
 IntPtr h=IntPtr.Zero;
 if(tone==null&&midiOutOpen(out h,(uint)port,UIntPtr.Zero,UIntPtr.Zero,0)!=0)throw new Exception("MIDI open failed");
 bool diagnostic=false;
 midiCalls=midiTicks=midiMax=0;Array.Clear(midiHistogram,0,midiHistogram.Length);
 long[] gapHistogram=new long[2001];long[] readHistogram=new long[2001];long readTicks=0,readMax=0;
 TimeSpan cpuStart;using(var proc=Process.GetCurrentProcess())cpuStart=proc.TotalProcessorTime;
 int[] notes=profile.Notes;
 int[] sentNotes=new int[8];
 bool[] active=new bool[8];
 bool wasOpen=false;
 long hits=0,polls=0;
 double lastPoll=0,maxGap=0,sumGap=0; long overTwo=0; double nextPoll=0;
 bool[] held=new bool[8];bool[] sounding=new bool[8];double[] off=new double[8]; 
 int[] colors={4,3,1}; 
 bool timer=timeBeginPeriod(1)==0;var clock=Stopwatch.StartNew();
 uint previous=0;string prior="";
 try{
 Joy initial;if(!Read(id,out initial))throw new Exception("Device unavailable");
 previous=initial.buttons;
 held[0]=Down(previous,2);held[1]=Down(previous,5);
 for(int k=0;k<3;k++){held[2+k]=Down(previous,colors[k])&&Down(previous,6);held[5+k]=Down(previous,colors[k])&&Down(previous,10);}
 wasOpen=Down(previous,9)!=traditional;KitActivity.Connect(wasOpen);
 Console.WriteLine("Ready. Esc stops. Release all pads before playing. Live hit logging disabled in MIDI mode.");
 lastPoll=clock.Elapsed.TotalMilliseconds;nextPoll=lastPoll;
 while(true){
 if(StopRequested||(console&&Console.KeyAvailable&&Console.ReadKey(true).Key==ConsoleKey.Escape))break;
 long readStart=Stopwatch.GetTimestamp();Joy j;if(!Read(id,out j))throw new Exception("Joystick disconnected");long readElapsed=Stopwatch.GetTimestamp()-readStart;
 double now=clock.Elapsed.TotalMilliseconds;
 if(diagnostic){
 string state=String.Format("buttons=0x{0:X8} axes={1},{2},{3},{4},{5},{6} pov={7}",j.buttons,j.x,j.y,j.z,j.r,j.u,j.v,j.pov);
 if(state!=prior){Console.WriteLine("{0:F2} {1}",now,state);prior=state;}
 }else{
 double gap=now-lastPoll;lastPoll=now;polls++;sumGap+=gap;if(gap>maxGap)maxGap=gap;if(gap>2.0)overTwo++;gapHistogram[Bin(gap)]++;readTicks+=readElapsed;if(readElapsed>readMax)readMax=readElapsed;readHistogram[Bin(readElapsed*1000.0/Stopwatch.Frequency)]++;
 bool open=Down(j.buttons,9)!=traditional;KitActivity.PedalState(open);
 if(wasOpen&&!open){
 if(sounding[2]){Send(h,sentNotes[2],0,profile);sounding[2]=false;}
 Send(h,profile.Notes[9],profile.Velocity,profile);Send(h,profile.Notes[9],0,profile);
 }
 wasOpen=open;
 active[0]=Down(j.buttons,2);active[1]=Down(j.buttons,5);
 for(int k=0;k<3;k++){active[2+k]=Down(j.buttons,colors[k])&&Down(j.buttons,6);active[5+k]=Down(j.buttons,colors[k])&&Down(j.buttons,10);}
 for(int k=0;k<8;k++){
 if(sounding[k]&&now>=off[k]){Send(h,sentNotes[k],0,profile);sounding[k]=false;}
 if(active[k]&&!held[k]){if(tone!=null&&k==0)tone();if(sounding[k])Send(h,sentNotes[k],0,profile);sentNotes[k]=notes[DrumInput.NoteIndex((DrumPad)k,open)];Send(h,sentNotes[k],profile.Velocity,profile);sounding[k]=true;off[k]=now+profile.Duration;hits++;Interlocked.Increment(ref HitCount);KitActivity.Hit(k);}
 held[k]=active[k];
 }
 }
 previous=j.buttons;
 if(fast&&!diagnostic){
 nextPoll+=1.0;
 double current=clock.Elapsed.TotalMilliseconds;
 if(nextPoll<current)nextPoll=current;
 while(clock.Elapsed.TotalMilliseconds<nextPoll)Thread.SpinWait(32);
 }else Thread.Sleep(1);
 }
 }finally{KitActivity.Disconnect();if(h!=IntPtr.Zero){for(int k=0;k<8;k++)if(sounding[k])midiOutShortMsg(h,profile.Message(sentNotes[k],0));midiOutClose(h);}if(timer)timeEndPeriod(1);if(polls>0)Summary=String.Format("Hits: {0}; average {1:F3} ms; max {2:F3} ms; {3:F1} Hz; gaps over 2 ms: {4:F2}%",hits,sumGap/polls,maxGap,1000.0*polls/sumGap,100.0*overTwo/polls);if(polls>0){double cpu;using(var proc=Process.GetCurrentProcess())cpu=(proc.TotalProcessorTime-cpuStart).TotalMilliseconds/Math.Max(1,clock.Elapsed.TotalMilliseconds)*100;
 Summary+=String.Format("\nPoll p50: {0}; p99: {1}\nJoystick read avg: {2:F3} ms; p99: {3}; max: {4:F3} ms\nMIDI calls: {5}; avg: {6:F3} ms; p99: {7}; max: {8:F3} ms\nProcess CPU: {9:F1}% of one logical core (approx.)",Percentile(gapHistogram,polls,0.5),Percentile(gapHistogram,polls,0.99),readTicks*1000.0/Stopwatch.Frequency/polls,Percentile(readHistogram,polls,0.99),readMax*1000.0/Stopwatch.Frequency,midiCalls,midiTicks*1000.0/Stopwatch.Frequency/Math.Max(1,midiCalls),Percentile(midiHistogram,midiCalls,0.99),midiMax*1000.0/Stopwatch.Frequency,cpu);}
 if(console)Console.WriteLine(Summary);}
 }
 public static void Run(){
 Console.WriteLine("Stage Tour Drums Bridge v"+Version+" console");
 foreach(uint i in Devices())Console.WriteLine("Joystick "+i);
 Console.WriteLine("Physical joystick ID:");uint id;if(!UInt32.TryParse(Console.ReadLine(),out id))throw new Exception("Invalid ID");
 Console.WriteLine("D = diagnostics, Enter = play");if(String.Equals(Console.ReadLine(),"D",StringComparison.OrdinalIgnoreCase)){string prev="";while(!(Console.KeyAvailable&&Console.ReadKey(true).Key==ConsoleKey.Escape)){string state=RawState(id);if(state!=prev){Console.WriteLine(state);prev=state;}Thread.Sleep(1);}return;}
 string output=FindPort("Stage Tour Native")>=0?"Stage Tour Native":"Stage Tour Drums";
 Console.WriteLine("Enter = "+output+", L = loopMIDI");if(String.Equals(Console.ReadLine(),"L",StringComparison.OrdinalIgnoreCase))output="Stage Tour Drums";
 Console.WriteLine("T = traditional pedal, Enter = opener");bool traditional=String.Equals(Console.ReadLine(),"T",StringComparison.OrdinalIgnoreCase);
 Console.WriteLine("B = balanced, Enter = fast");bool fast=!String.Equals(Console.ReadLine(),"B",StringComparison.OrdinalIgnoreCase);
 StopRequested=false;HitCount=0;Play(id,output,traditional,fast,true);
 }
}
