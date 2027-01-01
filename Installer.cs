using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

// Single source for all human-readable version displays; never hardcode a release label.
internal static class AppVersion {
 internal static readonly string Number=typeof(AppVersion).Assembly.GetName().Version.ToString(3);
 internal static readonly string SettingsLabel="Version "+Number;
 internal static readonly string MenuLabel=SettingsLabel+" preview";
 internal static readonly string TrayLabel="Tempo "+Number+" (preview)";
}

static class Installer {
 public static string Dir {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Tempo");}}
 public static string Exe {get{return Path.Combine(Dir,"Tempo.exe");}}
 const string Key=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Tempo";
 const string Run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 public static bool IsInstalled {get{return File.Exists(Exe);}}
 public static bool RunningInstalled {get{return string.Equals(Application.ExecutablePath,Exe,StringComparison.OrdinalIgnoreCase);}}
 static string Quote(string s){return "\""+s+"\"";}
 static void Start(string exe,string args){Process.Start(new ProcessStartInfo(exe,args){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe)});}
 static void WaitFor(int pid){if(pid<=0)return;try{using(var p=Process.GetProcessById(pid)){if(!p.WaitForExit(20000))throw new IOException("Tempo is still running. Exit it and try again.");}}catch(ArgumentException){}}
 public static void Install(bool quiet,int parent){
  WaitFor(parent);
  Directory.CreateDirectory(Dir);
  if(!RunningInstalled){
   string stage=Exe+".new",backup=Exe+".previous";
   File.Copy(Application.ExecutablePath,stage,true);
   if(File.Exists(Exe)){if(File.Exists(backup))File.Delete(backup);File.Replace(stage,Exe,backup);}else File.Move(stage,Exe);
  }
  using(var k=Registry.CurrentUser.CreateSubKey(Key)){
   k.SetValue("DisplayName","Tempo");k.SetValue("DisplayVersion",AppVersion.Number);k.SetValue("Publisher","Useful Quiet");k.SetValue("InstallLocation",Dir);k.SetValue("DisplayIcon",Exe);k.SetValue("UninstallString",Quote(Exe)+" --uninstall");k.SetValue("NoModify",1);k.SetValue("NoRepair",1);
  }
  string menu=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Tempo");
  Directory.CreateDirectory(menu);
  var shellType=Type.GetTypeFromProgID("WScript.Shell");
  dynamic shell=Activator.CreateInstance(shellType);
  dynamic shortcut=shell.CreateShortcut(Path.Combine(menu,"Tempo.lnk"));
  shortcut.TargetPath=Exe;shortcut.WorkingDirectory=Dir;shortcut.IconLocation=Exe+",0";shortcut.Save();
  string old=Path.Combine(menu,"Tempo.url");if(File.Exists(old))File.Delete(old);
  using(var k=Registry.CurrentUser.OpenSubKey(Run,true)){if(k!=null&&k.GetValue("Tempo")!=null)k.SetValue("Tempo",Quote(Exe));}
  if(!quiet)MessageBox.Show("Tempo is installed. Your existing preferences are preserved.","Tempo",MessageBoxButtons.OK,MessageBoxIcon.Information);
  if(!RunningInstalled)Start(Exe,"--run");
 }
 public static bool Startup {get{using(var k=Registry.CurrentUser.OpenSubKey(Run))return k!=null&&k.GetValue("Tempo")!=null;}}
 public static void ToggleStartup(){using(var k=Registry.CurrentUser.CreateSubKey(Run)){if(Startup)k.DeleteValue("Tempo",false);else k.SetValue("Tempo",Quote(Exe));}}
 public static void BeginUninstall(){
  if(MessageBox.Show("Uninstall Tempo? Your calendar widget preferences will be kept.","Tempo",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
  string folder=Path.Combine(Path.GetTempPath(),"TempoUninstall",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
  string helper=Path.Combine(folder,"Tempo.exe");File.Copy(Application.ExecutablePath,helper);
  Start(helper,"--remove "+Process.GetCurrentProcess().Id);
 }
 public static void Remove(int parent){
  WaitFor(parent);
  foreach(var p in Process.GetProcessesByName("Tempo")){using(p){if(p.Id==Process.GetCurrentProcess().Id)continue;try{if(string.Equals(p.MainModule.FileName,Exe,StringComparison.OrdinalIgnoreCase))throw new IOException("Exit Tempo from its system tray menu before uninstalling.");}catch(System.ComponentModel.Win32Exception){}}}
  foreach(string file in new[]{Exe,Exe+".previous",Exe+".new"})if(File.Exists(file))File.Delete(file);
  using(var k=Registry.CurrentUser.OpenSubKey(Run,true))if(k!=null)k.DeleteValue("Tempo",false);
  Registry.CurrentUser.DeleteSubKeyTree(Key,false);
  string menu=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Tempo");foreach(string name in new[]{"Tempo.url","Tempo.lnk"}){string file=Path.Combine(menu,name);if(File.Exists(file))File.Delete(file);}if(Directory.Exists(menu)&&Directory.GetFileSystemEntries(menu).Length==0)Directory.Delete(menu);
  if(Directory.Exists(Dir)&&Directory.GetFileSystemEntries(Dir).Length==0)Directory.Delete(Dir);
  MessageBox.Show("Tempo has been uninstalled. Your preferences have been kept.","Tempo");
 }
}
