using System;
using System.IO;
using Microsoft.Win32;

internal static class WindowsStartup {
 const string Key=@"Software\Microsoft\Windows\CurrentVersion\Run";
 const string Name="StageTourDrumsBridge";
 internal static bool Enabled {
  get{using var key=Registry.CurrentUser.OpenSubKey(Key);return key?.GetValue(Name) is string s&&!String.IsNullOrWhiteSpace(s);}
 }
 internal static void Set(bool enabled){
  using var key=Registry.CurrentUser.CreateSubKey(Key,true);
  if(!enabled){key.DeleteValue(Name,false);return;}
  string exe=Environment.ProcessPath;
  if(String.IsNullOrWhiteSpace(exe)||!Path.GetFileName(exe).Equals("StageTourDrumsBridge.exe",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Run the published executable from its permanent folder first.");
  key.SetValue(Name,"\""+exe+"\" --startup",RegistryValueKind.String);
 }
}
