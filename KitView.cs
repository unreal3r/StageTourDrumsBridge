using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;

internal sealed class KitView : Control {
 readonly string[] labels={"Snare","Kick","Hi-hat","Crash","Ride","Tom 1","Tom 2","Tom 3","Hi-hat pedal"};
 readonly Color[] colors={Color.FromArgb(239,82,82),Color.Silver,Color.Gold,Color.DodgerBlue,Color.MediumSeaGreen,Color.Gold,Color.DodgerBlue,Color.MediumSeaGreen,Color.Gold};
 readonly PointF[] positions={new PointF(80,144),new PointF(420,232),new PointF(90,49),new PointF(300,36),new PointF(510,49),new PointF(220,130),new PointF(360,130),new PointF(500,144),new PointF(180,232)};
 readonly long[] counts=new long[9],last=new long[9];
 internal bool VirtualMode{get;set;}
 internal bool LeftHanded{get;set;}
 internal event Action<DrumPad> PadClicked;
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(!VirtualMode||e.Button!=MouseButtons.Left)return;float scale=Math.Min(Width/610f,Height/300f);if(scale<=0)return;float x=(e.X-(Width-610*scale)/2)/scale,y=(e.Y-(Height-300*scale)/2)/scale;for(int i=0;i<positions.Length;i++){var p=positions[i];bool pedalShape=i==1||i==8,cymbal=i>=2&&i<=4;float rx=pedalShape?24:cymbal?44:35,ry=pedalShape?22:cymbal?16:35;float dx=(x-p.X)/rx,dy=(y-p.Y)/ry;if(pedalShape?Math.Abs(dx)<=1&&Math.Abs(dy)<=1:dx*dx+dy*dy<=1){PadClicked?.Invoke((DrumPad)i);return;}}}
 bool connected;int pedal=-1;bool animating;
 public KitView(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);Size=new Size(610,300);AccessibleName="Live drum kit activity";}
 internal void RefreshActivity(){
  bool change=connected!=KitActivity.Connected||pedal!=KitActivity.Pedal;connected=KitActivity.Connected;pedal=KitActivity.Pedal;
  long now=Stopwatch.GetTimestamp();bool active=false;
  for(int i=0;i<9;i++){long n=Interlocked.Read(ref KitActivity.Counts[i]),t=Interlocked.Read(ref KitActivity.LastHit[i]);change|=n!=counts[i]||t!=last[i];counts[i]=n;last[i]=t;active|=connected&&t!=0&&now-t<Stopwatch.Frequency/5;}
  if(change||active||animating)Invalidate();animating=active;
 }
 // Keep up to six digits exact; very long sessions use compact invariant notation.
 internal static string FormatCounter(long n){
  if(n<1000000)return n.ToString(System.Globalization.CultureInfo.InvariantCulture);
  double value=n;string[] units={"","K","M","B","T","Q","Qi"};
  int unit=0;while(value>=1000&&unit<units.Length-1){value/=1000;unit++;}
  if(Math.Round(value,1)>=1000&&unit<units.Length-1){value/=1000;unit++;}
  return value.ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)+units[unit];
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;g.Clear(Color.FromArgb(23,25,30));
  float scale=Math.Min(Width/610f,Height/300f);if(scale<=0)return;g.TranslateTransform((Width-610*scale)/2,(Height-300*scale)/2);g.ScaleTransform(scale,scale);
  using var panel=new SolidBrush(Color.FromArgb(30,34,41));g.FillRectangle(panel,0,0,610,300);
  using var header=new SolidBrush(connected?Color.MediumSeaGreen:Color.FromArgb(150,160,174));
  using var titleFont=new Font("Segoe UI",13.333f,FontStyle.Bold,GraphicsUnit.Pixel);using var labelFont=new Font("Segoe UI",12,FontStyle.Regular,GraphicsUnit.Pixel);using var smallFont=new Font("Segoe UI",10.667f,FontStyle.Regular,GraphicsUnit.Pixel);
  g.DrawString(connected?(VirtualMode?"VIRTUAL KIT  |  ":(LeftHanded?"LEFTY KIT  |  ":"LIVE KIT  |  "))+(KitActivity.DoubleKick&&!VirtualMode?"DOUBLE KICK":pedal==1?"HI-HAT OPEN":pedal==0?"HI-HAT CLOSED":"HI-HAT UNKNOWN"):"LIVE KIT  |  WAITING FOR INPUT",titleFont,header,12,8);
  using var rack=new Pen(Color.FromArgb(55,63,74),3);
  g.DrawLine(rack,65,84,545,84);g.DrawLine(rack,65,84,65,180);g.DrawLine(rack,545,84,545,180);
  long now=Stopwatch.GetTimestamp();
  using var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
  for(int i=0;i<9;i++){
   PointF p=positions[(int)DrumInput.MapPhysical((DrumPad)i,LeftHanded&&!VirtualMode)];Color accent=colors[(int)DrumInput.MapPhysical((DrumPad)i,LeftHanded&&!VirtualMode)];double elapsed=(now-last[i])*1000.0/Stopwatch.Frequency;float glow=connected&&last[i]!=0?(float)Math.Clamp(1-elapsed/200,0,1):0;
   bool cymbal=i>=2&&i<=4,pedalShape=i==1||i==8;float w=pedalShape?48:cymbal?88:70,h=pedalShape?44:cymbal?32:70;
   var r=new RectangleF(p.X-w/2,p.Y-h/2,w,h);
   using var fill=new SolidBrush(Color.FromArgb((int)(42+(accent.R-42)*glow),(int)(47+(accent.G-47)*glow),(int)(56+(accent.B-56)*glow)));
   using var outline=new Pen(connected?accent:Color.FromArgb(98,109,124),2.5f);
   using var center=new SolidBrush(Color.FromArgb(220,226,235));using var muted=new SolidBrush(Color.FromArgb(155,166,181));
   if(pedalShape){g.FillRectangle(fill,r);g.DrawRectangle(outline,r.X,r.Y,r.Width,r.Height);using var tread=new Pen(Color.FromArgb(120,130,143));for(int j=1;j<=4;j++)g.DrawLine(tread,r.Left+8,r.Top+j*8,r.Right-8,r.Top+j*8);}
   else{g.FillEllipse(fill,r);g.DrawEllipse(outline,r);using var inner=new Pen(Color.FromArgb(95,105,118));g.DrawEllipse(inner,r.X+7,r.Y+5,r.Width-14,r.Height-10);}
   string counter=FormatCounter(counts[i]);
   // Measure against the actual instrument width, not the label area.
   float available=w-10;
   float fontSize=titleFont.Size;
   using(var measureFormat=new StringFormat(StringFormat.GenericTypographic)){
    float measured=g.MeasureString(counter,titleFont,PointF.Empty,measureFormat).Width;
    if(measured>available)fontSize=Math.Max(6.5f,fontSize*available/measured);
   }
   using(var counterFont=new Font(titleFont.FontFamily,fontSize,FontStyle.Bold,GraphicsUnit.Pixel))
    g.DrawString(counter,counterFont,center,new RectangleF(p.X-available/2,p.Y-12,available,24),fmt);
   g.DrawString(i==8&&KitActivity.DoubleKick&&!VirtualMode?"Kick 2":labels[i],labelFont,center,new RectangleF(p.X-62,r.Bottom+3,124,18),fmt);
  }
  using var footer=new SolidBrush(Color.FromArgb(150,160,174));
  g.DrawString(KitActivity.DoubleKick&&!VirtualMode?"Session counters  |  both pedals trigger kick":"Session counters  |  pedal counts state changes  |  colours indicate decoded input",smallFont,footer,12,283);
 }
}
