using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;

internal sealed class SoundPackPicker:Form{
 internal bool BigRusty{get;private set;}
 internal PackDefinition[] Selected{get;private set;}=Array.Empty<PackDefinition>();
 readonly CheckedListBox list=new CheckedListBox();
 readonly List<PackDefinition> available;
 readonly bool bigAvailable;
 readonly Label heading=new Label(),installedHeading=new Label(),credit=new Label(),selection=new Label();
 readonly TextBox installedText=new TextBox();
 readonly DarkButton all=new DarkButton(),download=new DarkButton(),cancel=new DarkButton();
 readonly ToolTip tips=new ToolTip();
 bool arranging;
 internal SoundPackPicker(){
  SuspendLayout();
  Text="Sound library";StartPosition=FormStartPosition.CenterParent;
  AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
  BackColor=Color.FromArgb(23,25,30);ForeColor=Color.FromArgb(231,235,242);Font=new Font("Segoe UI",10);
  ShowInTaskbar=false;MinimizeBox=false;
  heading.Text="Available sound packs";heading.Font=new Font(Font,FontStyle.Bold);
  list.CheckOnClick=true;list.BackColor=Color.FromArgb(35,39,47);list.ForeColor=ForeColor;list.IntegralHeight=false;list.HorizontalScrollbar=true;
  available=SoundCatalog.Packs.Where(p=>!p.Installed).ToList();bigAvailable=!SoundPack.FullInstalled;
  if(bigAvailable)list.Items.Add("Big Rusty — rock acoustic (54 MB; CC0 1.0)");
  foreach(var p in available)list.Items.Add(p.ToString());
  installedHeading.Text="Installed packs";installedHeading.Font=new Font(Font,FontStyle.Bold);
  string installed=String.Join(Environment.NewLine,SoundCatalog.Packs.Where(p=>p.Installed).Select(p=>p.Name).Prepend(SoundPack.FullInstalled?"Big Rusty":SoundPack.Installed?"Big Rusty (legacy)":"").Where(x=>x.Length>0));
  installedText.Multiline=true;installedText.ReadOnly=true;installedText.ScrollBars=ScrollBars.Vertical;installedText.BackColor=list.BackColor;installedText.ForeColor=ForeColor;installedText.BorderStyle=BorderStyle.FixedSingle;installedText.TabStop=false;installedText.Text=installed.Length==0?"None":installed;
  credit.Text="All samples are available in the kit editor. CC BY credit: Drum samples provided by DrumGizmo.org.";
  credit.ForeColor=Color.FromArgb(175,185,198);
  all.Text="Select all";download.Text="Download selected";cancel.Text="Close";cancel.DialogResult=DialogResult.Cancel;
  foreach(var b in new[]{all,download,cancel}){b.AutoSize=false;b.FlatStyle=FlatStyle.Flat;b.BackColor=Color.FromArgb(44,49,58);b.ForeColor=ForeColor;}
  all.Enabled=list.Items.Count>0;
  all.Click+=(s,e)=>{bool check=list.CheckedIndices.Count!=list.Items.Count;for(int i=0;i<list.Items.Count;i++)list.SetItemChecked(i,check);RefreshSelection();};
  list.ItemCheck+=(s,e)=>{if(IsHandleCreated)BeginInvoke(new Action(RefreshSelection));};
  download.Click+=(s,e)=>{if(list.CheckedIndices.Count==0)return;BigRusty=bigAvailable&&list.GetItemChecked(0);Selected=available.Where((p,i)=>list.GetItemChecked(i+(bigAvailable?1:0))).ToArray();DialogResult=DialogResult.OK;Close();};
  Controls.AddRange(new Control[]{heading,list,selection,installedHeading,installedText,credit,all,download,cancel});
  CancelButton=cancel;tips.SetToolTip(credit,credit.Text);
  ClientSize=new Size(780,510);RefreshSelection();ResumeLayout(false);
  Shown+=(s,e)=>{FitWindow(true);Arrange();};
  DpiChanged+=(s,e)=>BeginInvoke(new Action(()=>{FitWindow(false);Arrange();}));
  FormClosed+=(s,e)=>tips.Dispose();
 }
 int Dip(int n)=>Math.Max(1,(int)Math.Round(n*DeviceDpi/96.0));
 void RefreshSelection(){
  if(IsDisposed)return;int n=list.CheckedIndices.Count;
  int mb=(bigAvailable&&list.GetItemChecked(0)?54:0)+available.Where((p,i)=>list.GetItemChecked(i+(bigAvailable?1:0))).Sum(p=>p.MB);
  selection.Text=list.Items.Count==0?"All available packs are installed.":n+" selected • "+mb+" MB";
  download.Enabled=n>0;all.Text=n>0&&n==list.Items.Count?"Deselect all":"Select all";
 }
 void FitWindow(bool initial){
  var work=(initial&&Owner!=null?Screen.FromControl(Owner):Screen.FromControl(this)).WorkingArea;
  int chromeW=Width-ClientSize.Width,chromeH=Height-ClientSize.Height;
  MinimumSize=new Size(Math.Min(work.Width,Dip(560)+chromeW),Math.Min(work.Height,Dip(400)+chromeH));
  int w=Math.Min(work.Width,Math.Max(MinimumSize.Width,initial?Dip(780)+chromeW:Width));
  int h=Math.Min(work.Height,Math.Max(MinimumSize.Height,initial?Dip(510)+chromeH:Height));
  int x=initial?work.Left+(work.Width-w)/2:Math.Clamp(Left,work.Left,work.Right-w);
  int y=initial?work.Top+(work.Height-h)/2:Math.Clamp(Top,work.Top,work.Bottom-h);
  if(WindowState==FormWindowState.Normal)Bounds=new Rectangle(x,y,w,h);
 }
 protected override void OnResize(EventArgs e){base.OnResize(e);if(heading!=null&&IsHandleCreated)Arrange();}
 void Arrange(){
  if(arranging||IsDisposed)return;arranging=true;
  SuspendLayout();
  try{
   int p=Dip(14),gap=Dip(8),w=Math.Max(1,ClientSize.Width-2*p),h=ClientSize.Height;
   int labelH=Math.Max(Dip(21),TextRenderer.MeasureText("Installed packs",Font).Height);
   int buttonH=Math.Max(Dip(34),labelH+Dip(10)),bottom=h-p-buttonH;
   int closeW=Math.Max(Dip(90),TextRenderer.MeasureText(cancel.Text,Font).Width+Dip(24));
   int downloadW=Math.Max(Dip(175),TextRenderer.MeasureText(download.Text,Font).Width+Dip(24));
   int allW=Math.Max(Dip(110),TextRenderer.MeasureText("Deselect all",Font).Width+Dip(24));
   cancel.SetBounds(p+w-closeW,bottom,closeW,buttonH);download.SetBounds(cancel.Left-gap-downloadW,bottom,downloadW,buttonH);all.SetBounds(p,bottom,allW,buttonH);
   int creditH=TextRenderer.MeasureText(credit.Text,Font,new Size(w,int.MaxValue),TextFormatFlags.WordBreak).Height+Dip(4);
   int creditY=bottom-gap-creditH;credit.SetBounds(p,creditY,w,creditH);
   int installedH=Math.Min(Dip(100),Math.Max(Dip(54),(h-Dip(280))/2));
   int installedY=creditY-gap-installedH;
   installedText.SetBounds(p,installedY,w,installedH);installedHeading.SetBounds(p,installedY-gap-labelH,w,labelH);
   int selectionY=installedHeading.Top-gap-labelH;selection.SetBounds(p,selectionY,w,labelH);
   heading.SetBounds(p,p,w,labelH);
   int listY=heading.Bottom+gap;list.SetBounds(p,listY,w,Math.Max(1,selectionY-gap-listY));
   list.HorizontalExtent=list.Items.Cast<object>().Select(item=>TextRenderer.MeasureText(item.ToString(),list.Font).Width+Dip(36)).DefaultIfEmpty(0).Max();
  }finally{ResumeLayout(false);arranging=false;}
 }
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);int enabled=1;try{if(DwmSetWindowAttribute(Handle,20,ref enabled,4)!=0)DwmSetWindowAttribute(Handle,19,ref enabled,4);}catch(DllNotFoundException){}catch(EntryPointNotFoundException){}}
}
