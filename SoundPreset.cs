using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

internal sealed class SoundSlot {
 public string File{get;set;}="";
 public int Volume{get;set;}=100;
 public int Pan{get;set;}
 public int Pitch{get;set;}
 internal SoundSlot Copy()=>new SoundSlot{File=File,Volume=Volume,Pan=Pan,Pitch=Pitch};
}
internal sealed class SoundPreset {
 public string Name{get;set;}="";
 public SoundSlot[] Slots{get;set;}=Enumerable.Range(0,10).Select(_=>new SoundSlot()).ToArray();
 internal static readonly string[] Labels={"Snare","Kick","Closed hi-hat","Crash","Ride","Tom 1","Tom 2","Tom 3","Open hi-hat","Pedal close"};
 internal static string Library=>Path.Combine(SoundPack.Root,"presets.json");
 internal static string Imports=>Path.Combine(SoundPack.Root,"Imported");
 internal SoundPreset Copy()=>new SoundPreset{Name=Name,Slots=Slots.Select(s=>s.Copy()).ToArray()};
 internal static SoundPreset Factory(string strength){
  var p=new SoundPreset{Name="Big Rusty — "+(strength=="hard"?"Hard":"Medium")};
  for(int i=0;i<10;i++)p.Slots[i].File=SoundPack.FullInstalled?Path.Combine(SoundPack.FullFolder,"Big Rusty - "+SoundPack.Instruments[i]+" ("+strength+").wav"):SoundPack.FileAt(SoundPack.Folder,i);
  return p;
 }
 internal static List<SoundPreset> Load(){
  var list=new List<SoundPreset>();if(!File.Exists(Library))return list;
  foreach(var p in JsonSerializer.Deserialize<List<SoundPreset>>(File.ReadAllText(Library))??new List<SoundPreset>()){p.Validate();if(!list.Any(x=>String.Equals(x.Name,p.Name,StringComparison.OrdinalIgnoreCase)))list.Add(p);}
  return list;
 }
 internal void Validate(){
  if(String.IsNullOrWhiteSpace(Name)||Name.Length>80||Slots==null||Slots.Length!=10)throw new InvalidDataException("Invalid kit preset.");
  foreach(var s in Slots)if(s==null||String.IsNullOrWhiteSpace(s.File)||s.Volume<0||s.Volume>150||s.Pan< -100||s.Pan>100||s.Pitch< -12||s.Pitch>12)throw new InvalidDataException("Invalid instrument settings.");
 }
 internal static void Save(List<SoundPreset> presets){foreach(var p in presets)p.Validate();Directory.CreateDirectory(SoundPack.Root);string tmp=Library+".tmp";File.WriteAllText(tmp,JsonSerializer.Serialize(presets,new JsonSerializerOptions{WriteIndented=true}));File.Move(tmp,Library,true);}
 internal static string Import(string path){
  using(var f=File.OpenRead(path))WaveSample.Read(f,48000);
  Directory.CreateDirectory(Imports);string dest=Path.Combine(Imports,Guid.NewGuid().ToString("N")+" - "+Path.GetFileName(path));File.Copy(path,dest);return dest;
 }
 internal static string[] Samples()=>Directory.Exists(SoundPack.Root)?Directory.EnumerateFiles(SoundPack.Root,"*.wav",SearchOption.AllDirectories).Where(x=>!x.Contains(Path.DirectorySeparatorChar+".download-")&&!x.StartsWith(SoundPack.Folder+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)).OrderBy(x=>Path.GetFileName(x)).ToArray():Array.Empty<string>();
 internal static float[] ReadSlot(SoundSlot s,int rate){
  using var f=File.OpenRead(s.File);var a=WaveSample.Read(f,rate);
  double speed=Math.Pow(2,s.Pitch/12.0);int frames=a.Length/2;int n=Math.Max(1,(int)Math.Round(frames/speed));var output=new float[n*2];
  float l=s.Volume/100f*(s.Pan>0?1-s.Pan/100f:1),r=s.Volume/100f*(s.Pan<0?1+s.Pan/100f:1);
  for(int i=0;i<n;i++){double pos=i*speed;int x=Math.Min(frames-1,(int)pos),y=Math.Min(frames-1,x+1);float t=(float)(pos-x);output[i*2]=(a[x*2]+(a[y*2]-a[x*2])*t)*l;output[i*2+1]=(a[x*2+1]+(a[y*2+1]-a[x*2+1])*t)*r;}
  return output;
 }
 internal float[][] Bank(int rate){Validate();return Slots.Select(x=>ReadSlot(x,rate)).ToArray();}
}
