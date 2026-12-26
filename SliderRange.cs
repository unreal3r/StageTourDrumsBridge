using System;
internal readonly record struct SliderRange(int Minimum,int Maximum){
 internal int Clamp(int value)=>Math.Clamp(value,Minimum,Maximum);
 internal double Fraction(int value)=>(Clamp(value)-Minimum)/(double)(Maximum-Minimum);
 internal int At(double fraction)=>Clamp(Minimum+(int)Math.Round(Math.Clamp(fraction,0,1)*(Maximum-Minimum),MidpointRounding.AwayFromZero));
 internal int PageStep=>Math.Max(1,(Maximum-Minimum)/10);
}
