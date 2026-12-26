using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Linq;
using System.Collections.Generic;

internal sealed class SoundEditor:Form {
 readonly SoundPreset preset;
 readonly ComboBox instrument=new DarkComboBox(),sample=new DarkComboBox();
 readonly NumericUpDown volume=new NumericUpDown(),pan=new NumericUpDown(),pitch=new NumericUpDown();
 readonly TextBox name=new TextBox();
 readonly Label feedback=new Label();
 readonly string endpoint;readonly int master;
 WasapiTone.DrumRenderer preview;
 bool loading;
 int selected;
 internal SoundPreset Result=>preset.Copy();
 internal SoundEditor(SoundPreset source,string endpoint,int master){
  preset=source.Copy();this.endpoint=endpoint;this.master=master;
  Text="Custom drum kit";StartPosition=FormStartPosition.CenterParent;AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;ClientSize=new Size(650,420);MinimumSize=new Size(570,380);
  BackColor=Color.FromArgb(23,25,30);ForeColor=Color.FromArgb(231,235,242);Font=new Font("Segoe UI",10);
  var body=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(16)};Controls.Add(body);
  void Row(string label,params Control[] controls){var row=new FlowLayoutPanel{AutoSize=true,WrapContents=false};row.Controls.Add(new Label{Text=label,Width=100,Height=30,TextAlign=ContentAlignment.MiddleLeft});foreach(var c in controls)row.Controls.Add(c);body.Controls.Add(row);}
  void Style(Control c){c.BackColor=Color.FromArgb(35,39,47);c.ForeColor=ForeColor;if(c is Button b){b.FlatStyle=FlatStyle.Flat;b.AutoSize=true;}if(c is ComboBox cb){cb.DropDownStyle=ComboBoxStyle.DropDownList;cb.Width=390;}}
  name.Text=preset.Name;name.Width=390;instrument.Items.AddRange(SoundPreset.Labels);sample.DisplayMember="Label";
  volume.Minimum=0;volume.Maximum=150;pan.Minimum=-100;pan.Maximum=100;pitch.Minimum=-12;pitch.Maximum=12;
  DarkButton import=new DarkButton{Text="Import WAV"},hear=new DarkButton{Text="Preview"},reset=new DarkButton{Text="Reset instrument"},save=new DarkButton{Text="Save preset"},cancel=new DarkButton{Text="Cancel"};
  foreach(var c in new Control[]{name,instrument,sample,volume,pan,pitch,import,hear,reset,save,cancel})Style(c);
  Row("Kit name",name);Row("Instrument",instrument);Row("Sample",sample);Row("",import,hear,reset);Row("Volume %",volume);Row("Pan L / R",pan);Row("Pitch (st)",pitch);Row("",save,cancel);
  feedback.AutoSize=true;feedback.MaximumSize=new Size(570,0);body.Controls.Add(feedback);
  instrument.SelectedIndexChanged+=(s,e)=>{if(instrument.SelectedIndex>=0){selected=instrument.SelectedIndex;LoadSlot();}};
  sample.SelectedIndexChanged+=(s,e)=>{if(!loading&&sample.SelectedItem is Choice choice)preset.Slots[selected].File=choice.Path;};
  volume.ValueChanged+=(s,e)=>{if(!loading)preset.Slots[selected].Volume=(int)volume.Value;};pan.ValueChanged+=(s,e)=>{if(!loading)preset.Slots[selected].Pan=(int)pan.Value;};pitch.ValueChanged+=(s,e)=>{if(!loading)preset.Slots[selected].Pitch=(int)pitch.Value;};
  import.Click+=(s,e)=>{using var f=new OpenFileDialog{Filter="WAV audio (*.wav)|*.wav"};if(f.ShowDialog(this)!=DialogResult.OK)return;try{preset.Slots[selected].File=SoundPreset.Import(f.FileName);LoadSlot();feedback.Text="Imported.";}catch(Exception ex){feedback.Text=ex.Message;}};
  reset.Click+=(s,e)=>{preset.Slots[selected]=SoundPreset.Factory("medium").Slots[selected];LoadSlot();};
  hear.Click+=(s,e)=>{try{preview?.Dispose();preview=null;preview=new WasapiTone.DrumRenderer(endpoint,master,true,false,preset.Copy());var pad=selected==8?DrumPad.HiHat:selected==9?DrumPad.Pedal:(DrumPad)selected;preview.Hit(new DrumEvent(pad,selected==8));feedback.Text="Playing selected sound.";}catch(Exception ex){feedback.Text=ex.Message;}};
  save.Click+=(s,e)=>{try{preset.Name=name.Text.Trim();preset.Validate();foreach(var slot in preset.Slots)if(!File.Exists(slot.File))throw new FileNotFoundException("Missing sample: "+slot.File);DialogResult=DialogResult.OK;Close();}catch(Exception ex){feedback.Text=ex.Message;}};
  cancel.Click+=(s,e)=>Close();FormClosed+=(s,e)=>{preview?.Dispose();preview=null;};instrument.SelectedIndex=0;
 }
 sealed record Choice(string Path){public string Label=>System.IO.Path.GetFileNameWithoutExtension(Path);}
 void LoadSlot(){loading=true;try{var slot=preset.Slots[selected];sample.Items.Clear();var files=SoundPreset.Samples().Append(slot.File).Where(x=>!String.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase);foreach(var f in files)sample.Items.Add(new Choice(f));for(int i=0;i<sample.Items.Count;i++)if(((Choice)sample.Items[i]).Path==slot.File){sample.SelectedIndex=i;break;}volume.Value=slot.Volume;pan.Value=slot.Pan;pitch.Value=slot.Pitch;}finally{loading=false;}}
}
