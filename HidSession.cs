using System;
using System.Threading;
using System.Windows.Forms;

internal sealed class HidSession : IDisposable {
 readonly Thread thread;
 readonly ManualResetEventSlim ready=new ManualResetEventSlim();
 readonly object gate=new object();
 Control dispatcher;
 volatile bool stopping,finished;
 Exception startupError;
 public string Summary{get;private set;}="";
 public bool IsDisposed=>finished;
 public HidSession(string output,bool traditional,Action<string> status,Action tone,string identity,Action<string> remember,MidiProfile profile=null,bool conservative=false,int retriggerMs=0,Action<DrumEvent> drums=null,bool adaptive=false){
  thread=new Thread(()=>{
   HidPlayback playback=null;
   try{
    using(var control=new Control()){
     var handle=control.Handle;
     lock(gate){dispatcher=control;}
     playback=new HidPlayback(output,traditional,status,tone,identity,remember,profile,conservative,retriggerMs,drums,adaptive);
     ready.Set();
     if(!stopping)Application.Run();
    }
   }catch(Exception ex){startupError=ex;status("HID stopped: "+ex.Message);}
   finally{
    try{if(playback!=null){playback.Dispose();Summary=playback.Summary;}}
    finally{lock(gate){dispatcher=null;}finished=true;ready.Set();}
   }
  }){IsBackground=true,Name="Stage Tour HID input"};
  thread.SetApartmentState(ApartmentState.STA);thread.Start();
  if(!ready.Wait(5000)){Dispose();throw new Exception("HID startup timed out.");}
  if(startupError!=null){Dispose();throw new Exception(startupError.Message);}
 }
 public void Dispose(){
  stopping=true;
  lock(gate){if(dispatcher!=null&&!finished){try{dispatcher.BeginInvoke(new Action(Application.ExitThread));}catch(InvalidOperationException){}}}
  if(Thread.CurrentThread!=thread)thread.Join();
 }
}
