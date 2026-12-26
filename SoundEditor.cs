using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;
using System.Linq;

internal sealed class SoundEditor:Form {
 readonly SoundPreset preset;
 readonly ComboBox[] samples=new ComboBox[10];
 readonly VolumeSlider[] volumes=new VolumeSlider[10];
 readonly VolumeSlider[] pans=new VolumeSlider[10],pitches=new VolumeSlider[10];
 readonly TextBox name=new TextBox();
 readonly Label feedback=new Label();
 readonly ToolTip tips=new ToolTip();
 readonly Panel viewport=new BufferedPanel(),canvas=new BufferedPanel();
 readonly TableLayoutPanel shell=new BufferedTable();
 readonly Panel[] cymbals=new Panel[3],pads=new Panel[4],pedals=new Panel[2];
 readonly string endpoint;readonly int master;
 WasapiTone.DrumRenderer preview;
 HidSession previewInput;
 readonly bool traditional,conservative,adaptive;readonly int retriggerMs;readonly string identity;readonly Action<string> remember;
 readonly System.Windows.Forms.Timer edits=new System.Windows.Forms.Timer{Interval=45},health=new System.Windows.Forms.Timer{Interval=500};
 readonly int[] revisions=new int[10];readonly bool[] dirty=new bool[10];
 bool ending,preparing;string inputStatus="";

