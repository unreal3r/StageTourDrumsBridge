using System;
using System.Drawing;
using System.Windows.Forms;

internal sealed class ProfileEditor : Form {
 readonly TextBox name=new TextBox();
 readonly NumericUpDown[] notes=new NumericUpDown[10];
 readonly NumericUpDown channel=new NumericUpDown(),velocity=new NumericUpDown(),duration=new NumericUpDown();
 internal MidiProfile Result{get;private set;}
 internal ProfileEditor(MidiProfile source){
  SuspendLayout();AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
  Text="MIDI profile";StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;AutoSize=true;AutoSizeMode=AutoSizeMode.GrowAndShrink;Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(23,25,30);ForeColor=Color.FromArgb(231,235,242);
  var grid=new TableLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=2,Padding=new Padding(16),Dock=DockStyle.Fill};
  grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,190));grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,220));Controls.Add(grid);
  void Add(string label,Control c){int row=grid.RowCount++;grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));grid.Controls.Add(new Label{Text=label,AutoSize=true,Anchor=AnchorStyles.Left},0,row);c.Margin=new Padding(3,3,3,5);c.BackColor=Color.FromArgb(35,39,47);c.ForeColor=ForeColor;grid.Controls.Add(c,1,row);}
  void Number(string label,NumericUpDown n,int min,int max,int value){n.Minimum=min;n.Maximum=max;n.Value=value;n.Width=100;Add(label,n);}
  name.MaxLength=80;name.Width=210;name.Text=source.Name;Add("Profile name",name);
  string[] labels={"Snare","Kick","Hi-hat closed","Crash","Ride","Yellow tom","Blue tom","Green tom","Hi-hat open","Hi-hat pedal close"};
  for(int i=0;i<10;i++){notes[i]=new NumericUpDown();Number(labels[i],notes[i],0,127,source.Notes[i]);}
  Number("MIDI channel",channel,1,16,source.Channel);Number("Fixed velocity",velocity,1,127,source.Velocity);Number("Note duration (ms)",duration,1,500,source.Duration);
  var buttons=new FlowLayoutPanel{AutoSize=true,WrapContents=false};
  var save=new Button{Text="Save",AutoSize=true};var cancel=new Button{Text="Cancel",AutoSize=true,DialogResult=DialogResult.Cancel};
  buttons.Controls.Add(save);buttons.Controls.Add(cancel);Add("",buttons);AcceptButton=save;CancelButton=cancel;
  ResumeLayout(true);
  save.Click+=(s,e)=>{try{var p=new MidiProfile{Name=name.Text,Notes=Array.ConvertAll(notes,n=>(int)n.Value),Channel=(int)channel.Value,Velocity=(int)velocity.Value,Duration=(int)duration.Value};Result=p.Snapshot();DialogResult=DialogResult.OK;Close();}catch(Exception ex){MessageBox.Show(this,ex.Message,"Invalid profile");}};
 }
}
