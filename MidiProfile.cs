using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;

internal sealed class MidiProfile {
 public string Name {get;set;}="Stage Tour / SD3";
 public int[] Notes {get;set;}=new[]{38,36,42,49,51,48,43,41,46,44};
 public int Channel {get;set;}=1;
 public int Velocity {get;set;}=100;
 public int Duration {get;set;}=20;
 internal static MidiProfile Default()=>new MidiProfile();
 internal MidiProfile Snapshot(){
  if(String.IsNullOrWhiteSpace(Name)||Name.Length>80||Notes==null||Notes.Length!=10||Channel<1||Channel>16||Velocity<1||Velocity>127||Duration<1||Duration>500)throw new ArgumentException("Invalid MIDI profile.");
  foreach(int n in Notes)if(n<0||n>127)throw new ArgumentException("MIDI notes must be 0–127.");
  return new MidiProfile{Name=Name.Trim(),Notes=(int[])Notes.Clone(),Channel=Channel,Velocity=Velocity,Duration=Duration};
 }
 internal uint Message(int note,int velocity)=> (uint)((velocity==0?0x80:0x90)|(Channel-1)|(note<<8)|(velocity<<16));
 internal static string Folder=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StageTourDrumsBridge");
 internal static string LibraryPath=>Path.Combine(Folder,"profiles.json");
 internal static List<MidiProfile> Load(){
  var profiles=new List<MidiProfile>{Default()};
  if(!File.Exists(LibraryPath))return profiles;
  var saved=JsonSerializer.Deserialize<List<MidiProfile>>(File.ReadAllText(LibraryPath))??new List<MidiProfile>();
  foreach(var item in saved){var p=item.Snapshot();if(!profiles.Exists(x=>String.Equals(x.Name,p.Name,StringComparison.OrdinalIgnoreCase)))profiles.Add(p);}
  return profiles;
 }
 internal static void Save(List<MidiProfile> profiles){
  Directory.CreateDirectory(Folder);var custom=new List<MidiProfile>();
  foreach(var p in profiles)if(!String.Equals(p.Name,Default().Name,StringComparison.OrdinalIgnoreCase))custom.Add(p.Snapshot());
  string tmp=LibraryPath+".tmp";File.WriteAllText(tmp,JsonSerializer.Serialize(custom,new JsonSerializerOptions{WriteIndented=true}));File.Move(tmp,LibraryPath,true);
 }
}
