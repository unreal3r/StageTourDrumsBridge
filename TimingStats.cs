using System;
using System.Diagnostics;
using System.Globalization;
internal sealed class TimingStats {
 readonly long[] bins=new long[10001]; // 0.1 ms, overflow at 1000 ms
 long count;double sum,max;
 public void Add(double ms){if(!double.IsFinite(ms)||ms<0)return;count++;sum+=ms;max=Math.Max(max,ms);bins[(int)Math.Min(10000,Math.Ceiling(ms*10))]++;}
 public static double Ms(long ticks)=>ticks*1000.0/Stopwatch.Frequency;
 double Percentile(double p){long target=(long)Math.Ceiling(count*p),n=0;for(int i=0;i<bins.Length;i++){n+=bins[i];if(n>=target)return i/10.0;}return 1000;}
 public string Report(string label)=>count==0?label+": n/a":FormattableString.Invariant($"{label}: n={count}; avg {sum/count:F3} ms; p50 {Percentile(.5):F1} ms; p99 {Percentile(.99):F1} ms; max {max:F3} ms");
}
