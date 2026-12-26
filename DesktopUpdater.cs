using System;
using System.IO;
using System.Net.Http;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

internal static class DesktopUpdater {
 const string Root="https://github.com/unreal3r/StageTourDrumsBridge/releases/download/";
#if LIGHTWEIGHT
 internal static readonly bool Lightweight=true;
#else
 internal static readonly bool Lightweight=false;
#endif
 internal static bool IsPublishedPath(string path)=>!String.IsNullOrWhiteSpace(path)&&Path.IsPathFullyQualified(path)&&Path.GetExtension(path).Equals(".exe",StringComparison.OrdinalIgnoreCase)&&!Path.GetFileName(path).Contains(".download-",StringComparison.OrdinalIgnoreCase);
 internal static string Edition=>Lightweight?"Lightweight":"Standalone";
 static readonly HttpClient Http=new HttpClient { Timeout=TimeSpan.FromMinutes(3) };
 internal static async Task<bool> Check(IWin32Window owner,Action<string> status,Action beforeRestart=null){
 string exe=Environment.ProcessPath;
 if(!IsPublishedPath(exe))throw new Exception("Run the published Windows executable from a writable folder to update.");
 status("Checking for updates...");
 string manifest=Lightweight?"desktop-lightweight-latest/update.json":"desktop-latest/update.json";
 using var doc=JsonDocument.Parse(await Http.GetStringAsync(Root+manifest));
 var root=doc.RootElement;
 string version=root.GetProperty("version").GetString();
 string hash=null;
 if(!Version.TryParse(version,out var remote)||!Version.TryParse(Bridge.Version,out var local))throw new Exception("Invalid update version.");
 if(remote<=local){status("Already up to date ("+Bridge.Version+")");return false;}
 if(Lightweight){if(!root.TryGetProperty("lightweightSha256",out var lightHash))throw new Exception("Lightweight update is not available; your current edition is retained.");hash=lightHash.GetString();}else if(root.TryGetProperty("sha256",out var standaloneHash))hash=standaloneHash.GetString();
 if(hash==null||hash.Length!=64)throw new Exception("Invalid update checksum.");
 if(MessageBox.Show(owner,"Install "+Edition+" version "+version+" and restart?","Update available",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes){status("Update cancelled");return false;}
 string staged=exe+".download-"+Guid.NewGuid().ToString("N")+".exe";
 try{
 status("Downloading "+version+"...");
 using(var response=await Http.GetAsync(Root+"desktop-v"+version+"/"+(Lightweight?"StageTourDrumsBridge-Lightweight.exe":"StageTourDrumsBridge.exe"),HttpCompletionOption.ResponseHeadersRead)){
 response.EnsureSuccessStatusCode();
 using var input=await response.Content.ReadAsStreamAsync();
 using var output=new FileStream(staged,FileMode.CreateNew,FileAccess.Write);
 await input.CopyToAsync(output);
 }
 using(var stream=File.OpenRead(staged)){if(!Convert.ToHexString(SHA256.HashData(stream)).Equals(hash,StringComparison.OrdinalIgnoreCase))throw new Exception("Update checksum mismatch.");}
 beforeRestart?.Invoke();status("Verified. Restarting...");
 // Launch the new binary from its staging path; it waits for this process to exit before replacing it.
 var psi=new ProcessStartInfo(staged){UseShellExecute=false};
 psi.ArgumentList.Add("--apply-update");psi.ArgumentList.Add(Environment.ProcessId.ToString());psi.ArgumentList.Add(exe);
 if(Process.Start(psi)==null)throw new Exception("Could not start update helper.");
 return true;
 }catch{try{File.Delete(staged);}catch{}throw;}
 }
 internal static void Apply(string[] args){
 string staged=Environment.ProcessPath;string target=args[2];string backup=target+".previous";
 try{
 if(!int.TryParse(args[1],out int pid)||!Path.GetDirectoryName(staged).Equals(Path.GetDirectoryName(target),StringComparison.OrdinalIgnoreCase)||!IsPublishedPath(target)||!staged.StartsWith(target+".download-",StringComparison.OrdinalIgnoreCase))throw new Exception("Invalid update target.");
 try{using var old=Process.GetProcessById(pid);if(!old.WaitForExit(30000))throw new Exception("Close the old bridge and retry.");}catch(ArgumentException){}
 string replacement=target+".replacement";
 File.Copy(staged,replacement,true);
 File.Replace(replacement,target,backup,true);
 try{var psi=new ProcessStartInfo(target){UseShellExecute=false};psi.ArgumentList.Add("--cleanup-update");psi.ArgumentList.Add(staged);if(Process.Start(psi)==null)throw new Exception("Restart failed.");}
 catch{File.Copy(backup,target,true);throw;}
 }catch(Exception ex){MessageBox.Show("Update failed: "+ex.Message+"\nYour previous executable is retained when possible.","Stage Tour update");}
 }
 internal static async void Cleanup(string path){
 string exe=Environment.ProcessPath;
 if(!path.StartsWith(exe+".download-",StringComparison.OrdinalIgnoreCase))return;
 for(int i=0;i<20;i++){try{File.Delete(path);return;}catch(IOException){await Task.Delay(500);}catch(UnauthorizedAccessException){await Task.Delay(500);}}
 }
}
