using System;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

internal sealed class SetupWizard:Form {
 readonly FlowLayoutPanel body=new FlowLayoutPanel();
 readonly Label heading=new Label(),description=new Label(),feedback=new Label();
 readonly DarkButton back=new DarkButton(),next=new DarkButton(),cancel=new DarkButton();
 readonly DarkComboBox ports=new DarkComboBox();
 readonly DarkCheckBox traditional=new DarkCheckBox(),auto=new DarkCheckBox(),minimize=new DarkCheckBox(),close=new DarkCheckBox(),startup=new DarkCheckBox();
 readonly string initialPort;
 int page;
 bool busy;
 internal string Port=>ports.SelectedItem as string??initialPort;
 internal bool Traditional=>traditional.Checked;
 internal bool AutoStart=>auto.Checked;
 internal bool MinimizeTray=>minimize.Checked;
 internal bool CloseTray=>close.Checked;
 internal bool StartWindows=>startup.Checked;
 internal SetupWizard(string port,bool pedal,bool automatic,bool min,bool hide,bool windows,bool startupAvailable){
  initialPort=port;traditional.Checked=pedal;auto.Checked=automatic;minimize.Checked=min;close.Checked=hide;startup.Checked=windows;startup.Enabled=startupAvailable;
  SuspendLayout();AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
  Text="Stage Tour — Setup";StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
  ClientSize=new Size(570,440);Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(23,25,30);ForeColor=Color.FromArgb(231,235,242);
  body.Dock=DockStyle.Fill;body.FlowDirection=FlowDirection.TopDown;body.WrapContents=false;body.AutoScroll=true;body.Padding=new Padding(20);Controls.Add(body);
  var footer=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=56,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(12,6,12,6),WrapContents=false};
  Controls.Add(footer);footer.BringToFront();
  cancel.Text="Cancel";next.Text="Next";back.Text="Back";foreach(var b in new[]{cancel,next,back}){StyleButton(b);footer.Controls.Add(b);}
  cancel.Click+=(s,e)=>{if(!busy){DialogResult=DialogResult.Cancel;Close();}};
  back.Click+=(s,e)=>{if(!busy&&page>0){page--;ShowPage();}};
  next.Click+=(s,e)=>{if(busy)return;if(page==2){DialogResult=DialogResult.OK;Close();}else{page++;ShowPage();}};
  FormClosing+=(s,e)=>{if(busy)e.Cancel=true;};
  heading.Font=new Font("Segoe UI",18,FontStyle.Bold);heading.AutoSize=true;
  description.AutoSize=true;feedback.AutoSize=true;feedback.ForeColor=Color.FromArgb(160,170,184);
  traditional.Text="Traditional pedal (press closes the hi-hat)";
  auto.Text="Automatically start bridge playback";
  minimize.Text="Minimise to system tray";close.Text="Close to system tray";startup.Text="Start with Windows";
  foreach(var cb in new[]{traditional,auto,minimize,close,startup}){cb.AutoSize=true;cb.FlatStyle=FlatStyle.Flat;cb.Margin=new Padding(3,8,3,3);}
  ports.DropDownStyle=ComboBoxStyle.DropDownList;ports.DrawMode=DrawMode.OwnerDrawFixed;ports.FlatStyle=FlatStyle.Flat;ports.Width=310;
  ports.BackColor=Color.FromArgb(35,39,47);ports.ForeColor=ForeColor;
  ports.DrawItem+=(s,e)=>{if(e.Index<0)return;using var brush=new SolidBrush((e.State&DrawItemState.Selected)!=0?Color.FromArgb(49,70,88):ports.BackColor);e.Graphics.FillRectangle(brush,e.Bounds);TextRenderer.DrawText(e.Graphics,ports.GetItemText(ports.Items[e.Index]),ports.Font,e.Bounds,ports.ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis);};
  ports.SelectedIndexChanged+=(s,e)=>{if(page==1)UpdateEndpointFeedback();};
  ResumeLayout(true);Shown+=(s,e)=>ShowPage();DpiChanged+=(s,e)=>BeginInvoke(new Action(ShowPage));
 }
 int Dip(int n)=>(int)Math.Round(n*DeviceDpi/96.0);
 void StyleButton(Button b){b.FlatStyle=FlatStyle.Flat;b.UseVisualStyleBackColor=false;b.BackColor=Color.FromArgb(35,39,47);b.ForeColor=ForeColor;b.FlatAppearance.BorderColor=Color.FromArgb(65,73,87);b.AutoSize=true;b.MinimumSize=new Size(90,30);}
 Label Paragraph(string text)=>new Label{Text=text,AutoSize=true,MaximumSize=new Size(Math.Max(100,body.ClientSize.Width-Dip(55)),0),Margin=new Padding(3,6,3,8)};
 void ShowPage(){
  if(busy)return;
  body.SuspendLayout();try{
   // Remove existing controls without disposing reusable preferences.
   body.Controls.Clear();body.AutoScrollPosition=Point.Empty;
   heading.Text=page==0?"1 / 3  Connect your kit":page==1?"2 / 3  MIDI connection":"3 / 3  Playing preferences";
   body.Controls.Add(heading);
   back.Enabled=page>0;next.Text=page==2?"Finish":"Next";
   if(page==0){
    body.Controls.Add(Paragraph("Connect the Stage Tour receiver or controller to USB, switch on the kit and select PC 2 mode. Direct HID playback is recommended; the first red snare strike identifies a new kit."));
    var refresh=new DarkButton{Text="Check controller"};StyleButton(refresh);body.Controls.Add(refresh);
    body.Controls.Add(feedback);refresh.Click+=(s,e)=>CheckController();CheckController();
    body.Controls.Add(Paragraph("This is an advisory Windows joystick check, not proof that your Stage Tour kit is connected. You can continue and connect the kit later."));
   }else if(page==1){
    body.Controls.Add(Paragraph("Choose a MIDI loopback endpoint. Stage Tour Native uses Windows MIDI Services; Stage Tour Drums is the loopMIDI fallback."));
    body.Controls.Add(ports);body.Controls.Add(feedback);
    var actions=new FlowLayoutPanel{AutoSize=true,WrapContents=true,MaximumSize=new Size(Dip(500),0)};
    var refresh=new DarkButton{Text="Refresh ports"};var create=new DarkButton{Text="Create native port"};var help=new DarkButton{Text="MIDI tools help"};
    foreach(var b in new[]{refresh,create,help}){StyleButton(b);actions.Controls.Add(b);}body.Controls.Add(actions);
    refresh.Click+=(s,e)=>RefreshPorts();create.Click+=async(s,e)=>await CreatePort();
    help.Click+=(s,e)=>OpenLink("https://github.com/microsoft/MIDI/releases");
    RefreshPorts();
    body.Controls.Add(Paragraph("In Superior Drummer 3, select the same MIDI endpoint. The bridge will not modify your drum software or install drivers."));
   }else{
    body.Controls.Add(Paragraph("Choose your pedal behaviour and optional desktop integration. Existing preferences are preserved unless changed here."));
    foreach(var cb in new[]{traditional,auto,minimize,close,startup})body.Controls.Add(cb);
    body.Controls.Add(Paragraph("Finish saves these options. If automatic playback is enabled, strike the red snare when prompted. Use Setup again from the main window whenever needed."));
   }
  }finally{body.ResumeLayout(true);}
 }
 void CheckController(){try{int n=Bridge.Devices().Length;feedback.Text=n==0?"No joystick devices detected yet.":n+" Windows joystick device(s) detected.";}catch(Exception ex){feedback.Text="Controller check unavailable: "+ex.Message;}}
 void RefreshPorts(){
  string selected=ports.SelectedItem as string??initialPort;ports.Items.Clear();
  foreach(string name in new[]{"Stage Tour Native","Stage Tour Drums"})if(Bridge.FindPort(name)>=0)ports.Items.Add(name);
  if(ports.Items.Contains(selected))ports.SelectedItem=selected;else if(ports.Items.Count>0)ports.SelectedIndex=0;
  UpdateEndpointFeedback();
 }
 void UpdateEndpointFeedback(){feedback.Text=ports.SelectedItem==null?"No supported endpoint found. Create one or continue and configure it later.":"Available: "+ports.SelectedItem;}
 async Task CreatePort(){
  if(busy)return;
  if(Bridge.FindPort("Stage Tour Native")>=0){RefreshPorts();return;}
  if(MessageBox.Show(this,"Run the Microsoft MIDI CLI to create and save the Stage Tour Native loopback endpoint? Existing endpoint configurations are not removed.","Create MIDI endpoint",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
  busy=true;back.Enabled=next.Enabled=cancel.Enabled=false;feedback.Text="Checking Microsoft MIDI CLI...";
  try{
   var result=await Task.Run(()=>EnsureNativePort());
   RefreshPorts();feedback.Text=ports.Items.Contains("Stage Tour Native")?"Native endpoint available.":result;
   if(ports.Items.Contains("Stage Tour Native"))ports.SelectedItem="Stage Tour Native";
  }catch(Exception ex){feedback.Text=ex.Message;}
  finally{busy=false;back.Enabled=page>0;next.Enabled=cancel.Enabled=true;}
 }
 internal static string EnsureNativePort(){
  if(Bridge.FindPort("Stage Tour Native")>=0)return "Endpoint already available.";
  string cli=FindCli();if(cli==null)throw new FileNotFoundException("midi.exe not found on PATH. Install Microsoft MIDI tools, then refresh.");
  return RunCli(cli);
 }
 static string FindCli(){
  foreach(string entry in (Environment.GetEnvironmentVariable("PATH")??"").Split(Path.PathSeparator)){
   try{if(String.IsNullOrWhiteSpace(entry))continue;string dir=entry.Trim().Trim('"');if(!Path.IsPathFullyQualified(dir))continue;string candidate=Path.Combine(dir,"midi.exe");if(File.Exists(candidate))return candidate;}catch{}
  }return null;
 }
 static string RunCli(string cli){
  // The documented list command checks for existing named endpoints first.
  string list=Execute(cli,"basic-loopback","list");
  if(list.IndexOf("Stage Tour Native",StringComparison.OrdinalIgnoreCase)>=0)return "Endpoint already exists; wait for Windows MIDI enumeration, then refresh.";
  if(Bridge.FindPort("Stage Tour Native")>=0)return "Endpoint already available.";
  string result=Execute(cli,"basic-loopback","create","--name","Stage Tour Native","--save-to-config");return result.Length>500?result.Substring(0,500):result;
 }
 static string Execute(string cli,params string[] args){
  var psi=new ProcessStartInfo(cli){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
  foreach(string arg in args)psi.ArgumentList.Add(arg);
  using var p=Process.Start(psi)??throw new InvalidOperationException("Could not start MIDI CLI.");
  var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();
  if(!p.WaitForExit(15000)){try{p.Kill(true);}catch{}throw new TimeoutException("MIDI CLI timed out. Refresh endpoints before retrying.");}
  string text=(stdout.GetAwaiter().GetResult()+" "+stderr.GetAwaiter().GetResult()).Trim();
  if(p.ExitCode!=0)throw new InvalidOperationException("MIDI CLI failed: "+(text.Length>500?text.Substring(0,500):text));
  return String.IsNullOrWhiteSpace(text)?"Command completed. Refresh ports if needed.":text;
 }
 static void OpenLink(string url){try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}catch(Exception ex){MessageBox.Show(ex.Message,"Open help");}}
}
