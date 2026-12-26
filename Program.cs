using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

public static class Program {
 [STAThread] public static void Main(string[] args) {
 if(args.Length==3&&args[0]=="--apply-update"){DesktopUpdater.Apply(args);return;}
 if(args.Length==2&&args[0]=="--cleanup-update")DesktopUpdater.Cleanup(args[1]);
 if(Array.IndexOf(args,"--console")>=0){Bridge.Run();return;}
 using var instance=new Mutex(false,@"Local\StageTourDrumsBridge.Desktop");bool owns=false;try{try{owns=instance.WaitOne(0);}catch(AbandonedMutexException){owns=true;}if(!owns){MessageBox.Show("Stage Tour Drums Bridge is already running.","Stage Tour Drums Bridge");return;}
 Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new BridgeWindow(Array.IndexOf(args,"--startup")>=0));}finally{if(owns)instance.ReleaseMutex();}
 }
}
public sealed class BridgeWindow:Form {
 readonly CheckBox standalone=new DarkCheckBox(),doubleKick=new DarkCheckBox(),leftHanded=new DarkCheckBox();
 readonly Button settingsButton=new DarkButton();readonly FlowLayoutPanel settingsPanel=new FlowLayoutPanel();bool settingsOpen;
 readonly ComboBox soundKit=new DarkComboBox();readonly Button downloadKit=new DarkButton();bool preferAcoustic=true,refreshingKits;string chosenSound="";List<SoundPreset> customSounds=new List<SoundPreset>();readonly Button editSound=new DarkButton(),deleteSound=new DarkButton();
 readonly ComboBox drumOutput=new DarkComboBox();
 readonly VolumeSlider drumVolume=new VolumeSlider();
 WasapiTone.DrumRenderer drumAudio;
 readonly ComboBox devices=new DarkComboBox(), output=new DarkComboBox(),profilePicker=new DarkComboBox();
 readonly Button editProfile=new DarkButton(),newProfile=new DarkButton(),deleteProfile=new DarkButton();
 List<MidiProfile> profiles=new List<MidiProfile>{MidiProfile.Default()};string savedProfile="Stage Tour / SD3";bool profileLoadFailed;
 readonly CheckBox traditional=new DarkCheckBox(), fast=new DarkCheckBox(), auto=new DarkCheckBox(), priority=new DarkCheckBox();
 readonly Button hid=new DarkButton(),mark=new DarkButton(),copy=new DarkButton();
 HidCapture capture;
 HidSession hidPlayback;
 readonly Button initializeMidi=new DarkButton();
 bool recoveryRunning,refreshingPorts;
 string kitIdentity="";bool requested,closing;int sessionGeneration;DateTime nextRetry;string sessionOutput="";
 ITestTone tone;
 readonly ComboBox audioEngine=new DarkComboBox();
 readonly NumericUpDown queuePeriods=new NumericUpDown(),retrigger=new NumericUpDown();
 readonly CheckBox conservative=new DarkCheckBox(),adaptive=new DarkCheckBox();
 readonly Button replay=new DarkButton();
 readonly CheckBox stereoTest=new DarkCheckBox(),rawAudio=new DarkCheckBox();
 readonly CheckBox latencyTest=new DarkCheckBox(),testMode=new DarkCheckBox();
 readonly FlowLayoutPanel testPanel=new FlowLayoutPanel(),panel=new FlowLayoutPanel();
 readonly ComboBox audioDevice=new DarkComboBox();
 readonly NumericUpDown toneVolume=new NumericUpDown();
 readonly CheckBox directHid=new DarkCheckBox();
 readonly Button setup=new DarkButton();
 bool firstRun;
 readonly Button forget=new DarkButton(),play=new DarkButton(), stop=new DarkButton(), detect=new DarkButton(), update=new DarkButton(), raw=new DarkButton(), refresh=new DarkButton();
 readonly Label status=new Label(), count=new Label();
 readonly CheckBox minimizeTray=new DarkCheckBox(),closeTray=new DarkCheckBox(),startWindows=new DarkCheckBox();
 readonly NotifyIcon tray=new NotifyIcon();
 readonly ContextMenuStrip trayMenu=new ContextMenuStrip();
 readonly ToolStripMenuItem trayState=new ToolStripMenuItem(),trayStart=new ToolStripMenuItem("Start bridge"),trayStop=new ToolStripMenuItem("Stop bridge");
 bool exitRequested,operationBusy,startupLaunch,initializingTray,changingSession,refreshingAudio,refreshingProfiles,refreshingDevices;
 readonly KitView kitView=new KitView();
 readonly Button virtualKit=new DarkButton();
 readonly TextBox log=new TextBox();
 readonly System.Windows.Forms.Timer tick=new System.Windows.Forms.Timer();
 readonly string settings=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StageTourDrumsBridge","settings.txt");
 Thread worker; bool detecting,diagnosing; DateTime deadline; Dictionary<uint,uint> baseline=new Dictionary<uint,uint>(); string prior="";
 public BridgeWindow(bool startupLaunch=false){
 this.startupLaunch=startupLaunch;firstRun=!File.Exists(settings);
 SuspendLayout();AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
 Text="Stage Tour Drums Bridge "+Bridge.Version+" — "+DesktopUpdater.Edition; ClientSize=new Size(690,700);MinimumSize=new Size(650,520);Font=new Font("Segoe UI",10); 
 panel.Dock=DockStyle.Fill;panel.FlowDirection=FlowDirection.TopDown;panel.WrapContents=false;panel.AutoScroll=true;panel.Padding=new Padding(16);Controls.Add(panel);
 var heading=new Label();heading.Text="Stage Tour Drums Bridge";heading.Font=new Font("Segoe UI",19,FontStyle.Bold);heading.AutoSize=true;var header=new FlowLayoutPanel{AutoSize=true,WrapContents=false};header.Controls.Add(heading);settingsButton.Text="Settings";settingsButton.AutoSize=true;header.Controls.Add(settingsButton);panel.Controls.Add(header);settingsButton.Click+=(s,e)=>{settingsOpen=!settingsOpen;settingsPanel.Visible=settingsOpen;testPanel.Visible=settingsOpen&&testMode.Checked;SetBusy(false);FitContent();};
 Row(panel,"Controller",devices,detect,refresh);detect.Text="Detect drum kit";refresh.Text="Refresh";
 standalone.Text="Standalone drums (no MIDI required)";standalone.AutoSize=true;panel.Controls.Add(standalone);
 Row(panel,"Audio output",drumOutput);Row(panel,"Volume",drumVolume);drumOutput.DropDownStyle=ComboBoxStyle.DropDownList;drumOutput.Width=300;drumVolume.Maximum=100;drumVolume.Value=70;drumVolume.Width=300;drumVolume.Height=drumVolume.RequiredHeight;drumVolume.AccessibleName="Master volume";
 Row(panel,"Sound kit",soundKit,downloadKit);soundKit.DropDownStyle=ComboBoxStyle.DropDownList;soundKit.Width=250;downloadKit.Text="Download acoustic kit";downloadKit.Click+=(s,e)=>DownloadAcoustic();Row(panel,"",editSound,deleteSound);editSound.Text="Edit / duplicate kit";deleteSound.Text="Delete custom kit";editSound.Click+=(s,e)=>EditSound();deleteSound.Click+=(s,e)=>DeleteSound();
 Row(panel,"MIDI output",output,initializeMidi);initializeMidi.Text="Initialize MIDI";initializeMidi.Click+=(s,e)=>InitializeMidi();
 Row(panel,"MIDI profile",profilePicker,editProfile,newProfile,deleteProfile);profilePicker.DropDownStyle=ComboBoxStyle.DropDownList;profilePicker.Width=190;editProfile.Text="Edit";newProfile.Text="New";deleteProfile.Text="Delete";devices.DropDownStyle=output.DropDownStyle=ComboBoxStyle.DropDownList;devices.Width=110;output.Width=260;
 traditional.Text="Traditional pedal (press closes)";fast.Text="Fast 1 kHz polling (higher CPU)";auto.Text="Automatically start playback on launch";foreach(var cb in new[]{traditional,fast,auto}){cb.AutoSize=true;panel.Controls.Add(cb);}fast.Checked=true;auto.Checked=true;priority.Text="Above-normal input thread priority (experimental)";priority.AutoSize=true;panel.Controls.Add(priority);directHid.Text="Direct HID playback (recommended)";directHid.Checked=true;directHid.AutoSize=true;panel.Controls.Add(directHid);
 minimizeTray.Text="Minimise to system tray";closeTray.Text="Close to system tray";startWindows.Text="Start with Windows";
 foreach(var cb in new[]{minimizeTray,closeTray,startWindows}){cb.AutoSize=true;panel.Controls.Add(cb);}
 doubleKick.Text="Double Kick mode";doubleKick.AutoSize=true;panel.Controls.Add(doubleKick);leftHanded.Text="Left-handed mode (Direct HID)";leftHanded.AutoSize=true;panel.Controls.Add(leftHanded);
 Row(panel,"",play,stop,virtualKit);virtualKit.Text="Virtual kit";virtualKit.Click+=(s,e)=>OpenVirtualKit();setup.Text="Setup";setup.Click+=(s,e)=>RunSetup(false);play.Text="Start";stop.Text="Stop";raw.Text="Diagnostics";update.Text="Update"; 
 settingsPanel.AutoSize=true;settingsPanel.AutoSizeMode=AutoSizeMode.GrowAndShrink;settingsPanel.FlowDirection=FlowDirection.TopDown;settingsPanel.WrapContents=false;panel.Controls.Add(settingsPanel);
 foreach(Control c in new Control[]{devices.Parent,traditional,fast,auto,priority,directHid,minimizeTray,closeTray,startWindows})settingsPanel.Controls.Add(c);
 Row(settingsPanel,"Application",update,setup);
 testMode.Text="Test mode / advanced diagnostics";testMode.AutoSize=true;settingsPanel.Controls.Add(testMode);
 testPanel.AutoSize=true;testPanel.AutoSizeMode=AutoSizeMode.GrowAndShrink;testPanel.FlowDirection=FlowDirection.TopDown;testPanel.WrapContents=false;panel.Controls.Add(testPanel);
 latencyTest.Text="Latency test (snare beep, no MIDI)";latencyTest.AutoSize=true;testPanel.Controls.Add(latencyTest);
 Row(testPanel,"Audio API",audioEngine);audioEngine.DropDownStyle=ComboBoxStyle.DropDownList;audioEngine.Width=320;audioEngine.Items.AddRange(new object[]{"WaveOut (baseline)","WASAPI shared","WASAPI low-latency shared","WASAPI exclusive (optional)","WASAPI optimised (experimental)"});audioEngine.SelectedIndex=0;
 Row(testPanel,"Test audio",audioDevice,toneVolume);audioDevice.DropDownStyle=ComboBoxStyle.DropDownList;audioDevice.Width=320;toneVolume.Minimum=1;toneVolume.Maximum=50;toneVolume.Value=15;toneVolume.Width=65;
 queuePeriods.Minimum=1;queuePeriods.Maximum=4;queuePeriods.Value=1;queuePeriods.Width=55;
 stereoTest.Text="Stereo conversion";stereoTest.AutoSize=true;rawAudio.Text="RAW audio";rawAudio.AutoSize=true;
 Row(testPanel,"Queue periods",queuePeriods,stereoTest,rawAudio);
 audioEngine.SelectedIndexChanged+=(s,e)=>{RefreshAudioDevices();SetOptimisedControls(true);};
 latencyTest.CheckedChanged+=(s,e)=>{detecting=diagnosing=false;audioEngine.Enabled=audioDevice.Enabled=toneVolume.Enabled=latencyTest.Checked;SetOptimisedControls(true);};audioEngine.Enabled=audioDevice.Enabled=toneVolume.Enabled=false;
 conservative.Text="Conservative mixed tom/cymbal decoding (saved, experimental)";conservative.AutoSize=true;testPanel.Controls.Add(conservative);adaptive.Text="Adaptive HID decoding (experimental; overrides conservative)";adaptive.AutoSize=true;adaptive.Checked=true;testPanel.Controls.Add(adaptive);
 retrigger.Minimum=0;retrigger.Maximum=50;retrigger.Value=0;retrigger.Width=65;Row(testPanel,"Retrigger ms",retrigger,replay);replay.Text="Replay HID CSV";replay.Click+=(s,e)=>ReplayCapture();
 Row(testPanel,"Analysis",hid,mark,copy);Row(testPanel,"",raw,forget);forget.Text="Forget kit";forget.Click+=(s,e)=>{kitIdentity="";SaveSettings();status.Text="Remembered kit cleared.";};hid.Text="Capture HID";mark.Text="Mark test";mark.Enabled=false;copy.Text="Copy log";
 status.AutoSize=true;status.MaximumSize=new Size(580,0);status.Text="Connect and power on kit in PC 2 mode.";panel.Controls.Add(status);count.AutoSize=true;panel.Controls.Add(count);panel.Controls.Add(kitView);panel.Controls.SetChildIndex(settingsPanel,panel.Controls.Count-1);
 log.Multiline=true;log.ReadOnly=true;log.ScrollBars=ScrollBars.Vertical;log.Width=610;log.Height=210;testPanel.Controls.Add(log);panel.Controls.SetChildIndex(testPanel,panel.Controls.Count-1);
 ApplyDarkTheme(this);
 play.BackColor=Color.FromArgb(22,112,89);stop.BackColor=Color.FromArgb(120,49,56);
 LoadSettings();kitView.LeftHanded=leftHanded.Checked&&(standalone.Checked||directHid.Checked);leftHanded.CheckedChanged+=(s,e)=>ChangeSession(()=>{kitView.LeftHanded=leftHanded.Checked&&(standalone.Checked||directHid.Checked);kitView.Invalidate();});KitActivity.DoubleKick=doubleKick.Checked;doubleKick.CheckedChanged+=(s,e)=>{KitActivity.DoubleKick=doubleKick.Checked;kitView.Invalidate();SaveSettings();};auto.CheckedChanged+=(s,e)=>SaveSettings();LoadProfiles();RefreshDevices();InitializeTray();try{customSounds=SoundPreset.Load();}catch(Exception ex){AppendLog("Sound presets: "+ex.Message);}RefreshSoundKits();soundKit.SelectedIndexChanged+=(s,e)=>{if(!refreshingKits){ChangeSession(()=>{preferAcoustic=soundKit.SelectedIndex>0;chosenSound=soundKit.SelectedItem?.ToString()??"";UpdateSoundButtons();});}};if(standalone.Checked)RefreshDrumOutputs();standalone.CheckedChanged+=(s,e)=>ChangeSession(()=>{if(standalone.Checked)RefreshDrumOutputs();FitContent();});settingsPanel.Visible=false;testPanel.Visible=false;testMode.CheckedChanged+=(s,e)=>{if(!testMode.Checked&&latencyTest.Checked){ChangeSession(()=>{latencyTest.Checked=false;testPanel.Visible=false;FitContent();});}else{if(testMode.Checked&&!Playing)RefreshAudioDevices();testPanel.Visible=settingsOpen&&testMode.Checked;SetBusy(false);FitContent();}};directHid.CheckedChanged+=(s,e)=>ChangeSession(()=>FitContent());
 foreach(var cb in new[]{traditional,fast,priority,conservative,adaptive})cb.CheckedChanged+=(s,e)=>ChangeSession(()=>{});
 retrigger.ValueChanged+=(s,e)=>ChangeSession(()=>{});drumOutput.SelectedIndexChanged+=(s,e)=>{if(!refreshingAudio&&drumOutput.SelectedIndex>=0)ChangeSession(()=>{});};drumVolume.ValueChanged+=(s,e)=>{drumAudio?.SetVolume((int)drumVolume.Value);SaveSettings();};
 devices.SelectedIndexChanged+=(s,e)=>{if(!refreshingDevices&&devices.SelectedIndex>=0)ChangeSession(()=>{});};
 SetBusy(false);
 output.SelectedIndexChanged+=(s,e)=>{if(!refreshingPorts&&output.SelectedItem is string name){ChangeSession(()=>preferred=name);}};
 profilePicker.SelectedIndexChanged+=(s,e)=>{if(!refreshingProfiles&&profilePicker.SelectedIndex>=0)ChangeSession(()=>UpdateProfileButtons());};editProfile.Click+=(s,e)=>EditProfile(false);newProfile.Click+=(s,e)=>EditProfile(true);deleteProfile.Click+=(s,e)=>DeleteProfile();UpdateProfileButtons();
 hid.Click+=(s,e)=>ToggleCapture();mark.Click+=(s,e)=>{if(capture!=null){string label=Microsoft.VisualBasic.Interaction.InputBox("Label the next test (e.g. soft snare)","HID test marker","");if(!String.IsNullOrWhiteSpace(label)){capture.Mark(label.Replace("\r"," ").Replace("\n"," "));AppendLog("Marker: "+label);}}};copy.Click+=(s,e)=>{if(log.TextLength>0)Clipboard.SetText(log.Text);};
 detect.Click+=(s,e)=>{if(standalone.Checked||directHid.Checked)StartPlaying();else BeginDetect();};refresh.Click+=(s,e)=>ChangeSession(()=>{RefreshDevices();if(testMode.Checked)RefreshAudioDevices();if(standalone.Checked)RefreshDrumOutputs();});play.Click+=(s,e)=>StartPlaying();stop.Click+=(s,e)=>StopPlaying();raw.Click+=(s,e)=>{if(devices.SelectedItem==null)return;detecting=false;diagnosing=true;prior="";status.Text="Raw joystick diagnostics: compare soft and hard hits.";};update.Click+=(s,e)=>UpdateApp();
 tick.Interval=15;tick.Tick+=(s,e)=>OnTick();tick.Start();FormClosing+=(s,e)=>{if(operationBusy&&!exitRequested&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;return;}if(!exitRequested&&closeTray.Checked&&e.CloseReason==CloseReason.UserClosing&&!operationBusy&&capture==null){e.Cancel=true;HideToTray();return;}closing=true;requested=false;tray.Visible=false;EndCapture();EndHidPlayback();Bridge.Stop();if(worker!=null)worker.Join(1000);EndTone();EndDrumAudio();SaveSettings();tray.Dispose();trayMenu.Dispose();};ResumeLayout(true);DpiChanged+=(s,e)=>{BeginInvoke(new Action(FitContent));};Shown+=(s,e)=>{FitContent();if(firstRun&&!startupLaunch){RunSetup(true);return;}if(auto.Checked){if(standalone.Checked||directHid.Checked||devices.SelectedItem!=null)StartPlaying();else BeginDetect();}if(startupLaunch)BeginInvoke(new Action(HideToTray));};
 }
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);int enabled=1;try{if(DwmSetWindowAttribute(Handle,20,ref enabled,4)!=0)DwmSetWindowAttribute(Handle,19,ref enabled,4);}catch(DllNotFoundException){}catch(EntryPointNotFoundException){}}
 static readonly Color Canvas=Color.FromArgb(23,25,30), Surface=Color.FromArgb(35,39,47), Ink=Color.FromArgb(231,235,242), Muted=Color.FromArgb(160,170,184), Border=Color.FromArgb(65,73,87);
 void OpenVirtualKit(){
  if(operationBusy||recoveryRunning||capture!=null)return;
  string port=null;if(!standalone.Checked)RefreshMidiPorts();
  if(!standalone.Checked&&output.SelectedItem is string available){
   var choice=MessageBox.Show(this,"Send virtual drum hits to "+available+"?\nYes: MIDI output. No: visual-only testing. Cancel: return.","Virtual kit",MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question);
   if(choice==DialogResult.Cancel)return;if(choice==DialogResult.Yes)port=available;
  }
  bool resume=PausePlayback();operationBusy=true;SetBusy(true);stop.Enabled=false;
  try{if(standalone.Checked)BeginDrumAudio();using var window=new VirtualKitWindow(SelectedProfile,port,drumAudio==null?null:new Action<DrumEvent>(drumAudio.Hit));window.ShowDialog(this);}
  catch(Exception ex){status.Text="Virtual kit: "+ex.Message;AppendLog(status.Text);}
  finally{EndDrumAudio();operationBusy=false;SetBusy(false);RefreshTray();ResumePlayback(resume);}
 }
 void RunSetup(bool first){
  if(operationBusy||recoveryRunning||capture!=null)return;
  bool resume=PausePlayback();operationBusy=true;SetBusy(true);stop.Enabled=false;
  bool accepted=false;
  try{
   using var wizard=new SetupWizard(output.SelectedItem as string??preferred,traditional.Checked,auto.Checked,minimizeTray.Checked,closeTray.Checked,startWindows.Checked,startWindows.Enabled);
   if(wizard.ShowDialog(this)!=DialogResult.OK){status.Text="Setup skipped. Use Setup to configure the bridge later.";return;}
   preferred=wizard.Port;traditional.Checked=wizard.Traditional;auto.Checked=wizard.AutoStart;
   RefreshDevices();
   if(output.Items.Contains(preferred))output.SelectedItem=preferred;
   minimizeTray.Checked=wizard.MinimizeTray;closeTray.Checked=wizard.CloseTray;
   if(startWindows.Enabled)startWindows.Checked=wizard.StartWindows;
   SaveSettings();firstRun=false;accepted=true;status.Text="Setup complete. Select the same MIDI endpoint in your drum software.";
  }catch(Exception ex){status.Text="Setup failed: "+ex.Message;AppendLog(status.Text);}
  finally{operationBusy=false;SetBusy(false);FitContent();if(!accepted)ResumePlayback(resume);}
  if(accepted&&(resume||auto.Checked)){if(standalone.Checked||directHid.Checked)StartPlaying();else BeginDetect();}
 }
 void InitializeTray(){
  initializingTray=true;
  try{startWindows.Checked=WindowsStartup.Enabled;}catch(Exception ex){AppendLog("Startup settings: "+ex.Message);startWindows.Enabled=false;}
  initializingTray=false;
  Icon=Icon.ExtractAssociatedIcon(Environment.ProcessPath)??SystemIcons.Application;tray.Icon=Icon;tray.Text="Stage Tour Drums Bridge";tray.Visible=true;
  trayState.Enabled=false;
  trayMenu.Items.Add(trayState);trayMenu.Items.Add(new ToolStripSeparator());
  trayMenu.Items.Add("Open application",null,(s,e)=>RestoreWindow());
  trayMenu.Items.Add(trayStart);trayMenu.Items.Add(trayStop);
  trayMenu.Items.Add(new ToolStripSeparator());
  var autoStartItem=new ToolStripMenuItem("Start with Windows"){CheckOnClick=true,Checked=startWindows.Checked,Enabled=startWindows.Enabled};
  trayMenu.Items.Add(autoStartItem);
  trayMenu.Items.Add("Exit",null,(s,e)=>{if(operationBusy)return;exitRequested=true;Close();});
  tray.ContextMenuStrip=trayMenu;
  tray.DoubleClick+=(s,e)=>RestoreWindow();
  trayStart.Click+=(s,e)=>{if(!operationBusy&&!requested&&worker==null&&hidPlayback==null&&capture==null){if(latencyTest.Checked)RestoreWindow();else StartPlaying();}};
  trayStop.Click+=(s,e)=>{if(!operationBusy&&capture==null)StopPlaying();};
  trayMenu.Opening+=(s,e)=>RefreshTray();
  trayMenu.BackColor=Surface;trayMenu.ForeColor=Ink;foreach(ToolStripItem item in trayMenu.Items){item.BackColor=Surface;item.ForeColor=Ink;}
  Resize+=(s,e)=>{if(WindowState==FormWindowState.Minimized&&minimizeTray.Checked&&!operationBusy&&capture==null)HideToTray();};
  minimizeTray.CheckedChanged+=(s,e)=>SaveSettings();
  closeTray.CheckedChanged+=(s,e)=>SaveSettings();
  startWindows.CheckedChanged+=(s,e)=>{if(initializingTray)return;try{WindowsStartup.Set(startWindows.Checked);}catch(Exception ex){MessageBox.Show(this,ex.Message,"Windows startup");initializingTray=true;startWindows.Checked=!startWindows.Checked;initializingTray=false;}autoStartItem.Checked=startWindows.Checked;};
  autoStartItem.CheckedChanged+=(s,e)=>{if(startWindows.Checked!=autoStartItem.Checked)startWindows.Checked=autoStartItem.Checked;};
  RefreshTray();
 }
 void HideToTray(){if(closing||operationBusy||capture!=null)return;Hide();tray.Visible=true;RefreshTray();}
 void RestoreWindow(){if(closing)return;Show();WindowState=FormWindowState.Normal;Activate();FitContent();}
 void RefreshTray(){
  string state=operationBusy?"Busy":capture!=null?"Capturing HID":KitActivity.Connected?(latencyTest.Checked?"Audio test active":standalone.Checked?"Standalone drums":"Kit connected"):requested||hidPlayback!=null||worker!=null?"Waiting for input / MIDI":"Stopped";
  string tooltip="Stage Tour Drums Bridge — "+state;
  tooltip=tooltip.Length>63?tooltip.Substring(0,63):tooltip;if(tray.Text!=tooltip)tray.Text=tooltip;
  trayState.Text=state;trayStart.Enabled=!operationBusy&&!requested&&hidPlayback==null&&worker==null&&capture==null;
  trayStop.Enabled=!operationBusy&&capture==null&&(requested||hidPlayback!=null||worker!=null||detecting);
 }
 bool Playing=>requested||hidPlayback!=null||worker!=null||detecting;
 bool PausePlayback(){
  bool resume=Playing;sessionGeneration++;requested=false;detecting=diagnosing=false;
  if(hidPlayback!=null)EndHidPlayback();
  Bridge.Stop();
  if(worker!=null){worker.Join();worker=null;AppendLog(Bridge.Summary);}
  EndTone();EndDrumAudio();SetBusy(false);RefreshTray();return resume;
 }
 void ResumePlayback(bool resume){if(resume&&!closing&&!operationBusy&&capture==null)StartPlaying();}
 void ChangeSession(Action change){
  if(changingSession||operationBusy||capture!=null||closing)return;
  changingSession=true;bool resume=false;
  try{resume=PausePlayback();change();SaveSettings();}
  catch(Exception ex){status.Text=ex.Message;AppendLog(ex.Message);resume=false;}
  finally{changingSession=false;SetBusy(false);ResumePlayback(resume);}
 }
 void StopPlaying(){if(operationBusy)return;PausePlayback();status.Text="Stopped";}

 void ApplyDarkTheme(Control c){
 c.BackColor=Canvas;c.ForeColor=Ink;
 if(c is Button b){b.FlatStyle=FlatStyle.Flat;b.UseVisualStyleBackColor=false;b.BackColor=Surface;b.FlatAppearance.BorderColor=Border;b.FlatAppearance.MouseOverBackColor=Color.FromArgb(52,60,73);b.FlatAppearance.MouseDownBackColor=Color.FromArgb(66,77,92);}
 if(c is TextBox t){t.BackColor=Surface;t.BorderStyle=BorderStyle.FixedSingle;t.Font=new Font("Consolas",10);}
 if(c is CheckBox cb){cb.FlatStyle=FlatStyle.Flat;}
 if(c is ComboBox combo){combo.BackColor=Surface;combo.FlatStyle=FlatStyle.Flat;combo.DrawMode=DrawMode.OwnerDrawFixed;combo.DrawItem+=(sender,e)=>{if(e.Index<0)return;bool selected=(e.State&DrawItemState.Selected)!=0;using(var bg=new SolidBrush(selected?Color.FromArgb(49,70,88):Surface))e.Graphics.FillRectangle(bg,e.Bounds);TextRenderer.DrawText(e.Graphics,combo.GetItemText(combo.Items[e.Index]),combo.Font,e.Bounds,combo.Enabled?Ink:Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis);e.DrawFocusRectangle();};}
 foreach(Control child in c.Controls)ApplyDarkTheme(child);
 }
 MidiProfile SelectedProfile=>profilePicker.SelectedIndex>=0&&profilePicker.SelectedIndex<profiles.Count?profiles[profilePicker.SelectedIndex]:MidiProfile.Default();
 void LoadProfiles(){try{profiles=MidiProfile.Load();}catch(Exception ex){profileLoadFailed=true;AppendLog("Profile library could not be loaded: "+ex.Message);status.Text="Profile library could not be loaded; using original mapping. See Test mode log.";}
 RefreshProfiles(savedProfile);}
 void RefreshProfiles(string selected){refreshingProfiles=true;try{profilePicker.Items.Clear();foreach(var p in profiles)profilePicker.Items.Add(p.Name);int i=profiles.FindIndex(p=>String.Equals(p.Name,selected,StringComparison.OrdinalIgnoreCase));profilePicker.SelectedIndex=Math.Max(0,i);}finally{refreshingProfiles=false;}}
 void UpdateProfileButtons(){bool idle=profilePicker.Enabled&&!profileLoadFailed;newProfile.Enabled=idle;editProfile.Enabled=deleteProfile.Enabled=idle&&profilePicker.SelectedIndex>0;}
 void EditProfile(bool create){if(operationBusy||capture!=null||profileLoadFailed)return;bool resume=PausePlayback();operationBusy=true;SetBusy(true);try{EditProfileCore(create);}finally{operationBusy=false;SetBusy(false);ResumePlayback(resume);}}
 void EditProfileCore(bool create){var source=SelectedProfile.Snapshot();int index=profilePicker.SelectedIndex;if(create)source.Name="Custom "+DateTime.Now.ToString("yyyyMMdd-HHmmss");using var dialog=new ProfileEditor(source);if(dialog.ShowDialog(this)!=DialogResult.OK)return;var p=dialog.Result;if(profiles.Exists(x=>String.Equals(x.Name,p.Name,StringComparison.OrdinalIgnoreCase)&&(create||!ReferenceEquals(x,profiles[index])))){MessageBox.Show(this,"A profile with that name already exists.");return;}var updated=new List<MidiProfile>(profiles);if(create)updated.Add(p);else if(index>0)updated[index]=p;else return;try{MidiProfile.Save(updated);profiles=updated;RefreshProfiles(p.Name);SaveSettings();}catch(Exception ex){MessageBox.Show(this,ex.Message,"Profile save failed");}}
 void DeleteProfile(){if(operationBusy||capture!=null||profileLoadFailed||profilePicker.SelectedIndex<=0)return;bool resume=PausePlayback();operationBusy=true;SetBusy(true);try{DeleteProfileCore();}finally{operationBusy=false;SetBusy(false);ResumePlayback(resume);}}
 void DeleteProfileCore(){int index=profilePicker.SelectedIndex;if(MessageBox.Show(this,"Delete "+profiles[index].Name+"?","Delete profile",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;var updated=new List<MidiProfile>(profiles);updated.RemoveAt(index);try{MidiProfile.Save(updated);profiles=updated;RefreshProfiles(profiles[0].Name);SaveSettings();}catch(Exception ex){MessageBox.Show(this,ex.Message,"Profile save failed");}}
 void StartHidPlayback(){
 if(!latencyTest.Checked&&!standalone.Checked){
  sessionOutput=preferred;RefreshMidiPorts();
  if(Bridge.FindPort(sessionOutput)<0){
   requested=false;SetBusy(false);status.Text="MIDI output unavailable: "+sessionOutput+" — click Initialize MIDI or select an existing output.";return;
  }
  requested=true;
 }
 if(standalone.Checked&&!latencyTest.Checked)requested=true;
 detecting=diagnosing=false;SaveSettings();
 int generation=++sessionGeneration;try{BeginTone();if(standalone.Checked&&!latencyTest.Checked)BeginDrumAudio();hidPlayback=new HidSession(latencyTest.Checked?"":sessionOutput,traditional.Checked,text=>PostUi(()=>{if(generation==sessionGeneration)status.Text=latencyTest.Checked?"Latency test: "+text:text;}),tone==null?null:new Action(tone.Hit),latencyTest.Checked?"":kitIdentity,name=>PostUi(()=>{if(generation==sessionGeneration&&!latencyTest.Checked){kitIdentity=name;SaveSettings();}}),new HidOptions(profile:latencyTest.Checked?MidiProfile.Default():SelectedProfile.Snapshot(),conservative:!latencyTest.Checked&&conservative.Checked,retriggerMs:latencyTest.Checked?0:(int)retrigger.Value,adaptive:!latencyTest.Checked&&adaptive.Checked,leftHanded:!latencyTest.Checked&&leftHanded.Checked),drums:drumAudio==null?null:new Action<DrumEvent>(drumAudio.Hit));SetBusy(true);}
 catch(Exception ex){EndTone();EndDrumAudio();if(standalone.Checked)requested=false;status.Text="Start failed: "+ex.Message.Split('\n')[0];AppendLog(ex.Message);nextRetry=DateTime.UtcNow.AddSeconds(2);SetBusy(requested); }
 }
 async void InitializeMidi(){
  if(operationBusy||recoveryRunning||capture!=null)return;
  PausePlayback();operationBusy=true;recoveryRunning=true;SetBusy(true);stop.Enabled=false;
  status.Text="Initializing Stage Tour Native MIDI output...";
  try{
   string result=await System.Threading.Tasks.Task.Run(()=>SetupWizard.EnsureNativePort());
   if(closing||IsDisposed)return;
   AppendLog("MIDI initialization: "+result);
   // Bounded enumeration only after an explicit button press, never in the idle loop.
   for(int i=0;i<20&&Bridge.FindPort("Stage Tour Native")<0;i++){
    await System.Threading.Tasks.Task.Delay(500);
    if(closing||IsDisposed)return;
   }
   if(Bridge.FindPort("Stage Tour Native")>=0){
    preferred="Stage Tour Native";RefreshMidiPorts();SaveSettings();
    status.Text="Stage Tour Native ready. Click Start to play.";
   }else{
    RefreshMidiPorts();status.Text="MIDI endpoint not visible. "+result+" Click Initialize MIDI or Refresh to retry.";
   }
  }catch(Exception ex){if(!closing&&!IsDisposed){status.Text="MIDI initialization failed: "+ex.Message;AppendLog(status.Text);}}
  finally{recoveryRunning=false;operationBusy=false;if(!closing&&!IsDisposed){SetBusy(false);RefreshTray();FitContent();}}
 }
 void PostUi(Action action){if(closing||IsDisposed)return;try{BeginInvoke(new Action(()=>{if(!closing&&!IsDisposed)action();}));}catch(InvalidOperationException){}}
 void EndHidPlayback(){if(hidPlayback==null)return;hidPlayback.Dispose();AppendLog(hidPlayback.Summary);hidPlayback=null;EndTone();EndDrumAudio();SetBusy(false);}
 SoundPreset SelectedSound(){string selected=soundKit.SelectedItem?.ToString();if(soundKit.SelectedIndex<=0)return null;return customSounds.Find(x=>x.Name==selected)??SoundCatalog.FactoryPresets().FirstOrDefault(x=>x.Name==selected)??(selected=="Big Rusty — Medium"?SoundPreset.Factory("medium"):selected=="Big Rusty — Hard"?SoundPreset.Factory("hard"):null);}
 void UpdateSoundButtons(){editSound.Enabled=soundKit.Enabled&&soundKit.SelectedIndex>0;deleteSound.Enabled=editSound.Enabled&&customSounds.Exists(x=>x.Name==soundKit.SelectedItem?.ToString());}
 void RefreshSoundKits(){refreshingKits=true;try{soundKit.Items.Clear();soundKit.Items.Add("Generated test sounds");if(SoundPack.FullInstalled)soundKit.Items.Add("Big Rusty — Medium");if(SoundPack.Installed||SoundPack.FullInstalled)soundKit.Items.Add("Big Rusty — Hard");foreach(var p in SoundCatalog.FactoryPresets())soundKit.Items.Add(p.Name);foreach(var p in customSounds)soundKit.Items.Add(p.Name);if(soundKit.Items.Contains(chosenSound))soundKit.SelectedItem=chosenSound;else soundKit.SelectedIndex=preferAcoustic&&soundKit.Items.Count>1?1:0;downloadKit.Text="Sound library...";}finally{refreshingKits=false;}UpdateSoundButtons();}
 void EditSound(){
  if(operationBusy||capture!=null)return;
  var source=SelectedSound();if(source==null)return;bool custom=customSounds.Exists(x=>x.Name==source.Name);source=source.Copy();if(!custom)source.Name="Custom "+DateTime.Now.ToString("yyyyMMdd-HHmmss");
  string original=source.Name;bool resume=PausePlayback();operationBusy=true;SetBusy(true);stop.Enabled=false;
  try{using var editor=new SoundEditor(source,(drumOutput.SelectedItem as WasapiTone.Device)?.Id,(int)drumVolume.Value,traditional.Checked,kitIdentity,id=>{kitIdentity=id;SaveSettings();},new HidOptions(conservative:conservative.Checked,retriggerMs:(int)retrigger.Value,adaptive:adaptive.Checked,leftHanded:leftHanded.Checked));if(editor.ShowDialog(this)!=DialogResult.OK)return;var p=editor.Result;
   if(p.Name=="Generated test sounds"||SoundCatalog.Reserved(p.Name)||customSounds.Exists(x=>String.Equals(x.Name,p.Name,StringComparison.OrdinalIgnoreCase)&&(!custom||x.Name!=original)))throw new InvalidOperationException("Choose a unique custom preset name.");
   var next=new List<SoundPreset>(customSounds);if(custom)next.RemoveAll(x=>x.Name==original);next.Add(p);SoundPreset.Save(next);customSounds=next;chosenSound=p.Name;preferAcoustic=true;RefreshSoundKits();SaveSettings();
  }catch(Exception ex){status.Text="Sound preset: "+ex.Message;AppendLog(status.Text);}finally{operationBusy=false;SetBusy(false);FitContent();ResumePlayback(resume);}
 }
 void DeleteSound(){if(operationBusy||capture!=null)return;var p=customSounds.Find(x=>x.Name==soundKit.SelectedItem?.ToString());if(p==null||MessageBox.Show(this,"Delete "+p.Name+"? Imported sounds are retained.","Delete kit",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;ChangeSession(()=>{var next=customSounds.Where(x=>x!=p).ToList();SoundPreset.Save(next);customSounds=next;chosenSound="";RefreshSoundKits();});}
 async void DownloadAcoustic(){
  if(operationBusy||capture!=null)return;
  using var picker=new SoundPackPicker();if(picker.ShowDialog(this)!=DialogResult.OK)return;
  bool wasPlaying=Playing;string oldKit=soundKit.SelectedItem?.ToString()??"";operationBusy=true;SetBusy(true);stop.Enabled=false;
  var failures=new List<string>();string firstNew=null;int installed=0;
  try{
   if(picker.BigRusty){try{status.Text="Downloading Big Rusty...";await SoundPack.Install(message=>PostUi(()=>status.Text=message));firstNew="Big Rusty — Medium";installed++;}catch(Exception ex){failures.Add("Big Rusty: "+ex.Message);}}
   foreach(var pack in picker.Selected){
    try{status.Text="Downloading "+pack.Name+"...";await SoundCatalog.Install(pack,message=>PostUi(()=>status.Text=message));installed++;if(firstNew==null&&pack.FullKit)firstNew=SoundCatalog.FactoryPresets().FirstOrDefault(p=>p.Name.StartsWith(pack.Name+" — "))?.Name;}
    catch(Exception ex){failures.Add(pack.Name+": "+ex.Message);}
   }
   chosenSound=wasPlaying||oldKit!="Generated test sounds"?oldKit:firstNew??oldKit;preferAcoustic=chosenSound!="Generated test sounds";RefreshSoundKits();SaveSettings();
   status.Text=installed+" sound pack(s) installed"+(failures.Count>0?"; "+failures.Count+" failed — see log.":". Select a kit or edit a custom preset.");
   foreach(var error in failures)AppendLog(error);
  }finally{operationBusy=false;if(!closing&&!IsDisposed){SetBusy(false);FitContent();}}
 }
 void RefreshDrumOutputs(){refreshingAudio=true;try{string old=(drumOutput.SelectedItem as WasapiTone.Device)?.Id;drumOutput.Items.Clear();foreach(var d in WasapiTone.Devices(AppendLog))drumOutput.Items.Add(d);for(int i=0;i<drumOutput.Items.Count;i++)if(((WasapiTone.Device)drumOutput.Items[i]).Id==old){drumOutput.SelectedIndex=i;break;}if(drumOutput.SelectedIndex<0&&drumOutput.Items.Count>0)drumOutput.SelectedIndex=0;}finally{refreshingAudio=false;}}
 void BeginDrumAudio(){if(drumAudio!=null)return;if(drumOutput.SelectedItem is not WasapiTone.Device d)throw new InvalidOperationException("Select an audio output.");drumAudio=new WasapiTone.DrumRenderer(d.Id,(int)drumVolume.Value,true,false,SelectedSound());AppendLog(drumAudio.Details);}
 void EndDrumAudio(){if(drumAudio==null)return;drumAudio.Dispose();AppendLog(drumAudio.Summary);drumAudio=null;}
 void RefreshAudioDevices(){
 audioDevice.Items.Clear();
 try{if(audioEngine.SelectedIndex==0){foreach(var d in LatencyTone.Devices())audioDevice.Items.Add(d);}else{foreach(var d in WasapiTone.Devices(message=>{status.Text=message;AppendLog(message);}))audioDevice.Items.Add(d);}if(audioDevice.Items.Count>0)audioDevice.SelectedIndex=0;}
 catch(Exception ex){status.Text="Audio enumeration failed: "+ex.Message;AppendLog(status.Text);}
 }
 void BeginTone(){
 if(!testMode.Checked||!latencyTest.Checked)return;
 if(audioEngine.SelectedIndex==0){if(audioDevice.SelectedItem is not LatencyTone.Device d)throw new Exception("Select test audio output.");tone=new LatencyTone(d.Id,(int)toneVolume.Value);}
 else{
 if(audioDevice.SelectedItem is not WasapiTone.Device endpoint)throw new Exception("Select WASAPI output.");
 if(audioEngine.SelectedIndex==3&&MessageBox.Show(this,"Exclusive mode may temporarily prevent other applications from using this output. Close SD3 first. Continue?","Exclusive audio test",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)throw new Exception("Exclusive test cancelled.");
 tone=new WasapiTone(endpoint.Id,audioEngine.SelectedIndex,(int)toneVolume.Value,(int)queuePeriods.Value,stereoTest.Checked,rawAudio.Checked);
 }
 AppendLog("--- Audio test: "+audioDevice.SelectedItem+" | "+audioEngine.SelectedItem+" | "+(directHid.Checked?"Direct HID":fast.Checked?"Fast":"Balanced")+" | amplitude "+toneVolume.Value+"% ---");AppendLog(tone.Details);
 }
 void EndTone(){if(tone==null)return;tone.Dispose();AppendLog(tone.Diagnostics);AppendLog("Test tones submitted: "+tone.Played+"; skipped while previous tone active: "+tone.Skipped);tone=null;}
 void AppendLog(string text){if(log.TextLength>24000)log.Clear();log.AppendText(text+Environment.NewLine);}
 async void ReplayCapture(){if(requested||worker!=null||hidPlayback!=null||capture!=null)return;using var picker=new OpenFileDialog{Filter="HID captures (*.csv)|*.csv",InitialDirectory=MidiProfile.Folder,Title="Replay HID capture (no MIDI)"};if(picker.ShowDialog(this)!=DialogResult.OK)return;string path=picker.FileName;int filter=(int)retrigger.Value;detecting=diagnosing=false;operationBusy=true;SetBusy(true);stop.Enabled=false;try{string report=await System.Threading.Tasks.Task.Run(()=>HidReplay.Compare(path,filter));if(!closing){AppendLog(report);status.Text="Replay complete — see diagnostic log.";}}catch(Exception ex){if(!closing){status.Text="Replay failed: "+ex.Message;AppendLog(status.Text);}}finally{operationBusy=false;if(!closing)SetBusy(false);}}
 void ToggleCapture(){
 if(worker!=null||hidPlayback!=null)return;
 if(capture!=null){EndCapture();return;}
 detecting=diagnosing=false;
 if(MessageBox.Show(this,"Capture raw reports from joystick/gamepad devices? Disconnect unrelated game controllers first. The log stays local until you share it.","HID diagnostics",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
 try{capture=new HidCapture(text=>AppendLog(text));SetBusy(true);hid.Enabled=true;mark.Enabled=true;stop.Enabled=false;hid.Text="Stop HID";FitContent();status.Text="Capturing raw HID reports (no MIDI playback).";AppendLog("Capture file: "+capture.FilePath);}
 catch(Exception ex){status.Text=ex.Message;}
 }
 void EndCapture(){if(capture==null)return;string path=capture.FilePath;capture.Dispose();capture=null;hid.Text="Capture HID";mark.Enabled=false;SetBusy(false);FitContent();status.Text="HID capture saved.";AppendLog("Saved: "+path);}
 int Dip(int value)=>(int)Math.Round(value*DeviceDpi/96.0);
 void FitContent(){
 if(!IsHandleCreated||WindowState!=FormWindowState.Normal)return;
 SizeControlRows(panel);
 panel.AutoScrollPosition=Point.Empty;panel.PerformLayout();
 var work=Screen.FromControl(this).WorkingArea;
 int chrome=Height-ClientSize.Height;
 int available=Math.Max(1,work.Height-chrome);
 if(testMode.Checked){log.Height=Dip(210);testPanel.PerformLayout();panel.PerformLayout();}
 int preferredHeight=panel.Padding.Vertical;
 foreach(Control child in panel.Controls)if(child.Visible)preferredHeight+=child.Height+child.Margin.Vertical;
 if(testMode.Checked&&preferredHeight+Dip(8)>available){int reduction=Math.Min(log.Height-Dip(90),preferredHeight+Dip(8)-available);if(reduction>0){log.Height-=reduction;testPanel.PerformLayout();panel.PerformLayout();preferredHeight=panel.Padding.Vertical;foreach(Control child in panel.Controls)if(child.Visible)preferredHeight+=child.Height+child.Margin.Vertical;}}
 int desired=Math.Min(available,Math.Max(1,preferredHeight+Dip(8)));
 panel.AutoScroll=true;
 ClientSize=new Size(Math.Min(Math.Max(ClientSize.Width,Dip(690)),Math.Max(1,work.Width-(Width-ClientSize.Width))),desired);
 if(Bottom>work.Bottom)Top=Math.Max(work.Top,work.Bottom-Height);
 if(Top<work.Top)Top=work.Top;
 panel.PerformLayout();
 }
 void SizeControlRows(FlowLayoutPanel parent){
  parent.SuspendLayout();
  try{
   foreach(Control child in parent.Controls){
    if(child is not FlowLayoutPanel row)continue;
    if(row==testPanel||row==settingsPanel){SizeControlRows(row);continue;}
    if(row.Controls.Contains(settingsButton)){foreach(Control c in row.Controls)if(c is Label heading){heading.AutoSize=true;heading.MinimumSize=Size.Empty;heading.MaximumSize=Size.Empty;}settingsButton.AutoSize=true;continue;}
    row.SuspendLayout();
    try{
     bool actions=row.Controls.Contains(play);
     int height=Dip(actions?34:30);
     foreach(Control c in row.Controls){
      if(c is VolumeSlider slider)slider.Height=slider.RequiredHeight;
      if(c is ComboBox||c is NumericUpDown||c is VolumeSlider)height=Math.Max(height,c.Height);
     }
     foreach(Control c in row.Controls){
      if(c is Button b){
       b.AutoSize=false;b.MinimumSize=Size.Empty;b.MaximumSize=Size.Empty;b.Padding=Padding.Empty;
       int textWidth=TextRenderer.MeasureText(b.Text,b.Font,Size.Empty,TextFormatFlags.SingleLine|TextFormatFlags.NoPadding).Width;
       b.Size=new Size(Math.Max(Dip(actions?76:52),textWidth+Dip(actions?28:20)),height);
      }else if(c is Label label){label.AutoSize=false;label.Size=new Size(Dip(92),height);}
      int offset=Math.Max(0,(height-c.Height)/2);
      c.Margin=new Padding(Dip(3),Dip(3)+offset,Dip(3),Dip(3)+Math.Max(0,height-c.Height-offset));
     }
    }finally{row.ResumeLayout(true);}
   }
  }finally{parent.ResumeLayout(true);}
 }
 void Row(FlowLayoutPanel panel,string title,params Control[] controls){
  var row=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=false};
  var label=new Label{Text=title,Width=92,Height=30,TextAlign=ContentAlignment.MiddleLeft};
  row.Controls.Add(label);
  foreach(var c in controls){if(c is Button b){b.AutoSize=false;b.Size=new Size(76,30);b.Padding=Padding.Empty;}row.Controls.Add(c);}
  panel.Controls.Add(row);
 }
 string preferred="Stage Tour Native"; uint savedId=0;
 void LoadSettings(){try{if(!File.Exists(settings))return;var a=File.ReadAllLines(settings);if(a.Length>=5){UInt32.TryParse(a[0],out savedId);preferred=String.IsNullOrWhiteSpace(a[1])?"Stage Tour Native":a[1];traditional.Checked=a[2]=="1";fast.Checked=a[3]=="1";auto.Checked=a[4]=="1";priority.Checked=a.Length>5&&a[5]=="1";directHid.Checked=a.Length<7||a[6]=="1";kitIdentity=a.Length>7?a[7]:"";savedProfile=a.Length>8?a[8]:"Stage Tour / SD3";conservative.Checked=a.Length>9&&a[9]=="1";if(a.Length>10&&int.TryParse(a[10],out int ms))retrigger.Value=Math.Clamp(ms,0,50);minimizeTray.Checked=a.Length>11&&a[11]=="1";closeTray.Checked=a.Length>12&&a[12]=="1";standalone.Checked=a.Length>14&&a[14]=="1";if(a.Length>15&&int.TryParse(a[15],out int vol))drumVolume.Value=Math.Clamp(vol,0,100);preferAcoustic=a.Length<17||a[16]=="1";chosenSound=a.Length>17?a[17]:"";doubleKick.Checked=a.Length>18&&a[18]=="1";adaptive.Checked=a.Length<20||a[19]=="1";leftHanded.Checked=a.Length>20&&a[20]=="1";}}catch{}}
 void SaveSettings(){try{Directory.CreateDirectory(Path.GetDirectoryName(settings));File.WriteAllLines(settings,new[]{devices.SelectedItem==null?savedId.ToString():devices.SelectedItem.ToString(),preferred,traditional.Checked?"1":"0",fast.Checked?"1":"0",auto.Checked?"1":"0",priority.Checked?"1":"0",directHid.Checked?"1":"0",kitIdentity,SelectedProfile.Name,conservative.Checked?"1":"0",retrigger.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),minimizeTray.Checked?"1":"0",closeTray.Checked?"1":"0","0",standalone.Checked?"1":"0",drumVolume.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),preferAcoustic?"1":"0",chosenSound,doubleKick.Checked?"1":"0",adaptive.Checked?"1":"0",leftHanded.Checked?"1":"0"});}catch(Exception ex){log.AppendText("Settings: "+ex.Message+Environment.NewLine);}}
 void RefreshDevices(){if(worker!=null||capture!=null)return;refreshingDevices=true;try{detecting=diagnosing=false;object current=devices.SelectedItem;devices.Items.Clear();foreach(uint id in Bridge.Devices())devices.Items.Add(id);if(current!=null&&devices.Items.Contains(current))devices.SelectedItem=current;else if(devices.Items.Contains(savedId))devices.SelectedItem=savedId;else if(devices.Items.Count>0)devices.SelectedIndex=0;
 RefreshMidiPorts();}finally{refreshingDevices=false;}}
 void RefreshMidiPorts(){
  refreshingPorts=true;try{
   output.Items.Clear();foreach(string name in new[]{"Stage Tour Native","Stage Tour Drums"})if(Bridge.FindPort(name)>=0)output.Items.Add(name);
   if(output.Items.Contains(preferred))output.SelectedItem=preferred;else output.SelectedIndex=-1;
  }finally{refreshingPorts=false;}
 }
 void BeginDetect(){if(worker!=null||capture!=null)return;RefreshDevices();baseline.Clear();foreach(uint id in Bridge.Devices())baseline[id]=Bridge.ReadButtons(id);detecting=true;deadline=DateTime.UtcNow.AddSeconds(15);status.Text="Hit the red snare to identify your kit (15 seconds).";}
 void StartPlaying(){if(operationBusy||recoveryRunning||worker!=null||capture!=null||hidPlayback!=null)return;if(standalone.Checked||directHid.Checked){StartHidPlayback();return;}if(!latencyTest.Checked){RefreshMidiPorts();if(output.SelectedItem==null){status.Text="MIDI output unavailable. Click Initialize MIDI or select an existing output.";return;}}if(devices.SelectedItem==null){status.Text="No controller. Connect your kit and click Refresh.";return;}detecting=diagnosing=false;SaveSettings();Bridge.BoostPriority=priority.Checked;try{BeginTone();worker=Bridge.Start((uint)devices.SelectedItem,output.SelectedItem as string??"",traditional.Checked,fast.Checked,tone==null?null:new Action(tone.Hit),latencyTest.Checked?MidiProfile.Default():SelectedProfile.Snapshot());status.Text=tone!=null?"Latency test: strike red snare":"Playing";SetBusy(true);}catch(Exception ex){EndTone();status.Text=ex.Message.Split('\n')[0];AppendLog(ex.Message);}}
 void SetOptimisedControls(bool idle){queuePeriods.Enabled=stereoTest.Enabled=rawAudio.Enabled=idle&&latencyTest.Checked&&audioEngine.SelectedIndex==4;}
 void SetBusy(bool busy){
  bool locked=operationBusy||recoveryRunning||capture!=null||closing;
  bool active=Playing;
  foreach(Control c in new Control[]{devices,output,traditional,fast,auto,priority,directHid,play,detect,refresh,update,profilePicker,conservative,adaptive,retrigger,setup,initializeMidi,virtualKit,standalone,drumOutput,drumVolume,soundKit,downloadKit,editSound,deleteSound})c.Enabled=!locked;
  play.Enabled=detect.Enabled=!locked&&!active;
  stop.Enabled=!locked&&active;
  output.Enabled=initializeMidi.Enabled=profilePicker.Enabled=!locked&&!standalone.Checked;
  directHid.Enabled=!locked&&!standalone.Checked;
  fast.Visible=priority.Visible=!directHid.Checked&&!standalone.Checked;
  fast.Enabled=priority.Enabled=devices.Enabled=!locked&&!directHid.Checked&&!standalone.Checked;
  adaptive.Enabled=conservative.Enabled=retrigger.Enabled=!locked&&(standalone.Checked||directHid.Checked);
  drumOutput.Enabled=drumVolume.Enabled=soundKit.Enabled=!locked&&standalone.Checked;
  downloadKit.Enabled=!locked&&standalone.Checked;
  doubleKick.Enabled=leftHanded.Enabled=!locked&&(standalone.Checked||directHid.Checked)&&!latencyTest.Checked;kitView.LeftHanded=leftHanded.Checked&&(standalone.Checked||directHid.Checked)&&!latencyTest.Checked;kitView.Invalidate();
  drumOutput.Parent.Visible=drumVolume.Parent.Visible=soundKit.Parent.Visible=editSound.Parent.Visible=standalone.Checked;
  output.Parent.Visible=profilePicker.Parent.Visible=!standalone.Checked;
  settingsButton.Enabled=!locked;UpdateProfileButtons();UpdateSoundButtons();
  bool diagnosticsIdle=!locked&&!active;
  foreach(Control c in new Control[]{raw,hid,latencyTest,forget,replay})c.Enabled=diagnosticsIdle;
  testMode.Enabled=!locked&&(!active||!latencyTest.Checked);
  audioEngine.Enabled=audioDevice.Enabled=toneVolume.Enabled=diagnosticsIdle&&latencyTest.Checked;SetOptimisedControls(diagnosticsIdle);
 }

 long nextTrayRefresh;
 void OnTick(){
 long trayNow=Environment.TickCount64;if(trayNow>=nextTrayRefresh){nextTrayRefresh=trayNow+500;RefreshTray();}
 if(Visible&&WindowState!=FormWindowState.Minimized)kitView.RefreshActivity();
 if(hidPlayback!=null){if(drumAudio?.Error is string audioError){requested=false;EndHidPlayback();status.Text="Audio stopped: "+audioError;return;}count.Text="Hits: "+Interlocked.Read(ref Bridge.HitCount);if(hidPlayback.IsDisposed){AppendLog(hidPlayback.Summary);hidPlayback.Dispose();hidPlayback=null;EndTone();EndDrumAudio();nextRetry=DateTime.UtcNow.AddSeconds(2);SetBusy(requested);}return;}
 if(requested&&!closing&&!operationBusy&&!recoveryRunning&&(standalone.Checked||directHid.Checked)&&DateTime.UtcNow>=nextRetry){StartHidPlayback();return;}
 if(worker!=null){count.Text="Hits: "+Interlocked.Read(ref Bridge.HitCount);if(!worker.IsAlive){worker=null;EndTone();SetBusy(false);status.Text=String.IsNullOrEmpty(Bridge.Error)?"Stopped":Bridge.Error;log.AppendText(Bridge.Summary+Environment.NewLine);}return;}
 if(detecting){foreach(uint id in Bridge.Devices()){uint now=Bridge.ReadButtons(id);uint before;baseline.TryGetValue(id,out before);baseline[id]=now;if((now&2)!=0&&(before&2)==0){detecting=false;refreshingDevices=true;try{if(!devices.Items.Contains(id))devices.Items.Add(id);devices.SelectedItem=id;}finally{refreshingDevices=false;}status.Text="Snare detected on joystick "+id;SaveSettings();if(auto.Checked)StartPlaying();return;}}if(DateTime.UtcNow>=deadline){detecting=false;status.Text="No snare detected. Check power, USB and PC 2 mode, then retry.";}}
 if(diagnosing&&devices.SelectedItem!=null){string state=Bridge.RawState((uint)devices.SelectedItem);if(state!=prior){prior=state;if(log.TextLength>18000)log.Clear();log.AppendText(state+Environment.NewLine);}}
 }
 async void UpdateApp(){
 if(operationBusy||capture!=null||recoveryRunning)return;
 bool resume=Playing;SaveSettings();operationBusy=true;SetBusy(true);stop.Enabled=false;
 bool restarting=false;
 try{restarting=await DesktopUpdater.Check(this,text=>status.Text=text,()=>PausePlayback());if(restarting){exitRequested=true;Close();}}
 catch(Exception ex){status.Text="Update failed: "+ex.Message;}
 finally{operationBusy=false;if(!restarting&&!IsDisposed){SetBusy(false);if(resume&&!Playing)ResumePlayback(true);}}
 }
}
