$ErrorActionPreference = 'Stop'
try {
Write-Host 'Stage Tour Drums Bridge'
Write-Host '[Enter] Play / diagnostics   [U] Check for updates   [M] Set up Windows MIDI'
$choice = Read-Host 'Choose'
if ($choice -eq 'm') {
    try {
        $midi = Get-Command midi.exe -CommandType Application -ErrorAction SilentlyContinue
        if (-not $midi) {
            Write-Host 'Windows MIDI Console not found. See https://aka.ms/midireleases for the optional Microsoft tools.'
        } else {
            & $midi.Source basic-loopback list
            Write-Host 'If Stage Tour Native is already listed, do not create it again.'
            if ((Read-Host 'Create persistent Windows MIDI port Stage Tour Native? [y/N]') -eq 'y') {
                & $midi.Source basic-loopback create --name 'Stage Tour Native' --save-to-config
                if ($LASTEXITCODE -ne 0) { throw 'Windows MIDI port creation failed. Keep using loopMIDI. This command requires a compatible MIDI Services version.' }
                Write-Host 'Rescan MIDI devices in SD3 (restart SD3 if necessary). Enable Stage Tour Native only.'
            }
        }
    } catch { Write-Host $_ -ForegroundColor Red }
    Read-Host 'Press Enter to return to menu' | Out-Null
    & (Join-Path $PSHOME 'powershell.exe') -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'StageTourBridge.ps1')
    return
}
if ($choice -eq 'u') {
    try {
        & (Join-Path $PSScriptRoot 'Update.ps1')
    } catch {
        Write-Host $_ -ForegroundColor Red
        Read-Host 'Update failed. Press Enter to return to menu' | Out-Null
    }
    # Start a fresh PowerShell process in the same console to load updated code.
    & (Join-Path $PSHOME 'powershell.exe') -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'StageTourBridge.ps1')
    return
}
Add-Type -TypeDefinition @'
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
public static class Bridge {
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
 static void Send(IntPtr h,int note,int velocity){uint rc=midiOutShortMsg(h,(uint)((velocity==0?0x80:0x90)|(note<<8)|(velocity<<16)));if(rc!=0)throw new Exception("MIDI error "+rc);}
 public static void Run(){
 Console.WriteLine("Stage Tour Drums Bridge v0.4.0 experimental");
 int port=-1,nativePort=-1;
 for(uint i=0;i<midiOutGetNumDevs();i++){MidiCaps c;if(midiOutGetDevCaps((UIntPtr)i,out c,(uint)Marshal.SizeOf(typeof(MidiCaps)))==0){Console.WriteLine("MIDI "+i+": "+c.name);if(c.name=="Stage Tour Drums")port=(int)i;if(c.name=="Stage Tour Native")nativePort=(int)i;}}
 if(nativePort>=0) {
 Console.WriteLine("MIDI output: Enter = Stage Tour Native (Windows MIDI), L = loopMIDI fallback.");
 if(!String.Equals(Console.ReadLine(),"L",StringComparison.OrdinalIgnoreCase))port=nativePort;
 }
 Console.WriteLine("Connected joystick IDs:");
 for(uint i=0;i<joyGetNumDevs();i++){Joy j;if(Read(i,out j))Console.WriteLine(i+": buttons="+j.buttons.ToString("X"));}
 Console.WriteLine("Select physical kit ID (not vJoy):");
 uint id;if(!UInt32.TryParse(Console.ReadLine(),out id))throw new Exception("Invalid ID");
 Console.WriteLine("Mode: Enter for MIDI, D for raw diagnostics");
 bool diagnostic=String.Equals(Console.ReadLine(),"D",StringComparison.OrdinalIgnoreCase);
 IntPtr h=IntPtr.Zero;
 if(!diagnostic){if(port<0)throw new Exception("No supported MIDI output. Create Stage Tour Native via menu M, or Stage Tour Drums in loopMIDI.");if(midiOutOpen(out h,(uint)port,UIntPtr.Zero,UIntPtr.Zero,0)!=0)throw new Exception("MIDI open failed");}
 Console.WriteLine("Hi-hat: pedal pressed opens by default. Type T for traditional polarity, or Enter for opener.");
 bool traditional=String.Equals(Console.ReadLine(),"T",StringComparison.OrdinalIgnoreCase);
 Console.WriteLine("Polling: Enter = fast (1 ms target, higher CPU), B = balanced (sleep).");
 bool fast=!String.Equals(Console.ReadLine(),"B",StringComparison.OrdinalIgnoreCase);
 int[] notes={38,36,42,49,51,48,43,41};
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
 wasOpen=Down(previous,9)!=traditional;
 Console.WriteLine("Ready. Esc stops. Release all pads before playing. Live hit logging disabled in MIDI mode.");
 lastPoll=clock.Elapsed.TotalMilliseconds;nextPoll=lastPoll;
 while(true){
 if(Console.KeyAvailable&&Console.ReadKey(true).Key==ConsoleKey.Escape)break;
 Joy j;if(!Read(id,out j))throw new Exception("Joystick disconnected");
 double now=clock.Elapsed.TotalMilliseconds;
 if(diagnostic){
 string state=String.Format("buttons=0x{0:X8} axes={1},{2},{3},{4},{5},{6} pov={7}",j.buttons,j.x,j.y,j.z,j.r,j.u,j.v,j.pov);
 if(state!=prior){Console.WriteLine("{0:F2} {1}",now,state);prior=state;}
 }else{
 double gap=now-lastPoll;lastPoll=now;polls++;sumGap+=gap;if(gap>maxGap)maxGap=gap;if(gap>2.0)overTwo++;
 bool open=Down(j.buttons,9)!=traditional;
 if(wasOpen&&!open){
 if(sounding[2]){Send(h,sentNotes[2],0);sounding[2]=false;}
 Send(h,44,100);Send(h,44,0);
 }
 wasOpen=open;
 active[0]=Down(j.buttons,2);active[1]=Down(j.buttons,5);
 for(int k=0;k<3;k++){active[2+k]=Down(j.buttons,colors[k])&&Down(j.buttons,6);active[5+k]=Down(j.buttons,colors[k])&&Down(j.buttons,10);}
 for(int k=0;k<8;k++){
 if(sounding[k]&&now>=off[k]){Send(h,sentNotes[k],0);sounding[k]=false;}
 if(active[k]&&!held[k]){if(sounding[k])Send(h,sentNotes[k],0);sentNotes[k]=(k==2&&open)?46:notes[k];Send(h,sentNotes[k],100);sounding[k]=true;off[k]=now+20;hits++;}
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
 }finally{if(h!=IntPtr.Zero){for(int k=0;k<8;k++)if(sounding[k])midiOutShortMsg(h,(uint)(0x80|(sentNotes[k]<<8)));midiOutClose(h);}if(timer)timeEndPeriod(1);if(polls>0)Console.WriteLine("Hits: {0}; average poll gap: {1:F3} ms; max: {2:F3} ms",hits,sumGap/polls,maxGap);if(polls>0)Console.WriteLine("Polling rate: {0:F1} Hz; gaps over 2 ms: {1:F2}%",1000.0*polls/sumGap,100.0*overTwo/polls);}
 }
}
'@
[Bridge]::Run()
Read-Host 'Session ended. Press Enter to close' | Out-Null
} catch { Write-Host $_ -ForegroundColor Red; Read-Host 'Press Enter to close' }
