using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;
using System.Linq;

internal sealed class SoundEditor:Form {
 readonly SoundPreset preset;
 readonly ComboBox[] samples=new ComboBox[10];
 readonly NumericUpDown[] volumes=new NumericUpDown[10],pans=new NumericUpDown[10],pitches=new NumericUpDown[10];
 readonly TextBox name=new TextBox();
 readonly Label feedback=new Label();
 readonly ToolTip tips=new ToolTip();
 readonly Panel viewport=new Panel(),canvas=new Panel();
 readonly TableLayoutPanel shell=new TableLayoutPanel();
 readonly Panel[] cymbals=new Panel[3],pads=new Panel[4],pedals=new Panel[2];
 readonly string endpoint;readonly int master;
 WasapiTone.DrumRenderer preview;
 bool loading,arranging;
 static readonly Color Surface=Color.FromArgb(35,39,47);
 static string BoundsFile=>Path.Combine(SoundPack.Root,"editor-window.txt");
 internal SoundPreset Result=>preset.Copy();
 internal SoundEditor(SoundPreset source,string endpoint,int master){
  preset=source.Copy();this.endpoint=endpoint;this.master=master;
  SuspendLayout();
  Text="Custom drum kit";StartPosition=FormStartPosition.Manual;AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
  BackColor=Color.FromArgb(23,25,30);ForeColor=Color.FromArgb(231,235,242);Font=new Font("Segoe UI",10);
  shell.Dock=DockStyle.Fill;shell.ColumnCount=1;shell.RowCount=3;shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
  shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
  var top=new TableLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=4,RowCount=1,Padding=new Padding(8)};
  top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
  top.Controls.Add(new Label{Text="Kit name",AutoSize=true,Anchor=AnchorStyles.Left},0,0);
  name.Text=preset.Name;name.Dock=DockStyle.Fill;Style(name);top.Controls.Add(name,1,0);
  var save=Button("Save preset");var cancel=Button("Cancel");
  top.Controls.Add(save,2,0);top.Controls.Add(cancel,3,0);
  viewport.Dock=DockStyle.Fill;viewport.AutoScroll=true;viewport.Margin=Padding.Empty;canvas.Location=Point.Empty;viewport.Controls.Add(canvas);
  feedback.AutoSize=true;feedback.Margin=new Padding(12,5,12,8);feedback.Text="Click an instrument or Preview to audition its sound.";
  shell.Controls.Add(top,0,0);shell.Controls.Add(viewport,0,1);shell.Controls.Add(feedback,0,2);Controls.Add(shell);
  cymbals[0]=Card("Hi-hat",Color.Gold,0,2,8);cymbals[1]=Card("Crash",Color.DodgerBlue,0,3);cymbals[2]=Card("Ride",Color.MediumSeaGreen,0,4);
  pads[0]=Card("Snare",Color.IndianRed,1,0);pads[1]=Card("Tom 1",Color.Gold,1,5);pads[2]=Card("Tom 2",Color.DodgerBlue,1,6);pads[3]=Card("Tom 3",Color.MediumSeaGreen,1,7);
  pedals[0]=Card("Hi-hat pedal / Kick 2",Color.Gold,2,9);pedals[1]=Card("Kick",Color.Silver,2,1);
  foreach(var card in cymbals.Concat(pads).Concat(pedals))canvas.Controls.Add(card);
  save.Click+=(s,e)=>{try{preset.Name=name.Text.Trim();preset.Validate();foreach(var slot in preset.Slots)if(!File.Exists(slot.File))throw new FileNotFoundException("Missing sample: "+slot.File);DialogResult=DialogResult.OK;Close();}catch(Exception ex){feedback.Text=ex.Message;}};
  cancel.Click+=(s,e)=>Close();FormClosed+=(s,e)=>{preview?.Dispose();preview=null;tips.Dispose();};
  FormClosing+=(s,e)=>RememberBounds();
  viewport.SizeChanged+=(s,e)=>ArrangeCards();
  DpiChanged+=(s,e)=>BeginInvoke(new Action(()=>{FitWindow(false);ArrangeCards();}));
  Shown+=(s,e)=>{FitWindow(true);ArrangeCards();};
  RefreshSlots();ResumeLayout(true);
 }
 int Dip(int n)=>Math.Max(1,(int)Math.Round(n*DeviceDpi/96.0));
 Panel Card(string title,Color accent,int shape,params int[] indices){
  var card=new Panel{BackColor=Surface};
  var visual=new InstrumentGlyph(title,accent,shape){Cursor=Cursors.Hand};visual.Click+=(s,e)=>Audition(indices[0]);tips.SetToolTip(visual,"Preview "+SoundPreset.Labels[indices[0]]);card.Controls.Add(visual);
  var groups=new Panel[indices.Length];
  for(int j=0;j<indices.Length;j++){int i=indices[j];var group=new Panel();groups[j]=group;card.Controls.Add(group);
   var label=new Label{Text=indices.Length==2?SoundPreset.Labels[i]:"Sample",AutoSize=true,ForeColor=accent};group.Controls.Add(label);
   var combo=new DarkComboBox{DropDownStyle=ComboBoxStyle.DropDownList,DisplayMember="Label",MaxDropDownItems=20,IntegralHeight=true};Style(combo);samples[i]=combo;group.Controls.Add(combo);
   combo.SelectedIndexChanged+=(s,e)=>{if(!loading&&combo.SelectedItem is Choice choice){preset.Slots[i].File=choice.Path;tips.SetToolTip(combo,choice.Label);}};
   combo.DropDown+=(s,e)=>{int width=combo.Width;foreach(Choice choice in combo.Items)width=Math.Max(width,TextRenderer.MeasureText(choice.Label,combo.Font).Width+Dip(40));combo.DropDownWidth=Math.Min(width,Math.Max(combo.Width,Screen.FromControl(combo).WorkingArea.Width-Dip(40)));};
   NumericUpDown Number(int min,int max){var n=new NumericUpDown{Minimum=min,Maximum=max,TextAlign=HorizontalAlignment.Center};Style(n);group.Controls.Add(n);return n;}
   volumes[i]=Number(0,150);pitches[i]=Number(-12,12);pans[i]=Number(-100,100);
   var vl=new Label{Text="Vol %",AutoSize=true};var pl=new Label{Text="Pitch",AutoSize=true};var pn=new Label{Text="Pan",AutoSize=true};
   group.Controls.Add(vl);group.Controls.Add(pl);group.Controls.Add(pn);
   volumes[i].ValueChanged+=(s,e)=>{if(!loading)preset.Slots[i].Volume=(int)volumes[i].Value;};
   pitches[i].ValueChanged+=(s,e)=>{if(!loading)preset.Slots[i].Pitch=(int)pitches[i].Value;};
   pans[i].ValueChanged+=(s,e)=>{if(!loading)preset.Slots[i].Pan=(int)pans[i].Value;};
   var hear=Button("Preview");var import=Button("Import");var reset=Button("Reset");
   group.Controls.Add(hear);group.Controls.Add(import);group.Controls.Add(reset);
   hear.Click+=(s,e)=>Audition(i);
   import.Click+=(s,e)=>{using var f=new OpenFileDialog{Filter="WAV audio (*.wav)|*.wav"};if(f.ShowDialog(this)!=DialogResult.OK)return;try{preset.Slots[i].File=SoundPreset.Import(f.FileName);RefreshSlots();feedback.Text="Imported.";}catch(Exception ex){feedback.Text=ex.Message;}};
   reset.Click+=(s,e)=>{preset.Slots[i]=SoundPreset.Factory("medium").Slots[i];RefreshSlots();};
   group.Resize+=(s,e)=>{
    int w=group.ClientSize.Width;if(w<Dip(80))return;
    int labelH=Math.Max(Dip(18),label.PreferredHeight),comboH=combo.PreferredHeight,numH=volumes[i].PreferredHeight;
    label.SetBounds(0,0,w,labelH);combo.SetBounds(0,labelH+Dip(2),w,comboH);
    int y=labelH+comboH+Dip(6),gap=Dip(5),col=(w-gap*2)/3;
    Label[] labels={vl,pl,pn};NumericUpDown[] nums={volumes[i],pitches[i],pans[i]};
    int lh=Math.Max(Dip(17),labels.Max(x=>x.PreferredHeight));
    for(int k=0;k<3;k++){int x=k*(col+gap);labels[k].SetBounds(x,y,col,lh);nums[k].SetBounds(x,y+lh+Dip(1),col,numH);}
    y+=lh+numH+Dip(6);int bh=Math.Max(Dip(27),hear.PreferredSize.Height);
    Button[] buttons={hear,import,reset};for(int k=0;k<3;k++)buttons[k].SetBounds(k*(col+gap),y,col,bh);
   };
  }
  card.Resize+=(s,e)=>{
   int padding=Dip(8),w=card.ClientSize.Width-2*padding;if(w<=0)return;
   visual.SetBounds(padding,padding,w,Dip(48));
   int gap=Dip(10),y=padding+visual.Height+Dip(3);
   int gh=GroupHeight();
   // Hi-hat gets two independent articulations, stacked within the same physical position.
   for(int j=0;j<groups.Length;j++)groups[j].SetBounds(padding,y+j*(gh+gap),w,gh);
  };
  return card;
 }
 int GroupHeight()=>Math.Max(Dip(122),Dip(18)+samples[0].PreferredHeight+Dip(8)+Dip(20)+volumes[0].PreferredHeight+Dip(8)+Dip(30));
 int CardHeight(int slots)=>Dip(19)+Dip(48)+GroupHeight()*slots+Dip(10)*(slots-1);
 void ArrangeCards(){
  if(arranging||samples[0]==null||!IsHandleCreated)return;
  arranging=true;
  try{
   int gap=Dip(10),minWidth=Dip(1040);
   int width=Math.Max(minWidth,viewport.ClientSize.Width-Dip(4));
   int cymHeight=CardHeight(2),single=CardHeight(1),height=gap*4+cymHeight+single*2;
   canvas.Size=new Size(width,height);viewport.AutoScrollMinSize=canvas.Size;
   int usable=width-gap*2,y=gap;
   int cw=(usable-gap*2)/3;
   // All three cymbals share a top edge, with compact single-articulation cards.
   for(int i=0;i<3;i++)cymbals[i].SetBounds(gap+i*(cw+gap),y,cw,i==0?cymHeight:single);
   y+=cymHeight+gap;int pw=(usable-gap*3)/4;
   for(int i=0;i<4;i++)pads[i].SetBounds(gap+i*(pw+gap),y,pw,single);
   y+=single+gap;
   int pedalWidth=Math.Min(cw,(usable-gap)/2),start=(width-2*pedalWidth-gap)/2;
   for(int i=0;i<2;i++)pedals[i].SetBounds(start+i*(pedalWidth+gap),y,pedalWidth,single);
  }finally{arranging=false;}
 }
 void FitWindow(bool restore){
  var screen=restore&&Owner!=null?Screen.FromControl(Owner):Screen.FromControl(this);var work=screen.WorkingArea;
  int chromeW=Width-ClientSize.Width,chromeH=Height-ClientSize.Height;
  int desiredW=Dip(1300),desiredH=CardHeight(2)+2*CardHeight(1)+Dip(40)+shell.GetControlFromPosition(0,0).PreferredSize.Height+feedback.PreferredHeight+Dip(16);
  Rectangle target=new Rectangle(work.Left+(work.Width-desiredW-chromeW)/2,work.Top+(work.Height-desiredH-chromeH)/2,desiredW+chromeW,desiredH+chromeH);
  if(restore){try{var a=File.ReadAllText(BoundsFile).Split(',');if(a.Length==5&&int.TryParse(a[0],out int x)&&int.TryParse(a[1],out int y)&&int.TryParse(a[2],out int w)&&int.TryParse(a[3],out int h)&&int.TryParse(a[4],out int dpi)&&dpi>0){var saved=new Rectangle(x,y,w,h);if(Screen.AllScreens.Any(sc=>sc.WorkingArea.IntersectsWith(saved))){work=Screen.FromRectangle(saved).WorkingArea;target=new Rectangle(x,y,(int)Math.Round(w*(double)DeviceDpi/dpi),(int)Math.Round(h*(double)DeviceDpi/dpi));}}}catch{}}
  else target=Bounds;
  MinimumSize=new Size(Math.Min(Dip(720),work.Width),Math.Min(Dip(450),work.Height));
  target.Width=Math.Clamp(target.Width,MinimumSize.Width,work.Width);target.Height=Math.Clamp(target.Height,MinimumSize.Height,work.Height);
  target.X=Math.Clamp(target.X,work.Left,work.Right-target.Width);target.Y=Math.Clamp(target.Y,work.Top,work.Bottom-target.Height);
  if(WindowState==FormWindowState.Normal)Bounds=target;
 }
 void RememberBounds(){try{var r=WindowState==FormWindowState.Normal?Bounds:RestoreBounds;Directory.CreateDirectory(SoundPack.Root);File.WriteAllText(BoundsFile,string.Join(",",r.X,r.Y,r.Width,r.Height,DeviceDpi));}catch{}}
 DarkButton Button(string text){var b=new DarkButton{Text=text,AutoSize=false,FlatStyle=FlatStyle.Flat,Height=27,Width=110};Style(b);return b;}
 void Style(Control c){c.BackColor=Color.FromArgb(44,49,58);c.ForeColor=ForeColor;}
 sealed class InstrumentGlyph:Control{
  readonly string title;readonly Color accent;readonly int shape;
  internal InstrumentGlyph(string title,Color accent,int shape){this.title=title;this.accent=accent;this.shape=shape;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);AccessibleName="Preview "+title;}
  protected override void OnPaint(PaintEventArgs e){
   base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Parent?.BackColor??Surface);
   float d=DeviceDpi/96f,x=6*d,y=4*d;using var pen=new Pen(accent,2*d);using var fill=new SolidBrush(Color.FromArgb(45,accent));using var inner=new Pen(Color.FromArgb(120,accent),d);
   var r=new RectangleF(x,y+4*d,shape==0?52*d:shape==1?34*d:28*d,shape==0?22*d:34*d);
   if(shape==2){g.FillRectangle(fill,r);g.DrawRectangle(pen,r.X,r.Y,r.Width,r.Height);for(int j=1;j<=3;j++)g.DrawLine(inner,r.Left+4*d,r.Top+j*8*d,r.Right-4*d,r.Top+j*8*d);}
   else{g.FillEllipse(fill,r);g.DrawEllipse(pen,r);var rr=RectangleF.Inflate(r,-5*d,-4*d);g.DrawEllipse(inner,rr);}
   using var f=new Font(Font,FontStyle.Bold);TextRenderer.DrawText(g,title,f,new Rectangle((int)(r.Right+9*d),0,Math.Max(0,Width-(int)(r.Right+10*d)),Height),accent,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
  }
 }
 sealed record Choice(string Path){public string Label=>System.IO.Path.GetFileNameWithoutExtension(Path);}
 void RefreshSlots(){loading=true;try{var files=SoundPreset.Samples();for(int i=0;i<10;i++){var combo=samples[i];var slot=preset.Slots[i];combo.BeginUpdate();try{combo.Items.Clear();foreach(var f in files.Append(slot.File).Where(x=>!String.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase))combo.Items.Add(new Choice(f));for(int n=0;n<combo.Items.Count;n++)if(((Choice)combo.Items[n]).Path==slot.File){combo.SelectedIndex=n;break;}tips.SetToolTip(combo,System.IO.Path.GetFileNameWithoutExtension(slot.File));}finally{combo.EndUpdate();}volumes[i].Value=slot.Volume;pans[i].Value=slot.Pan; pitches[i].Value=slot.Pitch;}}finally{loading=false;}}
 void Audition(int i){try{preview?.Dispose();preview=null;preview=new WasapiTone.DrumRenderer(endpoint,master,true,false,preset.Copy());var pad=i==8?DrumPad.HiHat:i==9?DrumPad.Pedal:(DrumPad)i;preview.Hit(new DrumEvent(pad,i==8));feedback.Text="Preview: "+SoundPreset.Labels[i];}catch(Exception ex){feedback.Text=ex.Message;}}
}
