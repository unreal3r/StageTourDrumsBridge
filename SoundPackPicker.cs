using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;
internal sealed class SoundPackPicker:Form{
 internal bool BigRusty{get;private set;}
 internal PackDefinition[] Selected{get;private set;}=Array.Empty<PackDefinition>();
 readonly CheckedListBox list=new CheckedListBox();
 readonly List<PackDefinition> available;
 internal SoundPackPicker(){
  Text="Sound library";StartPosition=FormStartPosition.CenterParent;AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;ClientSize=new Size(650,345);MinimumSize=new Size(550,320);
  BackColor=Color.FromArgb(23,25,30);ForeColor=Color.FromArgb(231,235,242);Font=new Font("Segoe UI",10);
  var shell=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(12)};
  shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
  shell.Controls.Add(new Label{AutoSize=true,Text="Choose free sound packs from Audizer (CC0 or CC BY 4.0)."},0,0);
  list.Dock=DockStyle.Fill;list.CheckOnClick=true;list.BackColor=Color.FromArgb(35,39,47);list.ForeColor=ForeColor;list.IntegralHeight=false;
  available=SoundCatalog.Packs.Where(p=>!p.Installed).ToList();bool bigAvailable=!SoundPack.FullInstalled;
  if(bigAvailable)list.Items.Add("Big Rusty — rock acoustic (54 MB)");
  foreach(var p in available)list.Items.Add(p.ToString());
  shell.Controls.Add(list,0,1);
  string installed=String.Join(", ",SoundCatalog.Packs.Where(p=>p.Installed).Select(p=>p.Name).Prepend(SoundPack.FullInstalled?"Big Rusty":"").Where(x=>x.Length>0));
  shell.Controls.Add(new Label{AutoSize=true,MaximumSize=new Size(570,0),Text="Installed: "+(installed.Length==0?"none":installed)+Environment.NewLine+"Samples appear in the kit editor. CC BY packs require credit: Drum samples provided by DrumGizmo.org."},0,2);
  var actions=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill};
  var all=new DarkButton{Text="Select all",AutoSize=true};var download=new DarkButton{Text="Download selected",AutoSize=true};var cancel=new DarkButton{Text="Close",AutoSize=true};
  foreach(var b in new[]{all,download,cancel}){b.FlatStyle=FlatStyle.Flat;b.BackColor=Color.FromArgb(44,49,58);actions.Controls.Add(b);}
  all.Enabled=list.Items.Count>0;download.Enabled=list.Items.Count>0;
  all.Click+=(s,e)=>{for(int i=0;i<list.Items.Count;i++)list.SetItemChecked(i,true);};
  download.Click+=(s,e)=>{if(list.CheckedIndices.Count==0)return;BigRusty=bigAvailable&&list.GetItemChecked(0);Selected=available.Where((p,i)=>list.GetItemChecked(i+(bigAvailable?1:0))).ToArray();DialogResult=DialogResult.OK;Close();};cancel.Click+=(s,e)=>Close();
  shell.Controls.Add(actions,0,3);Controls.Add(shell);
 }
}
