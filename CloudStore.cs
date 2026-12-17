using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Windows.Forms;

public class CloudCalendar {public string Id{get;set;}public string Name{get;set;}public int Argb{get;set;}}
public class CloudEvent {
 public DateTime Start{get;set;} public DateTime End{get;set;} public bool AllDay{get;set;}
 public string EventId{get;set;} public string Title{get;set;} public string Calendar{get;set;} public string CalendarId{get;set;} public string Location{get;set;} public string Notes{get;set;} public int Argb{get;set;}
 internal static CloudEvent FromEntry(Entry e){return new CloudEvent{Start=e.Start,End=e.End,EventId=e.EventId,AllDay=e.AllDay,Title=e.Title,Calendar=e.Calendar,CalendarId=e.CalendarId,Location=e.Location,Notes=e.Notes,Argb=e.Color.ToArgb()};}
 internal Entry ToEntry(){return new Entry(Start,Title,Calendar,Color.FromArgb(Argb)){End=End,EventId=EventId??"",AllDay=AllDay,CalendarId=CalendarId,Location=Location,Notes=Notes};}
}
public class CloudSnapshot {
 public List<CloudEvent> Events{get;set;} public List<CloudCalendar> Calendars{get;set;}
 public DateTime From{get;set;} public DateTime To{get;set;} public DateTime LastSync{get;set;}
}
public class CloudPreferences {
 public Dictionary<string,bool> Hidden{get;set;} public Dictionary<string,int> Colors{get;set;} public int Interval{get;set;}
 public CloudPreferences(){Hidden=new Dictionary<string,bool>();Colors=new Dictionary<string,int>();Interval=5;}
 public bool Visible(string id){bool hidden;return !Hidden.TryGetValue(id??"",out hidden)||!hidden;}
 public Color ColorFor(string id,Color original){int argb;return Colors.TryGetValue(id??"",out argb)?Color.FromArgb(argb):original;}
}
static class CloudStore{
 static string Dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Tempo");
 static JavaScriptSerializer Serializer(){return new JavaScriptSerializer{MaxJsonLength=32000000};}
 static void Write<T>(string name,T value){Directory.CreateDirectory(Dir);string path=Path.Combine(Dir,name),tmp=path+".new";var bytes=ProtectedData.Protect(Encoding.UTF8.GetBytes(Serializer().Serialize(value)),null,DataProtectionScope.CurrentUser);File.WriteAllBytes(tmp,bytes);if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);}
 static T Read<T>(string name) where T:class {try{return Serializer().Deserialize<T>(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(Path.Combine(Dir,name)),null,DataProtectionScope.CurrentUser)));}catch{return null;}}
 public static CloudSnapshot ReadCache(){return Read<CloudSnapshot>("calendar-cache.dat");}
 public static void SaveCache(CloudSnapshot s){Write("calendar-cache.dat",s);}
 public static CloudPreferences ReadPreferences(){var p=Read<CloudPreferences>("calendar-preferences.dat")??new CloudPreferences();if(p.Hidden==null)p.Hidden=new Dictionary<string,bool>();if(p.Colors==null)p.Colors=new Dictionary<string,int>();if(Array.IndexOf(new[]{1,5,15,30},p.Interval)<0)p.Interval=5;return p;}
 public static void SavePreferences(CloudPreferences p){Write("calendar-preferences.dat",p);}
 public static void Clear(){foreach(string n in new[]{"calendar-cache.dat","calendar-cache.dat.new","calendar-preferences.dat","calendar-preferences.dat.new"}){string path=Path.Combine(Dir,n);if(File.Exists(path))File.Delete(path);}}
}

