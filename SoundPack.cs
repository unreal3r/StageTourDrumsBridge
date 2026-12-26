using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading.Tasks;

internal static class SoundPack {
 internal const string Name="Big Rusty — Acoustic";
 internal const string Source="https://audizer.com/free-drum-kits/big-rusty/";
 const string Url="https://audizer.com/sample-packs/big-rusty-wav.zip";
 const string Hash="f27eea5295e25bd9ae0bd5895b71514902cd0ba6294f6066951614380705253d";
 internal static readonly string[] Instruments={"Snare","Kick","Closed Hat","Crash","Ride","Tom 14","Tom 15","Floor Tom 22","Open Hat","Pedal Hat"};
 internal static string Root=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StageTourDrumsBridge","SoundPacks");
 internal static string FullFolder=>Path.Combine(Root,"BigRusty-v2");
 internal static bool FullInstalled=>File.Exists(Path.Combine(FullFolder,"LICENSE.txt"))&&Instruments.All(x=>File.Exists(Path.Combine(FullFolder,"Big Rusty - "+x+" (medium).wav")));
 internal static string Folder=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StageTourDrumsBridge","SoundPacks","BigRusty-v1");
 internal static string FileAt(string folder,int i)=>Path.Combine(folder,i.ToString("00")+".wav");
 internal static bool Installed=>File.Exists(Path.Combine(Folder,"LICENSE.txt"))&&Enumerable.Range(0,10).All(i=>File.Exists(FileAt(Folder,i)));
 internal static float[][] Load(int rate){
  if(!Installed)throw new InvalidOperationException("Download the acoustic kit first.");
  var samples=new float[10][];for(int i=0;i<10;i++){using var file=File.OpenRead(FileAt(Folder,i));samples[i]=WaveSample.Read(file,rate);}return samples;
 }
 internal static async Task Install(Action<string> progress){
  if(FullInstalled)return;
  string parent=Root;Directory.CreateDirectory(parent);
  string temp=Path.Combine(parent,".download-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
  try{
   string zip=Path.Combine(temp,"pack.zip");
   using var http=new HttpClient{Timeout=TimeSpan.FromMinutes(5)};
   using(var response=await http.GetAsync(Url,HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false)){
    response.EnsureSuccessStatusCode();using var source=await response.Content.ReadAsStreamAsync().ConfigureAwait(false);using var dest=File.Create(zip);
    var bytes=new byte[65536];long total=0;int n;while((n=await source.ReadAsync(bytes).ConfigureAwait(false))>0){total+=n;if(total>100_000_000)throw new InvalidDataException("Sound pack exceeds download limit.");await dest.WriteAsync(bytes.AsMemory(0,n)).ConfigureAwait(false);}
   }
   progress?.Invoke("Verifying sound pack...");
   using(var file=File.OpenRead(zip))if(!Convert.ToHexString(SHA256.HashData(file)).Equals(Hash,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Sound pack checksum differs from the published checksum. Nothing installed.");
   using(var archive=ZipFile.OpenRead(zip)){
    var waves=archive.Entries.Where(x=>x.Name.EndsWith(".wav",StringComparison.OrdinalIgnoreCase)).ToArray();
    if(waves.Length!=63)throw new InvalidDataException("Expected 63 Big Rusty WAV samples.");
    long total=0;foreach(var entry in waves){
     if(entry.Length>20_000_000||(total+=entry.Length)>150_000_000||Path.GetFileName(entry.Name)!=entry.Name)throw new InvalidDataException("Invalid sample archive.");
     entry.ExtractToFile(Path.Combine(temp,entry.Name));using var sample=File.OpenRead(Path.Combine(temp,entry.Name));WaveSample.Read(sample,48000);
    }
    foreach(string instrument in Instruments)foreach(string strength in new[]{"soft","medium","hard"})if(!File.Exists(Path.Combine(temp,"Big Rusty - "+instrument+" ("+strength+").wav")))throw new InvalidDataException("Missing "+instrument+" "+strength);
    var license=archive.Entries.SingleOrDefault(x=>String.Equals(x.Name,"LICENSE.txt",StringComparison.OrdinalIgnoreCase));
    if(license==null||license.Length>100_000)throw new InvalidDataException("Missing sound pack license.");license.ExtractToFile(Path.Combine(temp,"LICENSE.txt"));
   }
   File.Delete(zip);File.WriteAllText(Path.Combine(temp,"SOURCE.txt"),"Big Rusty Drums by Karoryfer Samples; stereo Punchy mix by Audizer; CC0 1.0; all recorded strengths. "+Source+Environment.NewLine+"Archive SHA256: "+Hash);
   if(Directory.Exists(FullFolder))throw new IOException("Incomplete full pack folder: "+FullFolder);
   Directory.Move(temp,FullFolder);
  }finally{if(Directory.Exists(temp))try{Directory.Delete(temp,true);}catch{}}
 }
}
