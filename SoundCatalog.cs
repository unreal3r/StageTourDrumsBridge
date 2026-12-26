using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Collections.Generic;

internal sealed record PackDefinition(string Name,string Slug,string Hash,int Count,int MB,string Credit,string Description,string[] Map){
 internal string Folder=>Path.Combine(SoundPack.Root,Slug+"-v1");
 internal string Source=>"https://audizer.com/free-drum-kits/"+Slug+"/";
 internal string Url=>"https://audizer.com/sample-packs/"+Slug+"-wav.zip";
 internal string Sample(string instrument,string strength)=>Path.Combine(Folder,Name+" - "+instrument+" ("+strength+").wav");
 internal bool Installed=>File.Exists(Path.Combine(Folder,"LICENSE.txt"))&&Directory.EnumerateFiles(Folder,"*.wav").Count()==Count;
 internal bool FullKit=>Map!=null;
 public override string ToString()=>Name+" — "+Description+" ("+MB+" MB)";
}
internal static class SoundCatalog {
 internal static readonly PackDefinition[] Packs={
  new("Unruly","unruly-snares","059be44ec4f7357da82afa4371dc1366bc5398c68a4733b4a68d8ccfc9762578",63,43,"Unruly Drums by Karoryfer Samples","Buzzy indie / alternative",new[]{"Snare 14","Kick","Closed Hat","Crash","Ride","High Tom 13","Mid Tom 14","Low Tom 22","Open Hat","Pedal Hat"}),
  new("Frankensnare","frankensnare","855f823c99a836b0c8ef13e6084c19ff12bf06281fa00402b2d684ceabd97e48",55,17,"Frankensnare by Karoryfer Samples","16 snare sounds and extras",null),
  new("Gogodze Seventies","gogodze-seventies","6f2c91582c3697235ccf8538e744cbaff0a0a4c0b1ab4d005294f03d04af7af9",39,16,"Gogodze Phu Vol II by Karoryfer Samples","Dry vintage funk; no cymbals",null),
  new("Virtuosity Jazz","virtuosity-jazz","343f5ac36ca5aa4f0a018a0746c4db71d6fdd3e8ed714885c6af2cf809a0c21c",57,50,"Virtuosity Drums by Versilian Studios, performed by Austin McMahon","Jazz / soul",new[]{"Snare","Kick","Closed Hat","Crash","Ride","Rack Tom","Rack Tom","Floor Tom","Open Hat","Pedal Hat"}),
  new("Swirly Brushes","swirly-brushes","edb26ad7ed2f6b08c92aa536d66aabb2438d39924dea3546d1422ecb53da9e36",74,38,"Swirly Drums by Karoryfer Samples","Brushes / acoustic",new[]{"Snare","Marching Kick","Closed Hat","Crash","Ride","Tom 10","Tom 13","Tom 16","Open Hat","Pedal Hat"}),
  new("Virtuosity Percussion","virtuosity-percussion","a252308746be97c1d96453adc3d3e2fa831014af3dcde362cbca86bced02e763",53,14,"Virtuosity Drums by Versilian Studios, performed by Austin McMahon","Hand percussion and extras",null)
 };
 internal static IEnumerable<SoundPreset> FactoryPresets(){
  foreach(var pack in Packs.Where(p=>p.FullKit&&p.Installed))foreach(string strength in new[]{"medium","hard","soft"}){
   var p=new SoundPreset{Name=pack.Name+" — "+char.ToUpperInvariant(strength[0])+strength.Substring(1)};
   bool valid=true;
   for(int i=0;i<10;i++){
    string file=pack.Sample(pack.Map[i],strength);
    if(!File.Exists(file)){valid=false;break;}
    p.Slots[i].File=file;
   }
   if(valid){if(pack.Slug=="virtuosity-jazz")p.Slots[6].Pitch=-4;yield return p;}
  }
 }
 internal static bool Reserved(string name)=>name.StartsWith("Big Rusty — ",StringComparison.OrdinalIgnoreCase)||Packs.Any(p=>name.StartsWith(p.Name+" — ",StringComparison.OrdinalIgnoreCase));
 internal static async Task Install(PackDefinition pack,Action<string> progress){
  if(pack.Installed)return;
  Directory.CreateDirectory(SoundPack.Root);
  string temp=Path.Combine(SoundPack.Root,".download-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
  try{
   string zip=Path.Combine(temp,"pack.zip");
   using var http=new HttpClient{Timeout=TimeSpan.FromMinutes(5)};
   using(var response=await http.GetAsync(pack.Url,HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false)){
    response.EnsureSuccessStatusCode();using var source=await response.Content.ReadAsStreamAsync().ConfigureAwait(false);using var dest=File.Create(zip);
    var bytes=new byte[65536];long total=0;int n;while((n=await source.ReadAsync(bytes).ConfigureAwait(false))>0){total+=n;if(total>100_000_000)throw new InvalidDataException("Sound pack exceeds download limit.");await dest.WriteAsync(bytes.AsMemory(0,n)).ConfigureAwait(false);}
   }
   progress?.Invoke("Verifying "+pack.Name+"...");
   using(var file=File.OpenRead(zip))if(!Convert.ToHexString(SHA256.HashData(file)).Equals(pack.Hash,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Published checksum mismatch. Nothing installed.");
   using(var archive=ZipFile.OpenRead(zip)){
    var waves=archive.Entries.Where(x=>x.Name.EndsWith(".wav",StringComparison.OrdinalIgnoreCase)).ToArray();
    if(waves.Length!=pack.Count)throw new InvalidDataException("Unexpected WAV count.");
    var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);long total=0;
    foreach(var entry in waves){
     if(entry.Length>20_000_000||(total+=entry.Length)>150_000_000||Path.GetFileName(entry.Name)!=entry.Name||!entry.Name.StartsWith(pack.Name+" - ",StringComparison.Ordinal)||!names.Add(entry.Name))throw new InvalidDataException("Invalid or duplicate sample.");
     string path=Path.Combine(temp,entry.Name);entry.ExtractToFile(path);using var sample=File.OpenRead(path);WaveSample.Read(sample,48000);
    }
    var license=archive.Entries.SingleOrDefault(x=>String.Equals(x.Name,"LICENSE.txt",StringComparison.OrdinalIgnoreCase));
    if(license==null||license.Length>100_000)throw new InvalidDataException("Missing sound pack license.");license.ExtractToFile(Path.Combine(temp,"LICENSE.txt"));
   }
   if(pack.FullKit&&!pack.Map.All(instrument=>File.Exists(Path.Combine(temp,pack.Name+" - "+instrument+" (medium).wav"))))throw new InvalidDataException("Missing default medium articulation.");
   File.Delete(zip);File.WriteAllText(Path.Combine(temp,"SOURCE.txt"),pack.Credit+"; stereo one-shots by Audizer; CC0 1.0."+Environment.NewLine+pack.Source+Environment.NewLine+"Archive SHA256: "+pack.Hash);
   if(Directory.Exists(pack.Folder))throw new IOException("Incomplete sound pack folder: "+pack.Folder);
   Directory.Move(temp,pack.Folder);
  }finally{if(Directory.Exists(temp))try{Directory.Delete(temp,true);}catch{}}
 }
}
