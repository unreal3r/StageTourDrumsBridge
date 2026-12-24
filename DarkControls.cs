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

internal sealed class DarkComboBox : ComboBox {
 static readonly Color Surface=Color.FromArgb(35,39,47), Border=Color.FromArgb(65,73,87), Ink=Color.FromArgb(231,235,242), Muted=Color.FromArgb(160,170,184);
 [System.Runtime.InteropServices.DllImport("uxtheme.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
 static extern int SetWindowTheme(IntPtr hwnd,string app,string id);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetWindowDC(IntPtr hwnd);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hwnd,IntPtr dc);
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);SetWindowTheme(Handle,"DarkMode_Explorer",null);}
 protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);Invalidate();}
 protected override void OnSelectedIndexChanged(EventArgs e){base.OnSelectedIndexChanged(e);Invalidate();}
 protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
 protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
 protected override void OnDropDownClosed(EventArgs e){base.OnDropDownClosed(e);Invalidate();}
 protected override void WndProc(ref Message m){
  base.WndProc(ref m);
  // Paint only the closed selector; the native popup and keyboard handling remain intact.
  if((m.Msg==0x000F||m.Msg==0x0085||m.Msg==0x0318)&&IsHandleCreated&&DropDownStyle==ComboBoxStyle.DropDownList){
   IntPtr dc=m.Msg==0x0318?m.WParam:GetWindowDC(Handle);
   if(dc==IntPtr.Zero)return;
   try{using var g=Graphics.FromHdc(dc);DrawClosed(g);}
   finally{if(m.Msg!=0x0318)ReleaseDC(Handle,dc);}
  }
 }
 void DrawClosed(Graphics g){
  int w=Width,h=Height;if(w<3||h<3)return;
  int arrow=Math.Max(18,(int)Math.Round(23*DeviceDpi/96.0)),pad=Math.Max(4,DeviceDpi*6/96);
  using var bg=new SolidBrush(Surface);g.FillRectangle(bg,0,0,w,h);
  using var button=new SolidBrush(Color.FromArgb(43,49,59));g.FillRectangle(button,w-arrow,1,arrow-1,h-2);
  using var pen=new Pen(Focused&&Enabled?Color.FromArgb(102,131,158):Border);
  g.DrawRectangle(pen,0,0,w-1,h-1);g.DrawLine(pen,w-arrow,1,w-arrow,h-2);
  string text=SelectedIndex>=0?GetItemText(SelectedItem):"";
  TextRenderer.DrawText(g,text,Font,new Rectangle(pad,0,Math.Max(0,w-arrow-pad*2),h),Enabled?Ink:Muted,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding);
  float x=w-arrow/2f,y=h/2f,sz=Math.Max(3,DeviceDpi*4/96f);
  using var chevron=new Pen(Enabled?Ink:Muted,Math.Max(1f,DeviceDpi/96f));g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.DrawLines(chevron,new[]{new PointF(x-sz,y-sz/2),new PointF(x,y+sz/2),new PointF(x+sz,y-sz/2)});
 }
}