 bool loading,arranging,layoutQueued;
 readonly Action<int>[] placeGroups=new Action<int>[10];
 readonly Action<int>[] placeCards=new Action<int>[9];
 int cardCount;
 int laidWidth=-1,laidDpi=-1;
 static readonly Color Surface=Color.FromArgb(35,39,47);
 static string BoundsFile=>Path.Combine(SoundPack.Root,"editor-window.txt");
 internal SoundPreset Result=>preset.Copy();
 internal SoundEditor(SoundPreset source,string endpoint,int master,bool traditional,string identity,Action<string> remember,bool conservative,int retriggerMs,bool adaptive){
  preset=source.Copy();this.endpoint=endpoint;this.master=master;this.traditional=traditional;this.identity=identity;this.remember=remember;this.conservative=conservative;this.adaptive=adaptive;this.retriggerMs=retriggerMs;
  SuspendLayout();SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);
  Text="Custom drum kit";StartPosition=FormStartPosition.Manual;AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
  BackColor=Color.FromArgb(23,25,30);ForeColor=Color.FromArgb(231,235,242);Font=new Font("Segoe UI",10);
  shell.Dock=DockStyle.Fill;shell.ColumnCount=1;shell.RowCount=3;shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
  shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
  var top=new BufferedTable{Dock=DockStyle.Fill,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=4,RowCount=1,Padding=new Padding(8)};
  top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
  top.Controls.Add(new Label{Text="Kit name",AutoSize=true,Anchor=AnchorStyles.Left},0,0);
  name.Text=preset.Name;name.Dock=DockStyle.Fill;Style(name);top.Controls.Add(name,1,0);
  var save=Button("Save preset");var cancel=Button("Cancel");
  top.Controls.Add(save,2,0);top.Controls.Add(cancel,3,0);
  viewport.Dock=DockStyle.Fill;viewport.AutoScroll=true;viewport.Margin=Padding.Empty;canvas.Location=Point.Empty;viewport.Controls.Add(canvas);
  feedback.AutoSize=true;feedback.Margin=new Padding(12,5,12,8);feedback.Text="Opening live preview...";
  shell.Controls.Add(top,0,0);shell.Controls.Add(viewport,0,1);shell.Controls.Add(feedback,0,2);Controls.Add(shell);
  cymbals[0]=Card("Hi-hat",Color.Gold,0,2,8);cymbals[1]=Card("Crash",Color.DodgerBlue,0,3);cymbals[2]=Card("Ride",Color.MediumSeaGreen,0,4);
  pads[0]=Card("Snare",Color.IndianRed,1,0);pads[1]=Card("Tom 1",Color.Gold,1,5);pads[2]=Card("Tom 2",Color.DodgerBlue,1,6);pads[3]=Card("Tom 3",Color.MediumSeaGreen,1,7);
  pedals[0]=Card("Hi-hat pedal / Kick 2",Color.Gold,2,9);pedals[1]=Card("Kick",Color.Silver,2,1);
  foreach(var card in cymbals.Concat(pads).Concat(pedals))canvas.Controls.Add(card);
  save.Click+=(s,e)=>{try{preset.Name=name.Text.Trim();preset.Validate();foreach(var slot in preset.Slots)if(!File.Exists(slot.File))throw new FileNotFoundException("Missing sample: "+slot.File);DialogResult=DialogResult.OK;Close();}catch(Exception ex){feedback.Text=ex.Message;}};
  cancel.Click+=(s,e)=>Close();FormClosed+=(s,e)=>{StopPreview();tips.Dispose();};
  FormClosing+=(s,e)=>{StopPreview();RememberBounds();};
  viewport.SizeChanged+=(s,e)=>QueueLayout();
  DpiChanged+=(s,e)=>BeginInvoke(new Action(()=>{laidDpi=-1;FitWindow(false);ArrangeCards();}));
  edits.Tick+=(s,e)=>ProcessEdits();health.Tick+=(s,e)=>CheckPreview();
  Shown+=(s,e)=>{FitWindow(true);ArrangeCards();BeginInvoke(new Action(StartPreview));};
  RefreshSlots();ResumeLayout(true);
 }
 int Dip(int n)=>Math.Max(1,(int)Math.Round(n*DeviceDpi/96.0));
 Panel Card(string title,Color accent,int shape,params int[] indices){
  int cardIndex=cardCount++;var card=new BufferedPanel{BackColor=Surface};
  var visual=new InstrumentGlyph(title,accent,shape){Cursor=Cursors.Hand};visual.Click+=(s,e)=>Audition(indices[0]);tips.SetToolTip(visual,"Preview "+SoundPreset.Labels[indices[0]]);card.Controls.Add(visual);
  var groups=new Panel[indices.Length];
  for(int j=0;j<indices.Length;j++){int i=indices[j];var group=new BufferedPanel();groups[j]=group;card.Controls.Add(group);
   var label=new Label{Text=indices.Length==2?SoundPreset.Labels[i]:"Sample",AutoSize=true,ForeColor=accent};group.Controls.Add(label);
   var combo=new StableDarkComboBox{DropDownStyle=ComboBoxStyle.DropDownList,DisplayMember="Label",MaxDropDownItems=20,IntegralHeight=true};Style(combo);samples[i]=combo;group.Controls.Add(combo);
   combo.SelectedIndexChanged+=(s,e)=>{if(!loading&&combo.SelectedItem is Choice choice){preset.Slots[i].File=choice.Path;tips.SetToolTip(combo,choice.Label);Changed(i);}};
   combo.DropDown+=(s,e)=>{int width=combo.Width;foreach(Choice choice in combo.Items)width=Math.Max(width,TextRenderer.MeasureText(choice.Label,combo.Font).Width+Dip(40));combo.DropDownWidth=Math.Min(width,Math.Max(combo.Width,Screen.FromControl(combo).WorkingArea.Width-Dip(40)));};
   VolumeSlider Number(int min,int max,VolumeSlider.Display format,string title){var n=new VolumeSlider{Minimum=min,Maximum=max,Format=format,AccessibleName=SoundPreset.Labels[i]+" "+title};Style(n);group.Controls.Add(n);return n;}
   volumes[i]=new VolumeSlider{Maximum=150,Value=100,AccessibleName=SoundPreset.Labels[i]+" volume"};Style(volumes[i]);group.Controls.Add(volumes[i]);pitches[i]=Number(-12,12,VolumeSlider.Display.Semitones,"pitch");pans[i]=Number(-100,100,VolumeSlider.Display.Pan,"pan");
   var vl=new Label{Text="Volume",AutoSize=true};var pl=new Label{Text="Pitch",AutoSize=true};var pn=new Label{Text="Pan",AutoSize=true};
   group.Controls.Add(vl);group.Controls.Add(pl);group.Controls.Add(pn);
   volumes[i].ValueChanged+=(s,e)=>{if(!loading){preset.Slots[i].Volume=(int)volumes[i].Value;Changed(i);}};
   pitches[i].ValueChanged+=(s,e)=>{if(!loading){preset.Slots[i].Pitch=(int)pitches[i].Value;Changed(i);}};
   pans[i].ValueChanged+=(s,e)=>{if(!loading){preset.Slots[i].Pan=(int)pans[i].Value;Changed(i);}};
   var hear=Button("Preview");var import=Button("Import");var reset=Button("Reset");
   group.Controls.Add(hear);group.Controls.Add(import);group.Controls.Add(reset);
   hear.Click+=(s,e)=>Audition(i);
   import.Click+=(s,e)=>{using var f=new OpenFileDialog{Filter="WAV audio (*.wav)|*.wav"};if(f.ShowDialog(this)!=DialogResult.OK)return;try{preset.Slots[i].File=SoundPreset.Import(f.FileName);RefreshSlots();Changed(i);}catch(Exception ex){feedback.Text=ex.Message;}};
   reset.Click+=(s,e)=>{preset.Slots[i]=SoundPreset.Factory("medium").Slots[i];RefreshSlots();Changed(i);};
   placeGroups[i]=w=>{
    // One shared set of metrics drives both parent height and child bounds.
    var m=Metrics();int gap=m.Gap,col=(w-gap*2)/3;
    label.SetBounds(0,0,w,m.Label);combo.SetBounds(0,m.Label+gap,w,m.Combo);
    int y=m.Label+gap+m.Combo+gap;
    vl.SetBounds(0,y,col,m.Label);pl.SetBounds(col+gap,y,col,m.Label);pn.SetBounds(2*(col+gap),y,w-2*(col+gap),m.Label);
    y+=m.Label+gap;
    volumes[i].SetBounds(0,y,col,m.Field);pitches[i].SetBounds(col+gap,y,col,m.Field);pans[i].SetBounds(2*(col+gap),y,w-2*(col+gap),m.Field);
    y+=m.Field+gap;
    Button[] buttons={hear,import,reset};
    for(int k=0;k<3;k++)buttons[k].SetBounds(k*(col+gap),y,k==2?w-2*(col+gap):col,m.Button);
   };
  }
  placeCards[cardIndex]=width=>{
   int pad=Dip(8),w=width-2*pad;var m=Metrics();
   card.SuspendLayout();
   try{
    visual.SetBounds(pad,pad,w,m.Glyph);
    int y=pad+m.Glyph+m.Gap;
    for(int j=0;j<groups.Length;j++){
     var group=groups[j];group.SuspendLayout();
     try{group.SetBounds(pad,y,w,m.Group);placeGroups[indices[j]](w);}finally{group.ResumeLayout(false);}
     y+=m.Group+m.Gap;
    }
   }finally{card.ResumeLayout(false);}
  };
  return card;
 }
 // Measure native controls after DPI/font scaling, never reuse Button.PreferredSize.Height
 // after assigning a large width: it can retain an earlier size and clip the next layout.
 EditorMetrics Metrics(){
  int label=Math.Max(Dip(17),TextRenderer.MeasureText("Volume",Font).Height);
  int combo=Math.Max(Dip(24),samples.Where(c=>c!=null).Select(c=>c.PreferredHeight).DefaultIfEmpty(0).Max());
  int field=Math.Max(Dip(48),volumes.Concat(pitches).Concat(pans).Where(c=>c!=null).Select(c=>c.RequiredHeight).DefaultIfEmpty(0).Max());
  int button=Math.Max(Dip(26),TextRenderer.MeasureText("Preview",Font).Height+Dip(8));
  return new EditorMetrics(Dip(5),label,combo,field,button,Dip(34),Dip(8));
 }
 int CardHeight(int slots)=>Metrics().Card(slots);
 void QueueLayout(){
  if(layoutQueued||!IsHandleCreated||IsDisposed)return;layoutQueued=true;
  BeginInvoke(new Action(()=>{layoutQueued=false;if(!IsDisposed)ArrangeCards();}));
 }
 void ArrangeCards(){
  if(arranging||samples[0]==null||!IsHandleCreated)return;
  arranging=true;
  try{
   var m=Metrics();int gap=Dip(10),minWidth=Dip(1120);
   // Reserve scrollbar width only if the content cannot fit vertically.
   int height=gap*4+m.Card(2)+m.Card(1)*2;
   int available=viewport.ClientSize.Width-(height>viewport.ClientSize.Height&&!viewport.VerticalScroll.Visible?SystemInformation.VerticalScrollBarWidth:0);
   int width=Math.Max(minWidth,available-Dip(2));
   if(width==laidWidth&&DeviceDpi==laidDpi&&canvas.Height==height)return;
   laidWidth=width;laidDpi=DeviceDpi;
   viewport.SuspendLayout();canvas.SuspendLayout();
   try{
    canvas.Size=new Size(width,height);viewport.AutoScrollMinSize=canvas.Size;
    int usable=width-gap*2,y=gap,cw=(usable-gap*2)/3;
    for(int i=0;i<3;i++){cymbals[i].SetBounds(gap+i*(cw+gap),y,cw,i==0?m.Card(2):m.Card(1));placeCards[i](cw);}
    y+=m.Card(2)+gap;int pw=(usable-gap*3)/4;
    for(int i=0;i<4;i++){pads[i].SetBounds(gap+i*(pw+gap),y,pw,m.Card(1));placeCards[3+i](pw);}
    y+=m.Card(1)+gap;int pedalWidth=Math.Min(cw,(usable-gap)/2),start=(width-2*pedalWidth-gap)/2;
    for(int i=0;i<2;i++){pedals[i].SetBounds(start+i*(pedalWidth+gap),y,pedalWidth,m.Card(1));placeCards[7+i](pedalWidth);}
   }finally{canvas.ResumeLayout(false);viewport.ResumeLayout(false);}
   canvas.Invalidate();
  }finally{arranging=false;}
 }
 void FitWindow(bool restore){
  var screen=restore&&Owner!=null?Screen.FromControl(Owner):Screen.FromControl(this);var work=screen.WorkingArea;
  int chromeW=Width-ClientSize.Width,chromeH=Height-ClientSize.Height;
  int desiredW=Dip(1220),desiredH=CardHeight(2)+2*CardHeight(1)+Dip(40)+Math.Max(Dip(46),shell.GetControlFromPosition(0,0).PreferredSize.Height)+feedback.PreferredHeight+Dip(20);
  Rectangle target=new Rectangle(work.Left+(work.Width-desiredW-chromeW)/2,work.Top+(work.Height-desiredH-chromeH)/2,desiredW+chromeW,desiredH+chromeH);
  if(restore){try{var a=File.ReadAllText(BoundsFile).Split(',');if(a.Length==5&&int.TryParse(a[0],out int x)&&int.TryParse(a[1],out int y)&&int.TryParse(a[2],out int w)&&int.TryParse(a[3],out int h)&&int.TryParse(a[4],out int dpi)&&dpi>0){var saved=new Rectangle(x,y,w,h);if(Screen.AllScreens.Any(sc=>sc.WorkingArea.IntersectsWith(saved))){work=Screen.FromRectangle(saved).WorkingArea;target=new Rectangle(x,y,(int)Math.Round(w*(double)DeviceDpi/dpi),(int)Math.Round(h*(double)DeviceDpi/dpi));}}}catch{}}
  else target=Bounds;
  MinimumSize=new Size(Math.Min(Dip(720),work.Width),Math.Min(Dip(450),work.Height));
  target.Width=Math.Clamp(Math.Max(target.Width,Math.Min(desiredW+chromeW,work.Width)),MinimumSize.Width,work.Width);target.Height=Math.Clamp(Math.Max(target.Height,Math.Min(desiredH+chromeH,work.Height)),MinimumSize.Height,work.Height);
  target.X=Math.Clamp(target.X,work.Left,work.Right-target.Width);target.Y=Math.Clamp(target.Y,work.Top,work.Bottom-target.Height);
  if(WindowState==FormWindowState.Normal)Bounds=target;
 }
 void RememberBounds(){try{var r=WindowState==FormWindowState.Normal?Bounds:RestoreBounds;Directory.CreateDirectory(SoundPack.Root);File.WriteAllText(BoundsFile,string.Join(",",r.X,r.Y,r.Width,r.Height,DeviceDpi));}catch{}}
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);int enabled=1;try{if(DwmSetWindowAttribute(Handle,20,ref enabled,4)!=0)DwmSetWindowAttribute(Handle,19,ref enabled,4);}catch(DllNotFoundException){}catch(EntryPointNotFoundException){}}
 DarkButton Button(string text){var b=new DarkButton{Text=text,AutoSize=false,FlatStyle=FlatStyle.Flat,Height=27,Width=110};Style(b);return b;}
 void Style(Control c){c.BackColor=Color.FromArgb(44,49,58);c.ForeColor=ForeColor;}
 sealed class InstrumentGlyph:Control{
  readonly string title;readonly Color accent;readonly int shape;
  internal InstrumentGlyph(string title,Color accent,int shape){this.title=title;this.accent=accent;this.shape=shape;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);AccessibleName="Preview "+title;}
  protected override void OnPaint(PaintEventArgs e){
   base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Parent?.BackColor??Surface);
   float d=DeviceDpi/96f,x=6*d,y=1*d;using var pen=new Pen(accent,2*d);using var fill=new SolidBrush(Color.FromArgb(45,accent));using var inner=new Pen(Color.FromArgb(120,accent),d);
   var r=new RectangleF(x,y+4*d,shape==0?52*d:shape==1?34*d:28*d,shape==0?20*d:26*d);
   if(shape==2){g.FillRectangle(fill,r);g.DrawRectangle(pen,r.X,r.Y,r.Width,r.Height);for(int j=1;j<=3;j++)g.DrawLine(inner,r.Left+4*d,r.Top+j*8*d,r.Right-4*d,r.Top+j*8*d);}
   else{g.FillEllipse(fill,r);g.DrawEllipse(pen,r);var rr=RectangleF.Inflate(r,-5*d,-4*d);g.DrawEllipse(inner,rr);}
   using var f=new Font(Font,FontStyle.Bold);TextRenderer.DrawText(g,title,f,new Rectangle((int)(r.Right+9*d),0,Math.Max(0,Width-(int)(r.Right+10*d)),Height),accent,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
  }
 }
 sealed record Choice(string Path){public string Label=>System.IO.Path.GetFileNameWithoutExtension(Path);}
 void RefreshSlots(){loading=true;try{var files=SoundPreset.Samples();for(int i=0;i<10;i++){var combo=samples[i];var slot=preset.Slots[i];combo.BeginUpdate();try{combo.Items.Clear();foreach(var f in files.Append(slot.File).Where(x=>!String.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase))combo.Items.Add(new Choice(f));for(int n=0;n<combo.Items.Count;n++)if(((Choice)combo.Items[n]).Path==slot.File){combo.SelectedIndex=n;break;}tips.SetToolTip(combo,System.IO.Path.GetFileNameWithoutExtension(slot.File));}finally{combo.EndUpdate();}volumes[i].Value=slot.Volume;pans[i].Value=slot.Pan; pitches[i].Value=slot.Pitch;}}finally{loading=false;}}
 void Post(Action action){if(ending||IsDisposed||!IsHandleCreated)return;try{BeginInvoke(new Action(()=>{if(!ending&&!IsDisposed)action();}));}catch(InvalidOperationException){}}
 void StartPreview(){
  if(ending||preview!=null)return;
  try{
   preview=new WasapiTone.DrumRenderer(endpoint,master,true,false,preset.Copy());
   var renderer=preview;
   inputStatus="Waiting for physical kit; Preview buttons also work.";
   feedback.Text=inputStatus;
   try{previewInput=new HidSession("",traditional,message=>Post(()=>{inputStatus=message;feedback.Text=inputStatus;}),null,identity,id=>Post(()=>remember?.Invoke(id)),MidiProfile.Default(),conservative,retriggerMs,renderer.Hit,adaptive);}
   catch(Exception ex){inputStatus="Physical input unavailable: "+ex.Message+" — Preview buttons remain available.";feedback.Text=inputStatus;}
   health.Start();
  }catch(Exception ex){feedback.Text="Preview audio unavailable: "+ex.Message;}
 }
 void Changed(int i){if(ending)return;revisions[i]++;dirty[i]=true;edits.Start();}
 async void ProcessEdits(){
  if(ending||preparing)return;
  edits.Stop();if(preview==null){StartPreview();if(preview==null)return;}
  var renderer=preview;int rate=renderer.SampleRate;
  var pending=new System.Collections.Generic.List<(int Index,int Revision,SoundSlot Slot)>();
  for(int i=0;i<10;i++)if(dirty[i]){dirty[i]=false;pending.Add((i,revisions[i],preset.Slots[i].Copy()));}
  if(pending.Count==0)return;
  preparing=true;
  try{
   // Disk IO and resampling stay off both the audio callback and the UI thread.
   foreach(var edit in pending){
    try{
     var data=await System.Threading.Tasks.Task.Run(()=>SoundPreset.ReadSlot(edit.Slot,rate));
     if(ending||preview!=renderer)return;
     if(revisions[edit.Index]!=edit.Revision)continue;
     renderer.ReplaceSample(edit.Index,data);
     feedback.Text=inputStatus+" — "+SoundPreset.Labels[edit.Index]+" updated.";
    }catch(Exception ex){if(!ending&&revisions[edit.Index]==edit.Revision)feedback.Text="Could not preview "+SoundPreset.Labels[edit.Index]+": "+ex.Message+" (previous sound retained).";}
   }
  }finally{preparing=false;if(!ending&&dirty.Any(x=>x))edits.Start();}
 }
 void CheckPreview(){
  if(ending)return;
  if(preview?.Error is string error){health.Stop();previewInput?.Dispose();previewInput=null;preview.Dispose();preview=null;feedback.Text="Preview stopped: "+error+" — click Preview to retry.";return;}
  if(previewInput!=null&&previewInput.IsDisposed){previewInput.Dispose();previewInput=null;inputStatus="Physical input stopped — Preview buttons remain available.";feedback.Text=inputStatus;}
 }
 void Audition(int i){
  try{
   if(preview==null)StartPreview();if(preview==null)return;
   // If the user clicks immediately after editing, apply that slot synchronously
   // before auditioning; normal physical hits use the asynchronous prepared bank.
   if(dirty[i]||preparing){var data=SoundPreset.ReadSlot(preset.Slots[i].Copy(),preview.SampleRate);preview.ReplaceSample(i,data);dirty[i]=false;revisions[i]++;}
   var pad=i==8?DrumPad.HiHat:i==9?DrumPad.Pedal:(DrumPad)i;preview.Hit(new DrumEvent(pad,i==8));feedback.Text="Preview: "+SoundPreset.Labels[i];
  }catch(Exception ex){feedback.Text=ex.Message;}
 }
 void StopPreview(){if(ending)return;ending=true;edits.Stop();health.Stop();edits.Dispose();health.Dispose();previewInput?.Dispose();previewInput=null;preview?.Dispose();preview=null;}
}
