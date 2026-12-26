// Pixel metrics shared by the editor and platform-neutral layout regression tests.
internal readonly record struct EditorMetrics(int Gap,int Label,int Combo,int Field,int Button,int Glyph,int Padding){
 internal int Group=>2*Label+Combo+Field+Button+4*Gap;
 internal int Card(int slots)=>2*Padding+Glyph+slots*Group+slots*Gap;
}
