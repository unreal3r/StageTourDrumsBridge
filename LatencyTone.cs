using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Generic;

internal sealed class LatencyTone : ITestTone {
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct Caps {public ushort mid,pid;public uint version;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string name;public uint formats;public ushort channels,reserved;public uint support;}
 [StructLayout(LayoutKind.Sequential,Pack=2)] struct Format {public ushort tag,channels;public uint rate,bytes;public ushort align,bits,extra;}
 [StructLayout(LayoutKind.Sequential)] struct Header {public IntPtr data;public uint length,recorded;public UIntPtr user;public uint flags,loops;public IntPtr next;public UIntPtr reserved;}
 [DllImport("winmm.dll")] static extern uint waveOutGetNumDevs();
 [DllImport("winmm.dll",CharSet=CharSet.Unicode)] static extern uint waveOutGetDevCaps(UIntPtr id,out Caps caps,uint size);
 [DllImport("winmm.dll")] static extern uint waveOutOpen(out IntPtr h,uint id,ref Format format,IntPtr callback,IntPtr instance,uint flags);
 [DllImport("winmm.dll")] static extern uint waveOutPrepareHeader(IntPtr h,IntPtr header,uint size);
 [DllImport("winmm.dll")] static extern uint waveOutUnprepareHeader(IntPtr h,IntPtr header,uint size);
 [DllImport("winmm.dll")] static extern uint waveOutWrite(IntPtr h,IntPtr header,uint size);
 [DllImport("winmm.dll")] static extern uint waveOutReset(IntPtr h);
 [DllImport("winmm.dll")] static extern uint waveOutClose(IntPtr h);
 internal sealed record Device(uint Id,string Name){public override string ToString()=>Name;}
 internal static Device[] Devices(){var list=new List<Device>{new Device(uint.MaxValue,"Windows default output")};for(uint i=0;i<waveOutGetNumDevs();i++)if(waveOutGetDevCaps((UIntPtr)i,out Caps c,(uint)Marshal.SizeOf<Caps>())==0)list.Add(new Device(i,c.name));return list.ToArray();}
 IntPtr handle,data,header;bool prepared;readonly object gate=new object();readonly uint size=(uint)Marshal.SizeOf<Header>();readonly TimingStats writeStats=new TimingStats();public string Diagnostics=>writeStats.Report("WaveOut submission duration")+"; actual queue padding and engine period unavailable via this API";public string Details=>"WaveOut; 48000 Hz, stereo, 16 bit; 40 ms tone";public int Played{get;private set;}public int Skipped{get;private set;}
 internal LatencyTone(uint device,int volume){
 var fmt=new Format{tag=1,channels=2,rate=48000,bytes=192000,align=4,bits=16};
 try{
 Check(waveOutOpen(out handle,device,ref fmt,IntPtr.Zero,IntPtr.Zero,0),"open");
 int frames=1920;short[] pcm=new short[frames*2];double gain=Math.Clamp(volume,1,50)/100.0;
 for(int i=0;i<frames;i++){double env=Math.Min(1,Math.Min(i/24.0,(frames-1-i)/240.0));short v=(short)(32767*gain*env*Math.Sin(2*Math.PI*2400*i/48000));pcm[2*i]=pcm[2*i+1]=v;}
 data=Marshal.AllocHGlobal(pcm.Length*2);Marshal.Copy(pcm,0,data,pcm.Length);header=Marshal.AllocHGlobal((int)size);Marshal.StructureToPtr(new Header{data=data,length=(uint)(pcm.Length*2)},header,false);Check(waveOutPrepareHeader(handle,header,size),"prepare");prepared=true;
 }catch{Dispose();throw;}
 }
 static void Check(uint rc,string operation){if(rc!=0)throw new Exception("Test audio "+operation+" failed ("+rc+").");}
 public void Hit(){lock(gate){if(handle==IntPtr.Zero)return;var h=Marshal.PtrToStructure<Header>(header);if((h.flags&16)!=0){Skipped++;return;}long start=Stopwatch.GetTimestamp();Check(waveOutWrite(handle,header,size),"write");writeStats.Add(TimingStats.Ms(Stopwatch.GetTimestamp()-start));Played++;}}
 public void Dispose(){lock(gate){if(handle!=IntPtr.Zero){waveOutReset(handle);if(prepared)waveOutUnprepareHeader(handle,header,size);waveOutClose(handle);handle=IntPtr.Zero;}if(header!=IntPtr.Zero){Marshal.FreeHGlobal(header);header=IntPtr.Zero;}if(data!=IntPtr.Zero){Marshal.FreeHGlobal(data);data=IntPtr.Zero;}}}
}
