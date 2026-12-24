using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.IO;
using System.Text;

internal sealed class HidCapture : NativeWindow, IDisposable {
 [StructLayout(LayoutKind.Sequential)] struct Registration {public ushort page,usage;public uint flags;public IntPtr target;}
 [StructLayout(LayoutKind.Sequential)] struct Header {public uint type,size;public IntPtr device,param;}
 [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterRawInputDevices(Registration[] devices,uint count,uint size);
 [DllImport("user32.dll",SetLastError=true)] static extern uint GetRawInputData(IntPtr raw,uint command,IntPtr data,ref uint size,uint header);
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern uint GetRawInputDeviceInfo(IntPtr device,uint command,StringBuilder data,ref uint size);
 readonly Dictionary<IntPtr,int> ids=new Dictionary<IntPtr,int>();
 readonly Dictionary<IntPtr,long> previous=new Dictionary<IntPtr,long>();
 readonly Dictionary<IntPtr,string> last=new Dictionary<IntPtr,string>();
 readonly Stopwatch clock=Stopwatch.StartNew();
 readonly StreamWriter writer;
 readonly Action<string> notify;
 bool disposed;
 public string FilePath {get;}
 public HidCapture(Action<string> notify){
 this.notify=notify;
 FilePath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StageTourDrumsBridge","hid-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+".csv");
 Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
 writer=new StreamWriter(FilePath,false,new UTF8Encoding(false));
 writer.WriteLine("arrival_ms,device,report_index,report_count,gap_ms,hex");
 try{
 CreateHandle(new CreateParams{Caption="Stage Tour HID diagnostics"});
 var regs=new[]{new Registration{page=1,usage=4,flags=0x100,target=Handle},new Registration{page=1,usage=5,flags=0x100,target=Handle},new Registration{page=1,usage=8,flags=0x100,target=Handle}};
 if(!RegisterRawInputDevices(regs,(uint)regs.Length,(uint)Marshal.SizeOf<Registration>()))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
 }catch{Dispose();throw;}
 }
 protected override void WndProc(ref Message m){
 if(m.Msg==0x00FF&&!disposed){try{Read(m.LParam);}catch(Exception ex){notify("HID capture error: "+ex.Message);}}
 base.WndProc(ref m);
 }
 void Read(IntPtr raw){
 long arrival=clock.ElapsedTicks;
 uint size=0,hs=(uint)Marshal.SizeOf<Header>();
 if(GetRawInputData(raw,0x10000003,IntPtr.Zero,ref size,hs)==uint.MaxValue||size<hs+8||size>1048576)return;
 IntPtr p=Marshal.AllocHGlobal((int)size);
 try{
 if(GetRawInputData(raw,0x10000003,p,ref size,hs)!=size)return;
 var h=Marshal.PtrToStructure<Header>(p);if(h.type!=2)return;
 int reportSize=Marshal.ReadInt32(p,(int)hs), count=Marshal.ReadInt32(p,(int)hs+4);
 if(reportSize<=0||count<=0||(long)reportSize*count>size-hs-8)return;
 if(!ids.TryGetValue(h.device,out int id)){
 id=ids.Count+1;ids[h.device]=id;
 uint chars=0;GetRawInputDeviceInfo(h.device,0x20000007,null,ref chars);
 var name=new StringBuilder((int)Math.Min(chars+1,32768u));
 if(chars>0&&chars<32768)GetRawInputDeviceInfo(h.device,0x20000007,name,ref chars);
 // Do not write full device paths, which can include a hardware serial.
 string path=name.ToString();var match=System.Text.RegularExpressions.Regex.Match(path,@"VID_[0-9A-Fa-f]{4}&PID_[0-9A-Fa-f]{4}");
 notify("HID device "+id+": "+(match.Success?match.Value:"unknown VID/PID"));
 }
 double ms=arrival*1000.0/Stopwatch.Frequency;
 string gap=previous.TryGetValue(h.device,out long prior)?((arrival-prior)*1000.0/Stopwatch.Frequency).ToString("F3",System.Globalization.CultureInfo.InvariantCulture):"";
 previous[h.device]=arrival;
 byte[] bytes=new byte[reportSize];
 for(int i=0;i<count;i++){
 Marshal.Copy(IntPtr.Add(p,(int)hs+8+i*reportSize),bytes,0,reportSize);
 string hex=Convert.ToHexString(bytes);
 writer.WriteLine(FormattableString.Invariant($"{ms:F3},{id},{i},{count},{(i==0?gap:"")},{hex}"));
 if(!last.TryGetValue(h.device,out string old)||old!=hex){last[h.device]=hex;notify("HID "+id+"  "+hex);}
 }
 }finally{Marshal.FreeHGlobal(p);}
 }
 public void Mark(string label){writer.WriteLine("# "+label);}
 public void Dispose(){
 if(disposed)return;disposed=true;
 var regs=new[]{new Registration{page=1,usage=4,flags=1},new Registration{page=1,usage=5,flags=1},new Registration{page=1,usage=8,flags=1}};
 RegisterRawInputDevices(regs,(uint)regs.Length,(uint)Marshal.SizeOf<Registration>());
 if(Handle!=IntPtr.Zero)DestroyHandle();writer.Dispose();
 }
}
