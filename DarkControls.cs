using System;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;

internal sealed class DarkButton : Button {
 protected override void OnPaint(PaintEventArgs e){
  if(Enabled){base.OnPaint(e);return;}
  var r=ClientRectangle;
  using var bg=new SolidBrush(Color.FromArgb(35,39,47));
  e.Graphics.FillRectangle(bg,r);
  using var border=new Pen(Color.FromArgb(65,73,87));
  if(r.Width>0&&r.Height>0)e.Graphics.DrawRectangle(border,0,0,r.Width-1,r.Height-1);
  TextRenderer.DrawText(e.Graphics,Text,Font,r,Color.FromArgb(160,170,184),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
 }
}
internal sealed class DarkCheckBox : CheckBox {
 protected override void OnPaint(PaintEventArgs e){
  if(Enabled){base.OnPaint(e);return;}
  e.Graphics.Clear(Parent?.BackColor??BackColor);
  int size=Math.Max(13, (int)Math.Round(13*DeviceDpi/96.0));
  var box=new Rectangle(0,(Height-size)/2,size,size);
  using var fill=new SolidBrush(Color.FromArgb(35,39,47));e.Graphics.FillRectangle(fill,box);
  using var pen=new Pen(Color.FromArgb(160,170,184),Math.Max(1f,DeviceDpi/96f));
  e.Graphics.DrawRectangle(pen,box.X,box.Y,box.Width-1,box.Height-1);
  if(Checked)e.Graphics.DrawLines(pen,new[]{new PointF(box.X+size*.2f,box.Y+size*.5f),new PointF(box.X+size*.42f,box.Y+size*.73f),new PointF(box.X+size*.8f,box.Y+size*.23f)});
  int left=size+Math.Max(5,DeviceDpi*5/96);
  TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(left,0,Math.Max(0,Width-left),Height),Color.FromArgb(160,170,184),TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.EndEllipsis);
 }
}
