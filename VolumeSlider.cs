using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// Shared buffered slider: signed ranges, visible endpoints, current value and keyboard operation.
internal sealed class VolumeSlider:Control {
 int minimum=0,maximum=100,value;
 internal enum Display { Percent,Semitones,Pan }
 internal Display Format{get;set;}=Display.Percent;
 internal event EventHandler ValueChanged;
 SliderRange Range=>new SliderRange(minimum,maximum);
 internal int Minimum{get=>minimum;set{minimum=Math.Min(value,maximum-1);Value=this.value;Invalidate();}}
 internal int Maximum{get=>maximum;set{maximum=Math.Max(minimum+1,value);Value=this.value;Invalidate();}}
 internal int Value{get=>value;set{int next=Range.Clamp(value);if(next==this.value)return;this.value=next;Invalidate();ValueChanged?.Invoke(this,EventArgs.Empty);}}
 internal VolumeSlider(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);TabStop=true;AccessibleRole=AccessibleRole.Slider;Size=new Size(150,28);}
 int Dip(int n)=>Math.Max(1,(int)Math.Round(n*DeviceDpi/96.0));
 int Start=>Dip(7);
 int End=>Math.Max(Start+1,Width-Dip(7));
 string Current=>Format==Display.Percent?value+"%":Format==Display.Semitones?(value>0?"+":"")+value+" st":value==0?"C":Math.Abs(value)+(value<0?" L":" R");
 string Low=>Format==Display.Pan?"-100":minimum.ToString();
 string High=>Format==Display.Pan?"+100":Format==Display.Semitones?"+"+maximum:maximum.ToString();
 internal int RequiredHeight=>Math.Max(Dip(48),TextRenderer.MeasureText("100%",Font).Height*2+Dip(16));
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;g.Clear(Parent?.BackColor??BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
  int textH=TextRenderer.MeasureText("100%",Font).Height;
  int y=Math.Max(textH+Dip(6),Height/2),x=Start+(int)Math.Round((End-Start)*Range.Fraction(value));
  int origin=minimum<0&&maximum>0?Start+(int)Math.Round((End-Start)*Range.Fraction(0)):Start;
  using var rail=new Pen(Color.FromArgb(78,87,101),Dip(4)){StartCap=LineCap.Round,EndCap=LineCap.Round};g.DrawLine(rail,Start,y,End,y);
  using var fill=new Pen(Enabled?Color.FromArgb(69,174,144):Color.FromArgb(105,115,128),Dip(4)){StartCap=LineCap.Round,EndCap=LineCap.Round};if(x!=origin)g.DrawLine(fill,Math.Min(origin,x),y,Math.Max(origin,x),y);
  if(minimum<0&&maximum>0){using var center=new Pen(Color.FromArgb(150,160,174),Dip(1));g.DrawLine(center,origin,y-Dip(4),origin,y+Dip(4));}
  using var thumb=new SolidBrush(Enabled?Color.FromArgb(220,230,238):Color.FromArgb(150,160,174));int r=Dip(5);g.FillEllipse(thumb,x-r,y-r,r*2,r*2);
  var ink=Enabled?ForeColor:Color.Gray;var muted=Color.FromArgb(165,175,188);
  TextRenderer.DrawText(g,Current,Font,new Rectangle(0,0,Width,textH),ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
  using var small=new Font(Font.FontFamily,Math.Max(7f,Font.Size-2f),Font.Style);
  int bottom=Math.Max(y+Dip(6),Height-TextRenderer.MeasureText("100",small).Height);
  var bounds=new Rectangle(0,bottom,Width,Math.Max(0,Height-bottom));
  TextRenderer.DrawText(g,Low,small,bounds,muted,TextFormatFlags.Left|TextFormatFlags.NoPadding);
  TextRenderer.DrawText(g,High,small,bounds,muted,TextFormatFlags.Right|TextFormatFlags.NoPadding);
  if(Focused)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
 }
 void MoveTo(int x){Value=Range.At((x-Start)/(double)(End-Start));}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Focus();Capture=true;MoveTo(e.X);}}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture&&e.Button==MouseButtons.Left)MoveTo(e.X);}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(e.Button==MouseButtons.Left)Capture=false;}
 protected override bool IsInputKey(Keys keyData)=>((keyData&Keys.KeyCode) is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown)||base.IsInputKey(keyData);
 protected override void OnKeyDown(KeyEventArgs e){switch(e.KeyCode){case Keys.Left:case Keys.Down:Value--;break;case Keys.Right:case Keys.Up:Value++;break;case Keys.Home:Value=minimum;break;case Keys.End:Value=maximum;break;case Keys.PageUp:Value+=Range.PageStep;break;case Keys.PageDown:Value-=Range.PageStep;break;default:base.OnKeyDown(e);return;}e.Handled=true;}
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
