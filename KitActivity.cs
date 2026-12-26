using System;
using System.Diagnostics;
using System.Threading;

internal static class KitActivity {
 // Same physical order as both input decoders; index 8 is the hi-hat pedal.
 internal static readonly long[] Counts=new long[9], LastHit=new long[9];
 static int pedal=-1,connected,doubleKick;
 internal static bool DoubleKick{get=>Volatile.Read(ref doubleKick)!=0;set=>Volatile.Write(ref doubleKick,value?1:0);}
 internal static void SetPedalQuiet(bool open)=>Volatile.Write(ref pedal,open?1:0);
 internal static int Pedal=>Volatile.Read(ref pedal);
 internal static bool Connected=>Volatile.Read(ref connected)!=0;
 internal static void Reset(){for(int i=0;i<9;i++){Interlocked.Exchange(ref Counts[i],0);Interlocked.Exchange(ref LastHit[i],0);}Disconnect();}
 internal static void Disconnect(){Volatile.Write(ref connected,0);Volatile.Write(ref pedal,-1);}
 internal static void Connect(bool open){Volatile.Write(ref pedal,open?1:0);Volatile.Write(ref connected,1);}
 internal static void Hit(int index){Interlocked.Increment(ref Counts[index]);Interlocked.Exchange(ref LastHit[index],Stopwatch.GetTimestamp());}
 internal static void PedalState(bool open){int value=open?1:0;int before=Interlocked.Exchange(ref pedal,value);if(before>=0&&before!=value)Hit(8);}
}
