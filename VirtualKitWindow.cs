using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;

internal sealed class VirtualKitWindow:Form {
 [DllImport("winmm.dll")] static extern uint midiOutOpen(out IntPtr h,uint id,UIntPtr cb,UIntPtr instance,uint flags);
 [DllImport("winmm.dll")] static extern uint midiOutShortMsg(IntPtr h,uint message);
 [DllImport("winmm.dll")] static extern uint midiOutClose(IntPtr h);
 readonly KitView kit=new KitView();
 readonly Label status=new Label(),total=new Label();
 readonly DarkButton roll=new DarkButton(),pedal=new DarkButton();
 readonly System.Windows.Forms.Timer tick=new System.Windows.Forms.Timer{Interval=15};
 readonly MidiProfile profile;
 readonly VirtualInput input;
 readonly Action<DrumEvent> drums;
 readonly int[] sounding=new int[8];
 readonly long[] off=new long[8];
 IntPtr midi;
 int rollRemaining;
 long nextRoll,hits;
 bool failed,ended;
 internal VirtualKitWindow(MidiProfile profile,string output,Action<DrumEvent> drums=null){
  this.drums=drums;this.profile=profile.Snapshot();input=new VirtualInput(Receive);
  Text="Virtual drum kit";StartPosition=FormStartPosition.CenterParent;AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
  ClientSize=new Size(650,430);MinimumSize=new Size(420,330);KeyPreview=true;
  BackColor=Color.FromArgb(23,25,30);ForeColor=Color.FromArgb(231,235,242);Font=new Font("Segoe UI",10);
  var top=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(10)};
  status.AutoSize=true;status.Text=drums!=null?"Standalone drums — generated sounds":output==null?"Visual only — no MIDI or audio":"MIDI output: "+output;
  total.AutoSize=true;total.Text="Hits: 0";
  var keys=new Label{AutoSize=true,Text="A S D F: pads   Q W E: cymbals   Space: kick   Shift: open hi-hat"};
  top.Controls.Add(status);top.Controls.Add(total);top.Controls.Add(keys);
  var footer=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=48,Padding=new Padding(8)};
  roll.Text="Simulate 16 hits";pedal.Text="Toggle hi-hat";var exit=new DarkButton{Text="Close"};
  foreach(var b in new[]{roll,pedal,exit}){b.AutoSize=true;b.FlatStyle=FlatStyle.Flat;b.BackColor=Color.FromArgb(35,39,47);b.ForeColor=ForeColor;footer.Controls.Add(b);}
  kit.Dock=DockStyle.Fill;kit.VirtualMode=true;Controls.Add(kit);Controls.Add(top);Controls.Add(footer);top.BringToFront();footer.BringToFront();
  kit.PadClicked+=p=>{if(p==DrumPad.Pedal)input.SetPedal(!input.Open);else input.Strike(p);};
  roll.Click+=(s,e)=>{rollRemaining=16;nextRoll=Stopwatch.GetTimestamp();roll.Enabled=false;};
  pedal.Click+=(s,e)=>input.SetPedal(!input.Open);exit.Click+=(s,e)=>Close();
  Deactivate+=(s,e)=>{input.ReleaseAll();rollRemaining=0;roll.Enabled=!failed;};
  FormClosed+=(s,e)=>End();
  tick.Tick+=(s,e)=>Advance();
  if(output!=null){int id=Bridge.FindPort(output);if(id<0||midiOutOpen(out midi,(uint)id,UIntPtr.Zero,UIntPtr.Zero,0)!=0){midi=IntPtr.Zero;throw new InvalidOperationException("Selected MIDI output could not be opened.");}}
  KitActivity.Reset();KitActivity.Connect(false);tick.Start();
 }
 static DrumPad? Map(Keys key)=>key switch{Keys.A=>DrumPad.Snare,Keys.S=>DrumPad.Tom1,Keys.D=>DrumPad.Tom2,Keys.F=>DrumPad.Tom3,Keys.Q=>DrumPad.HiHat,Keys.W=>DrumPad.Crash,Keys.E=>DrumPad.Ride,Keys.Space=>DrumPad.Kick,Keys.ShiftKey or Keys.LShiftKey or Keys.RShiftKey=>DrumPad.Pedal,_=>null};
 protected override bool ProcessCmdKey(ref Message msg,Keys keyData){
  if(Map(keyData&Keys.KeyCode) is DrumPad p){if(!failed)input.Down(p);return true;}
  return base.ProcessCmdKey(ref msg,keyData);
 }
 protected override void OnKeyDown(KeyEventArgs e){if(Map(e.KeyCode) is DrumPad p){if(!failed)input.Down(p);e.Handled=e.SuppressKeyPress=true;}else base.OnKeyDown(e);}
 protected override void OnKeyUp(KeyEventArgs e){if(Map(e.KeyCode) is DrumPad p){input.Up(p);e.Handled=true;}else base.OnKeyUp(e);}
 void Send(int note,int velocity){if(midi!=IntPtr.Zero&&midiOutShortMsg(midi,profile.Message(note,velocity))!=0)throw new InvalidOperationException("Virtual MIDI send failed.");}
 void Receive(DrumEvent e){
  if(failed||ended)return;
  try{
   drums?.Invoke(e);
   if(e.Pad==DrumPad.Pedal){
    KitActivity.PedalState(e.HiHatOpen);
    if(!e.HiHatOpen){Release(2);int note=profile.Notes[DrumInput.NoteIndex(e.Pad,false)];Send(note,profile.Velocity);Send(note,0);}
    return;
   }
   int i=(int)e.Pad;Release(i);int n=profile.Notes[DrumInput.NoteIndex(e.Pad,e.HiHatOpen)];Send(n,profile.Velocity);sounding[i]=n+1;off[i]=Stopwatch.GetTimestamp()+Stopwatch.Frequency*profile.Duration/1000;
   KitActivity.Hit(i);hits++;total.Text="Hits: "+hits;
  }catch(Exception ex){Fail(ex);}
 }
 void Release(int i){if(sounding[i]==0)return;Send(sounding[i]-1,0);sounding[i]=0;}
 void Advance(){
  if(failed)return;
  try{long now=Stopwatch.GetTimestamp();for(int i=0;i<8;i++)if(sounding[i]!=0&&now>=off[i])Release(i);
   if(rollRemaining>0&&now>=nextRoll){input.Strike(DrumPad.Snare);if((rollRemaining&3)==0)input.Strike(DrumPad.Kick);rollRemaining--;nextRoll=now+Stopwatch.Frequency/12;if(rollRemaining==0)roll.Enabled=true;}
   kit.RefreshActivity();
  }catch(Exception ex){Fail(ex);}
 }
 void Fail(Exception ex){failed=true;rollRemaining=0;roll.Enabled=pedal.Enabled=false;status.Text=ex.Message;ReleaseMidi();KitActivity.Disconnect();kit.RefreshActivity();}
 void ReleaseMidi(){if(midi==IntPtr.Zero)return;foreach(int n in sounding)if(n!=0)midiOutShortMsg(midi,profile.Message(n-1,0));midiOutClose(midi);midi=IntPtr.Zero;}
 void End(){if(ended)return;ended=true;tick.Stop();ReleaseMidi();KitActivity.Disconnect();}
 protected override void Dispose(bool disposing){if(disposing){End();tick.Dispose();}base.Dispose(disposing);}
}
