using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// Buffered, keyboard-operable slider with its numeric percentage inside the control.
internal sealed class VolumeSlider:Control {
 int maximum=100,value;
 internal event EventHandler ValueChanged;
 internal int Minimum=>0;
 internal int Maximum{get=>maximum;set{maximum=Math.Max(1,value);Value=this.value;Invalidate();}}
 internal int Value{get=>value;set{int next=Math.Clamp(value,0,maximum);if(next==this.value)return;this.value=next;Invalidate();ValueChanged?.Invoke(this,EventArgs.Empty);}}
 internal VolumeSlider(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);TabStop=true;AccessibleRole=AccessibleRole.Slider;Size=new Size(150,28);}
 int Dip(int n)=>Math.Max(1,(int)Math.Round(n*DeviceDpi/96.0));
 int Start=>Dip(7);
 int End=>Math.Max(Start+1,Width-TextRenderer.MeasureText("150%",Font).Width-Dip(12));
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;g.Clear(Parent?.BackColor??BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
  int y=Height/2,x=Start+(int)Math.Round((End-Start)*value/(double)maximum);
  using var rail=new Pen(Color.FromArgb(78,87,101),Dip(4)){StartCap=LineCap.Round,EndCap=LineCap.Round};g.DrawLine(rail,Start,y,End,y);
  using var fill=new Pen(Enabled?Color.FromArgb(69,174,144):Color.FromArgb(105,115,128),Dip(4)){StartCap=LineCap.Round,EndCap=LineCap.Round};if(x>Start)g.DrawLine(fill,Start,y,x,y);
  using var thumb=new SolidBrush(Enabled?Color.FromArgb(220,230,238):Color.FromArgb(150,160,174));int r=Dip(5);g.FillEllipse(thumb,x-r,y-r,r*2,r*2);
  TextRenderer.DrawText(g,value+"%",Font,new Rectangle(End+Dip(7),0,Math.Max(0,Width-End-Dip(7)),Height),Enabled?ForeColor:Color.Gray,TextFormatFlags.Right|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
  if(Focused)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
 }
 void MoveTo(int x){Value=(int)Math.Round(Math.Clamp((x-Start)/(double)(End-Start),0,1)*maximum);}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Focus();Capture=true;MoveTo(e.X);}}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture&&e.Button==MouseButtons.Left)MoveTo(e.X);}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(e.Button==MouseButtons.Left)Capture=false;}
 protected override bool IsInputKey(Keys keyData)=>((keyData&Keys.KeyCode) is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown)||base.IsInputKey(keyData);
 protected override void OnKeyDown(KeyEventArgs e){switch(e.KeyCode){case Keys.Left:case Keys.Down:Value--;break;case Keys.Right:case Keys.Up:Value++;break;case Keys.Home:Value=0;break;case Keys.End:Value=maximum;break;case Keys.PageUp:Value+=10;break;case Keys.PageDown:Value-=10;break;default:base.OnKeyDown(e);return;}e.Handled=true;}
 protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
 protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
 protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);Invalidate();}
}
internal sealed class BufferedPanel:Panel{
 internal BufferedPanel(){DoubleBuffered=true;SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
}
internal sealed class BufferedTable:TableLayoutPanel{
 internal BufferedTable(){DoubleBuffered=true;SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
}
// Use native closed selector painting in the editor rather than overlaying a second
// GetWindowDC paint pass. The native dropdown and keyboard behavior are unchanged.
internal sealed class StableDarkComboBox:ComboBox{
 [System.Runtime.InteropServices.DllImport("uxtheme.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)] static extern int SetWindowTheme(IntPtr hwnd,string app,string id);
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);SetWindowTheme(Handle,"DarkMode_Explorer",null);}
}
