using System;
using System.Drawing;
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
 readonly KitView kit=new KitView();
 readonly string endpoint;readonly int master;
 WasapiTone.DrumRenderer preview;
 bool loading;
 internal SoundPreset Result=>preset.Copy();
 internal SoundEditor(SoundPreset source,string endpoint,int master){
  preset=source.Copy();this.endpoint=endpoint;this.master=master;
  Text="Custom drum kit";StartPosition=FormStartPosition.CenterParent;AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;ClientSize=new Size(1160,850);MinimumSize=new Size(800,550);
  BackColor=Color.FromArgb(23,25,30);ForeColor=Color.FromArgb(231,235,242);Font=new Font("Segoe UI",10);
  var top=new FlowLayoutPanel{Dock=DockStyle.Top,Height=45,Padding=new Padding(8),WrapContents=false};
  name.Text=preset.Name;name.Width=490;Style(name);top.Controls.Add(new Label{Text="Kit name",AutoSize=true,Margin=new Padding(4,8,8,0)});top.Controls.Add(name);
  DarkButton save=Button("Save preset"),cancel=Button("Cancel");
  top.Controls.Add(save);top.Controls.Add(cancel);
  var scroll=new Panel{Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(10)};
  var table=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,ColumnCount=2,RowCount=5,Padding=new Padding(4)};
  table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
  kit.VirtualMode=true;kit.Dock=DockStyle.Top;kit.Height=230;kit.PadClicked+=p=>Audition(p==DrumPad.Pedal?9:(int)p);
  feedback.Dock=DockStyle.Bottom;feedback.Height=32;feedback.Text="Click a drum or Preview to audition its assigned sample.";
  Controls.Add(scroll);Controls.Add(feedback);Controls.Add(top);scroll.Controls.Add(table);scroll.Controls.Add(kit);kit.BringToFront();
  int[] order={2,8,3,4,0,5,6,7,1,9};
  Color[] colors={Color.IndianRed,Color.Silver,Color.Gold,Color.DodgerBlue,Color.MediumSeaGreen,Color.Gold,Color.DodgerBlue,Color.MediumSeaGreen,Color.Gold,Color.Gold};
  for(int j=0;j<10;j++){
   int i=order[j];
   var card=new TableLayoutPanel{AutoSize=true,Dock=DockStyle.Fill,ColumnCount=1,Padding=new Padding(8),Margin=new Padding(5),BackColor=Color.FromArgb(35,39,47)};
   card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
   card.Controls.Add(new Label{Text=SoundPreset.Labels[i],ForeColor=colors[i],Font=new Font(Font,FontStyle.Bold),AutoSize=true});
   var combo=new DarkComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill,DisplayMember="Label",MaxDropDownItems=20,IntegralHeight=true};Style(combo);samples[i]=combo;card.Controls.Add(combo);
   var row=new FlowLayoutPanel{AutoSize=true,WrapContents=true,Dock=DockStyle.Fill};
   NumericUpDown Number(int min,int max){var n=new NumericUpDown{Minimum=min,Maximum=max,Width=58};Style(n);return n;}
   volumes[i]=Number(0,150);pitches[i]=Number(-12,12);pans[i]=Number(-100,100);
   void Field(string text,Control c){row.Controls.Add(new Label{Text=text,AutoSize=true,Margin=new Padding(3,8,0,0)});row.Controls.Add(c);}
   Field("Vol %",volumes[i]);Field("Pitch",pitches[i]);Field("Pan",pans[i]);card.Controls.Add(row);
   var actions=new FlowLayoutPanel{AutoSize=true,WrapContents=true,Dock=DockStyle.Fill};var hear=Button("Preview");var import=Button("Import WAV");var reset=Button("Reset");
   actions.Controls.Add(hear);actions.Controls.Add(import);actions.Controls.Add(reset);card.Controls.Add(actions);
   combo.SelectedIndexChanged+=(s,e)=>{if(!loading&&combo.SelectedItem is Choice choice){preset.Slots[i].File=choice.Path;tips.SetToolTip(combo,choice.Label);}};
   combo.DropDown+=(s,e)=>{int width=combo.Width;foreach(Choice choice in combo.Items)width=Math.Max(width,TextRenderer.MeasureText(choice.Label,combo.Font).Width+35);combo.DropDownWidth=Math.Min(width,Screen.FromControl(combo).WorkingArea.Width-40);};
   volumes[i].ValueChanged+=(s,e)=>{if(!loading)preset.Slots[i].Volume=(int)volumes[i].Value;};
   pitches[i].ValueChanged+=(s,e)=>{if(!loading)preset.Slots[i].Pitch=(int)pitches[i].Value;};
   pans[i].ValueChanged+=(s,e)=>{if(!loading)preset.Slots[i].Pan=(int)pans[i].Value;};
   hear.Click+=(s,e)=>Audition(i);
   import.Click+=(s,e)=>{using var f=new OpenFileDialog{Filter="WAV audio (*.wav)|*.wav"};if(f.ShowDialog(this)!=DialogResult.OK)return;try{preset.Slots[i].File=SoundPreset.Import(f.FileName);RefreshSlots();feedback.Text="Imported.";}catch(Exception ex){feedback.Text=ex.Message;}};
   reset.Click+=(s,e)=>{preset.Slots[i]=SoundPreset.Factory("medium").Slots[i];RefreshSlots();};
   table.Controls.Add(card,j%2,j/2);
  }
  save.Click+=(s,e)=>{try{preset.Name=name.Text.Trim();preset.Validate();foreach(var slot in preset.Slots)if(!File.Exists(slot.File))throw new FileNotFoundException("Missing sample: "+slot.File);DialogResult=DialogResult.OK;Close();}catch(Exception ex){feedback.Text=ex.Message;}};
  cancel.Click+=(s,e)=>Close();FormClosed+=(s,e)=>{preview?.Dispose();preview=null;tips.Dispose();};RefreshSlots();
 }
 DarkButton Button(string text){var b=new DarkButton{Text=text,AutoSize=true,FlatStyle=FlatStyle.Flat};Style(b);return b;}
 void Style(Control c){c.BackColor=Color.FromArgb(44,49,58);c.ForeColor=ForeColor;}
 sealed record Choice(string Path){public string Label=>System.IO.Path.GetFileNameWithoutExtension(Path);}
 void RefreshSlots(){loading=true;try{var files=SoundPreset.Samples();for(int i=0;i<10;i++){var combo=samples[i];var slot=preset.Slots[i];combo.BeginUpdate();try{combo.Items.Clear();foreach(var f in files.Append(slot.File).Where(x=>!String.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase))combo.Items.Add(new Choice(f));for(int n=0;n<combo.Items.Count;n++)if(((Choice)combo.Items[n]).Path==slot.File){combo.SelectedIndex=n;break;}tips.SetToolTip(combo,System.IO.Path.GetFileNameWithoutExtension(slot.File));}finally{combo.EndUpdate();}volumes[i].Value=slot.Volume;pans[i].Value=slot.Pan; pitches[i].Value=slot.Pitch;}}finally{loading=false;}}
 void Audition(int i){try{preview?.Dispose();preview=null;preview=new WasapiTone.DrumRenderer(endpoint,master,true,false,preset.Copy());var pad=i==8?DrumPad.HiHat:i==9?DrumPad.Pedal:(DrumPad)i;preview.Hit(new DrumEvent(pad,i==8));feedback.Text="Preview: "+SoundPreset.Labels[i];}catch(Exception ex){feedback.Text=ex.Message;}}
}
