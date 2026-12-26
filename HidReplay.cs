using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

internal static class HidReplay {
 sealed class State {
  internal readonly InputDecoder Baseline=new InputDecoder(),Experimental=new InputDecoder(true),Adaptive=new InputDecoder(false,true);
  internal readonly long[] BaseCounts=new long[8],ExperimentalCounts=new long[8],AdaptiveCounts=new long[8];
  internal readonly double[] Last=new double[8],AdaptiveLast=new double[8];
  internal bool HasTime;internal double Time;
  internal long Reports,Filtered;
  internal State(){Array.Fill(Last,double.NegativeInfinity);Array.Fill(AdaptiveLast,double.NegativeInfinity);}
  internal void Step(uint bits,byte detail,double ms,int filter){
   if(HasTime&&ms<Time)throw new FormatException("Capture timestamps are not ordered within a device.");
   Time=ms;HasTime=true;Reports++;
   byte a=Baseline.Step(bits),b=Experimental.Step(bits),c=Adaptive.Step(bits,detail);
   for(int i=0;i<8;i++){
    if((a&(1<<i))!=0)BaseCounts[i]++;
    if((b&(1<<i))!=0){if(ms-Last[i]<filter)Filtered++;else{Last[i]=ms;ExperimentalCounts[i]++;}}
    if((c&(1<<i))!=0&&ms-AdaptiveLast[i]>=filter){AdaptiveLast[i]=ms;AdaptiveCounts[i]++;}
   }
  }
 }
 internal static string Compare(string path,int retriggerMs){
  if(new FileInfo(path).Length>64*1024*1024)throw new IOException("Capture exceeds the 64 MB replay limit.");
  retriggerMs=Math.Clamp(retriggerMs,0,50);var states=new Dictionary<int,State>();long skipped=0;int lineNumber=0;
  foreach(string line in File.ReadLines(path)){
   lineNumber++;if(String.IsNullOrWhiteSpace(line)||line.StartsWith("#")||line.StartsWith("arrival_ms,"))continue;
   string[] p=line.Split(',');
   if(p.Length!=6||!Double.TryParse(p[0],NumberStyles.Float,CultureInfo.InvariantCulture,out double ms)||!Double.IsFinite(ms)||ms<0||!Int32.TryParse(p[1],out int id)||id<1)throw new FormatException("Invalid capture row "+lineNumber);
   string hex=p[5].Trim();if(hex.Length!=10){skipped++;continue;}
   byte[] b;try{b=Convert.FromHexString(hex);}catch(FormatException){throw new FormatException("Invalid hex at row "+lineNumber);}
   if(b[0]!=0||b[4]!=0||(b[1]&~63)!=0||(b[2]&~3)!=0){skipped++;continue;}
   if(!states.TryGetValue(id,out State state)){if(states.Count>=64)throw new FormatException("Too many devices in capture.");state=new State();states.Add(id,state);}
   state.Step((uint)(b[1]|(b[2]<<8)),b[3],ms,retriggerMs);
  }
  var result=new StringBuilder();result.AppendLine("--- Offline HID replay (no MIDI) ---");
  result.AppendLine("Baseline vs conservative vs adaptive + "+retriggerMs+" ms retrigger filter. First report decoded; no live snare identification. Device streams kept separate.");
  result.AppendLine("Compatible report streams: "+states.Count+"; other reports skipped: "+skipped);
  string[] names={"Snare","Kick","Hi-hat","Crash","Ride","Yellow tom","Blue tom","Green tom"};
  foreach(var entry in states){
   State s=entry.Value;result.AppendLine("Device "+entry.Key+": "+s.Reports+" reports; ambiguous reports "+s.Experimental.AmbiguousReports+"; ambiguity-suppressed edges "+s.Experimental.SuppressedEdges+"; retrigger-filtered edges "+s.Filtered);
   for(int i=0;i<8;i++)result.AppendLine(names[i]+": "+s.BaseCounts[i]+" baseline / "+s.ExperimentalCounts[i]+" conservative / "+s.AdaptiveCounts[i]+" adaptive");
  }
  result.AppendLine("Counts are decoded edges, not physical ground truth. Review marked strikes and compare with actual playing.");
  return result.ToString();
 }
}
