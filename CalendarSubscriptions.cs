using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

// Each subscription owns its settings and encrypted snapshot; iCloud storage is untouched.
public class CalendarSubscription {
 public string Id {get;set;} public string Name {get;set;} public string Url {get;set;}
 public int Argb {get;set;} public bool Hidden {get;set;}
 public CloudSnapshot Snapshot {get;set;}
}
static class SubscriptionStore {
 internal const int MaxFeeds=8;
 static string PathName(string dir){return Path.Combine(dir,"subscriptions.dat");}
 static JavaScriptSerializer Serializer(){return new JavaScriptSerializer{MaxJsonLength=64000000};}
 internal static List<CalendarSubscription> Read(string dir){
  string path=PathName(dir);if(!File.Exists(path))return new List<CalendarSubscription>();
  if(new FileInfo(path).Length>70000000)throw new IOException("Subscription storage exceeds limits.");
  var data=Serializer().Deserialize<List<CalendarSubscription>>(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser)));
  if(data==null||data.Count>MaxFeeds||data.Any(x=>x==null||x.Id==null||!x.Id.StartsWith("ics:")||x.Name==null||x.Url==null)||data.Select(x=>x.Id).Distinct().Count()!=data.Count)throw new IOException("Subscription storage is invalid.");
  foreach(var feed in data){if(feed.Snapshot==null)continue;var snap=feed.Snapshot;if(snap.Events==null||snap.Events.Count>10000)throw new IOException("Subscription cache is invalid.");snap.From=Local(snap.From);snap.To=Local(snap.To);snap.LastSync=Local(snap.LastSync);foreach(var e in snap.Events){e.Start=Local(e.Start);e.End=Local(e.End);}}
  return data;
 }
 static DateTime Local(DateTime time){return time.Kind==DateTimeKind.Utc?time.ToLocalTime():time;}
 internal static void Save(string dir,List<CalendarSubscription> data){
  if(data.Count>MaxFeeds)throw new IOException("Too many subscriptions.");
  Directory.CreateDirectory(dir);string path=PathName(dir),tmp=path+".new";
  var bytes=ProtectedData.Protect(Encoding.UTF8.GetBytes(Serializer().Serialize(data)),null,DataProtectionScope.CurrentUser);
  try{File.WriteAllBytes(tmp,bytes);if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);}
  finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
}
static class SubscriptionDownload {
 internal const int MaxBytes=4*1024*1024;
 internal static Uri Normalize(string value){
  value=(value??"").Trim();if(value.StartsWith("webcal://",StringComparison.OrdinalIgnoreCase))value="https://"+value.Substring(9);
  Uri u;if(value.Length>4096||!Uri.TryCreate(value,UriKind.Absolute,out u)||u.Scheme!="https"||u.Port!=443||u.UserInfo!=""||u.Fragment!=""||u.HostNameType!=UriHostNameType.Dns||u.Host.IndexOf('.')<0||u.Host.EndsWith(".local",StringComparison.OrdinalIgnoreCase)||u.Host.EndsWith(".localhost",StringComparison.OrdinalIgnoreCase))throw new IOException("Enter a public HTTPS or webcal calendar link.");
  return u;
 }
 internal static bool PublicAddress(IPAddress ip){
  if(ip.IsIPv4MappedToIPv6)ip=ip.MapToIPv4();
  if(IPAddress.IsLoopback(ip)||ip.Equals(IPAddress.Any)||ip.Equals(IPAddress.IPv6Any))return false;
  byte[] b=ip.GetAddressBytes();
  if(ip.AddressFamily==AddressFamily.InterNetwork)return !(b[0]==0||b[0]==10||b[0]==127||b[0]>=224||(b[0]==169&&b[1]==254)||(b[0]==172&&b[1]>=16&&b[1]<=31)||(b[0]==192&&b[1]==168)||(b[0]==100&&b[1]>=64&&b[1]<=127)||(b[0]==198&&(b[1]==18||b[1]==19)));
  return ip.AddressFamily==AddressFamily.InterNetworkV6&& !ip.IsIPv6LinkLocal&&!ip.IsIPv6SiteLocal&&!ip.IsIPv6Multicast&&(b[0]&0xfe)!=0xfc;
 }
 internal static string Fetch(string link){
  var uri=Normalize(link);ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  var timer=System.Diagnostics.Stopwatch.StartNew();
  for(int redirect=0;redirect<=3;redirect++){
   var pending=Dns.BeginGetHostAddresses(uri.DnsSafeHost,null,null);if(!pending.AsyncWaitHandle.WaitOne(Math.Min(5000,Math.Max(1,25000-(int)timer.ElapsedMilliseconds))))throw new IOException("Calendar host lookup timed out.");var addresses=Dns.EndGetHostAddresses(pending);if(addresses.Length==0||addresses.Any(a=>!PublicAddress(a)))throw new IOException("Calendar host is not public.");
   int remaining=25000-(int)timer.ElapsedMilliseconds;if(remaining<=0)throw new IOException("Calendar request timed out.");
   var req=(HttpWebRequest)WebRequest.Create(uri);req.Method="GET";req.UserAgent="Tempo/"+typeof(SubscriptionDownload).Assembly.GetName().Version;req.Accept="text/calendar, application/ics, application/octet-stream;q=0.8";req.AllowAutoRedirect=false;req.UseDefaultCredentials=false;req.Credentials=null;req.Timeout=remaining;req.ReadWriteTimeout=Math.Min(remaining,10000);
   using(var abort=new System.Threading.Timer(x=>req.Abort(),null,remaining,System.Threading.Timeout.Infinite)){
    using(var response=(HttpWebResponse)req.GetResponse()){
     int status=(int)response.StatusCode;
     if(status>=300&&status<400){string location=response.Headers["Location"];if(string.IsNullOrEmpty(location))throw new IOException("Invalid redirect.");uri=Normalize(new Uri(uri,location).AbsoluteUri);continue;}
     if(status!=200||response.ContentLength>MaxBytes)throw new IOException("Invalid or oversized calendar response.");
     using(var stream=response.GetResponseStream())using(var body=new MemoryStream()){
      byte[] buffer=new byte[8192];int n;while((n=stream.Read(buffer,0,buffer.Length))>0){if(body.Length+n>MaxBytes||timer.ElapsedMilliseconds>25000)throw new IOException("Calendar download limit exceeded.");body.Write(buffer,0,n);}
      return new UTF8Encoding(false,true).GetString(body.ToArray()).TrimStart('\uFEFF');
     }
    }
   }
  }throw new IOException("Too many calendar redirects.");
 }
}
static class SubscriptionCalendar {
 sealed class Prop {public string Name,Value;public Dictionary<string,string> Params=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);}
 sealed class Item {
  public List<Prop> Fields=new List<Prop>();
  public Prop Get(string name){return Fields.LastOrDefault(p=>p.Name==name);}
  public string Text(string name){var p=Get(name);return p==null?"":p.Value;}
  public bool Cancelled{get{return Text("STATUS").Equals("CANCELLED",StringComparison.OrdinalIgnoreCase);}}
 }
 sealed class Stamp {
  public DateTime Wall; public TimeZoneInfo Zone; public bool AllDay;
  public DateTime Local(){
   if(AllDay||Zone==null)return DateTime.SpecifyKind(Wall,DateTimeKind.Unspecified);
   return Utc().ToLocalTime();
  }
  public DateTime Utc(){
   var w=DateTime.SpecifyKind(Wall,DateTimeKind.Unspecified);var z=Zone??TimeZoneInfo.Local;
   if(z.IsAmbiguousTime(w))return new DateTimeOffset(w,z.GetAmbiguousTimeOffsets(w).Max()).UtcDateTime;
   if(z.IsInvalidTime(w))return new DateTimeOffset(w,z.GetUtcOffset(w.AddHours(-3))).UtcDateTime;
   return TimeZoneInfo.ConvertTimeToUtc(w,z);
  }
  public string Key(){return (AllDay?"D":"T")+(AllDay?Wall.Date.Ticks:Utc().Ticks).ToString(CultureInfo.InvariantCulture);}
  public Stamp At(DateTime wall){return new Stamp{Wall=wall,AllDay=AllDay,Zone=Zone};}
 }
 static readonly Dictionary<string,string> Zones=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
  {"Etc/UTC","UTC"},{"Etc/GMT","UTC"},{"America/Chicago","Central Standard Time"},{"America/New_York","Eastern Standard Time"},{"America/Los_Angeles","Pacific Standard Time"},{"America/Denver","Mountain Standard Time"},{"America/Phoenix","US Mountain Standard Time"},{"America/Anchorage","Alaskan Standard Time"},{"Pacific/Honolulu","Hawaiian Standard Time"},{"America/Toronto","Eastern Standard Time"},{"America/Vancouver","Pacific Standard Time"},{"Europe/London","GMT Standard Time"},{"Europe/Paris","Romance Standard Time"},{"Europe/Berlin","W. Europe Standard Time"},{"Asia/Kolkata","India Standard Time"},{"Asia/Tokyo","Tokyo Standard Time"},{"Asia/Shanghai","China Standard Time"},{"Australia/Sydney","AUS Eastern Standard Time"},{"Pacific/Auckland","New Zealand Standard Time"}};
 static TimeZoneInfo Zone(string id){string mapped;try{return TimeZoneInfo.FindSystemTimeZoneById(id);}catch(TimeZoneNotFoundException){if(Zones.TryGetValue(id,out mapped))return TimeZoneInfo.FindSystemTimeZoneById(mapped);throw new IOException("Unsupported calendar time zone.");}}
 static Stamp Date(Prop p,string value=null){
  if(p==null)throw new IOException("Missing calendar date.");string s=value??p.Value;DateTime d;string tz;
  bool all=s.Length==8;
  if(!DateTime.TryParseExact(s,all?new[]{"yyyyMMdd"}:new[]{"yyyyMMdd'T'HHmmss","yyyyMMdd'T'HHmmss'Z'"},CultureInfo.InvariantCulture,DateTimeStyles.None,out d))throw new IOException("Invalid calendar date.");
  return new Stamp{Wall=DateTime.SpecifyKind(d,DateTimeKind.Unspecified),AllDay=all,Zone=all?null:s.EndsWith("Z",StringComparison.Ordinal)?TimeZoneInfo.Utc:p.Params.TryGetValue("TZID",out tz)?Zone(tz):null};
 }
 static string Decode(string text){var b=new StringBuilder();for(int i=0;i<text.Length;i++){char c=text[i];if(c=='\\'&&i+1<text.Length){c=text[++i];if(c=='n'||c=='N')c='\n';}b.Append(c);}return b.ToString();}
 static Prop Property(string line){
  bool quote=false;int colon=-1;for(int i=0;i<line.Length;i++){if(line[i]=='"')quote=!quote;if(line[i]==':'&&!quote){colon=i;break;}}
  if(colon<1)return null;var parts=new List<string>();int start=0;quote=false;for(int i=0;i<colon;i++){if(line[i]=='"')quote=!quote;if(line[i]==';'&&!quote){parts.Add(line.Substring(start,i-start));start=i+1;}}parts.Add(line.Substring(start,colon-start));
  var p=new Prop{Name=parts[0].ToUpperInvariant(),Value=line.Substring(colon+1)};foreach(string s in parts.Skip(1)){int eq=s.IndexOf('=');if(eq>0)p.Params[s.Substring(0,eq)]=s.Substring(eq+1).Trim('"');}return p;
 }
 static List<Item> ParseItems(string raw){
  if(raw==null||raw.Length>SubscriptionDownload.MaxBytes)throw new IOException("Calendar exceeds limits.");
  var lines=new List<string>();var current=new StringBuilder();
  foreach(string line in raw.Replace("\r\n","\n").Replace('\r','\n').Split('\n')){
   if(line.StartsWith(" ")||line.StartsWith("\t"))current.Append(line.Substring(1));else{if(current.Length>0)lines.Add(current.ToString());current.Clear();current.Append(line);}
   if(current.Length>262144||lines.Count>100000)throw new IOException("Calendar exceeds limits.");
  }if(current.Length>0)lines.Add(current.ToString());
  var stack=new Stack<string>();var items=new List<Item>();Item item=null;bool seen=false,closed=false;
  foreach(string line in lines){var prop=Property(line);if(prop==null)continue;
   if(prop.Name=="BEGIN"){string name=prop.Value.ToUpperInvariant();if(stack.Count==0){if(seen||name!="VCALENDAR")throw new IOException("Not an iCalendar feed.");seen=true;}if(stack.Count==1&&name=="VEVENT")item=new Item();stack.Push(name);if(stack.Count>16)throw new IOException("Calendar nesting exceeds limits.");}
   else if(prop.Name=="END"){if(stack.Count==0||stack.Pop()!=prop.Value.ToUpperInvariant())throw new IOException("Malformed calendar.");if(prop.Value.Equals("VEVENT",StringComparison.OrdinalIgnoreCase)&&item!=null&&stack.Count==1){items.Add(item);item=null;if(items.Count>20000)throw new IOException("Too many calendar events.");}if(stack.Count==0)closed=true;}
   else if(item!=null&&stack.Count==2&&stack.Peek()=="VEVENT")item.Fields.Add(prop);
  }
  if(!seen||!closed||stack.Count!=0)throw new IOException("Incomplete calendar response.");return items;
 }
 static TimeSpan Duration(Item eventItem,Stamp start,TimeSpan fallback){
  if(eventItem.Get("DTEND")!=null){var end=Date(eventItem.Get("DTEND"));if(start.AllDay!=end.AllDay)throw new IOException("Mismatched event date types.");return start.AllDay?end.Wall.Date-start.Wall.Date:end.Utc()-start.Utc();}
  if(eventItem.Get("DURATION")!=null){string d=eventItem.Text("DURATION");if(d.EndsWith("W",StringComparison.Ordinal)&&d.StartsWith("P",StringComparison.Ordinal))return TimeSpan.FromDays(7*int.Parse(d.Substring(1,d.Length-2),CultureInfo.InvariantCulture));return System.Xml.XmlConvert.ToTimeSpan(d);}
  return fallback;
 }
 static int Number(string s,int min,int max){int n;if(!int.TryParse(s,NumberStyles.Integer,CultureInfo.InvariantCulture,out n)||n<min||n>max)throw new IOException("Unsupported recurrence number.");return n;}
 static int[] Numbers(Dictionary<string,string> rule,string key,int min,int max,bool nonzero=false){string x;if(!rule.TryGetValue(key,out x))return new int[0];var a=x.Split(',').Select(s=>Number(s,min,max)).Distinct().ToArray();if(nonzero&&a.Contains(0))throw new IOException("Invalid recurrence number.");return a;}
 static DayOfWeek Day(string s){switch(s){case "SU":return DayOfWeek.Sunday;case "MO":return DayOfWeek.Monday;case "TU":return DayOfWeek.Tuesday;case "WE":return DayOfWeek.Wednesday;case "TH":return DayOfWeek.Thursday;case "FR":return DayOfWeek.Friday;case "SA":return DayOfWeek.Saturday;default:throw new IOException("Invalid recurrence weekday.");}}
 sealed class DayRule {public DayOfWeek Day;public int Ordinal;}
 static DayRule[] Days(Dictionary<string,string> r){string x;if(!r.TryGetValue("BYDAY",out x))return new DayRule[0];return x.Split(',').Select(s=>{if(s.Length<2)throw new IOException("Invalid recurrence weekday.");return new DayRule{Day=Day(s.Substring(s.Length-2)),Ordinal=s.Length==2?0:Number(s.Substring(0,s.Length-2),-53,53)};}).ToArray();}
 static DateTime Week(DateTime d,DayOfWeek wk){return d.Date.AddDays(-((7+(int)d.DayOfWeek-(int)wk)%7));}
 static bool MatchDay(DateTime d,DayRule rule,bool year){
  if(d.DayOfWeek!=rule.Day)return false;if(rule.Ordinal==0)return true;
  int pos=year?d.DayOfYear:d.Day;int total=year?(DateTime.IsLeapYear(d.Year)?366:365):DateTime.DaysInMonth(d.Year,d.Month);
  return rule.Ordinal>0?(pos-1)/7+1==rule.Ordinal:-((total-pos)/7+1)==rule.Ordinal;
 }
 sealed class Budget {public int Work;public int Detail;}
 static IEnumerable<Stamp> Recurrence(Item item,Stamp start,DateTime untilWindow,Budget budget){
  yield return start;string ruleText=item.Text("RRULE");if(ruleText=="")yield break;
  var r=new Dictionary<string,string>(StringComparer.Ordinal);
  foreach(string part in ruleText.ToUpperInvariant().Split(';')){var a=part.Split('=');if(a.Length!=2||r.ContainsKey(a[0]))throw new IOException("Invalid recurrence rule.");r.Add(a[0],a[1]);}
  var supported=new[]{"FREQ","INTERVAL","COUNT","UNTIL","BYDAY","BYMONTH","BYMONTHDAY","BYSETPOS","WKST"};
  if(r.Keys.Any(k=>!supported.Contains(k))||!r.ContainsKey("FREQ"))throw new IOException("Unsupported recurrence rule.");
  string freq=r["FREQ"];if(!new[]{"DAILY","WEEKLY","MONTHLY","YEARLY"}.Contains(freq))throw new IOException("Unsupported recurrence frequency.");
  int interval=r.ContainsKey("INTERVAL")?Number(r["INTERVAL"],1,366):1,count=r.ContainsKey("COUNT")?Number(r["COUNT"],1,100000):100000;
  if(r.ContainsKey("COUNT")&&r.ContainsKey("UNTIL"))throw new IOException("Invalid recurrence limit.");
  Stamp until=null;if(r.ContainsKey("UNTIL")){until=Date(new Prop{Value=r["UNTIL"]});if(until.Zone==null)until.Zone=start.Zone;}
  var months=Numbers(r,"BYMONTH",1,12);var monthDays=Numbers(r,"BYMONTHDAY",-31,31,true);var positions=Numbers(r,"BYSETPOS",-366,366,true);
  var days=Days(r);if((freq=="WEEKLY"||freq=="DAILY")&&days.Any(x=>x.Ordinal!=0))throw new IOException("Invalid recurrence weekday ordinal.");
  if(freq=="WEEKLY"&&monthDays.Length>0)throw new IOException("Invalid weekly monthday.");
  DayOfWeek wk=r.ContainsKey("WKST")?Day(r["WKST"]):DayOfWeek.Monday;
  DateTime anchor=freq=="DAILY"?start.Wall.Date:freq=="WEEKLY"?Week(start.Wall,wk):freq=="MONTHLY"?new DateTime(start.Wall.Year,start.Wall.Month,1):new DateTime(start.Wall.Year,1,1);
  int emitted=1,work=0;
  for(int period=0;emitted<count;period++){
   if(period>=50000||work>2000000)throw new IOException("Recurrence exceeds limits.");
   DateTime first=DateTime.MaxValue,next=DateTime.MaxValue;bool valid=true;try{first=freq=="DAILY"?anchor.AddDays((long)period*interval):freq=="WEEKLY"?anchor.AddDays((long)period*interval*7):freq=="MONTHLY"?anchor.AddMonths(period*interval):anchor.AddYears(period*interval);next=freq=="DAILY"?first.AddDays(1):freq=="WEEKLY"?first.AddDays(7):freq=="MONTHLY"?first.AddMonths(1):first.AddYears(1);}catch(ArgumentOutOfRangeException){valid=false;}if(!valid)yield break;
   if(first>untilWindow.Date.AddDays(2)||(until!=null&&first>until.Wall.Date.AddDays(2)))yield break;
   var candidates=new List<DateTime>();
   for(DateTime d=first;d<next;d=d.AddDays(1)){
    work++;if(++budget.Work>2000000)throw new IOException("Calendar recurrence exceeds limits.");if(months.Length>0&&!months.Contains(d.Month))continue;
    if(monthDays.Length>0&&!monthDays.Any(n=>n>0?n==d.Day:DateTime.DaysInMonth(d.Year,d.Month)+n+1==d.Day))continue;
    if(days.Length>0&&!days.Any(x=>MatchDay(d,x,freq=="YEARLY"&&months.Length==0)))continue;
    if(freq=="WEEKLY"&&days.Length==0&&d.DayOfWeek!=start.Wall.DayOfWeek)continue;
    if((freq=="MONTHLY"||freq=="YEARLY")&&days.Length==0&&monthDays.Length==0&&d.Day!=start.Wall.Day)continue;
    if(freq=="YEARLY"&&months.Length==0&&days.Length==0&&monthDays.Length==0&&d.Month!=start.Wall.Month)continue;
    candidates.Add(d.Add(start.Wall.TimeOfDay));
   }
   if(positions.Length>0)candidates=positions.Select(n=>n>0?n-1:candidates.Count+n).Where(n=>n>=0&&n<candidates.Count).Select(n=>candidates[n]).Distinct().OrderBy(d=>d).ToList();
   foreach(DateTime d in candidates){if(d<=start.Wall)continue;var stamp=start.At(d);if(until!=null&&(until.AllDay?d.Date>until.Wall.Date:stamp.Utc()>until.Utc()))yield break;if(emitted>=count)yield break;emitted++;yield return stamp;}
  }
 }
 static IEnumerable<Stamp> Values(Item item,string name){foreach(var p in item.Fields.Where(p=>p.Name==name))foreach(string v in p.Value.Split(','))yield return Date(p,v);}
 static int Sequence(Item e){int n;return int.TryParse(e.Text("SEQUENCE"),out n)?n:0;}
 static string Id(string feed,string uid,string key){using(var sha=SHA256.Create())return feed+":"+Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(uid+"\n"+key)));}
 static void Add(List<CloudEvent> output,CalendarSubscription f,string uid,Stamp start,string key,Item data,Item master,TimeSpan duration,DateTime from,DateTime to,Budget budget){
  if(duration<TimeSpan.Zero||duration>TimeSpan.FromDays(3660))throw new IOException("Invalid event duration.");
  DateTime begin=start.Local(),end=start.AllDay?start.Wall.Add(duration):start.Utc().Add(duration).ToLocalTime();if(end<begin)end=begin;
  if(begin>=to||(end>begin?end<=from:begin<from))return;
  if(output.Count>=10000)throw new IOException("Too many calendar occurrences.");
  Func<string,string> field=n=>Decode(data.Get(n)!=null?data.Text(n):master==null?"":master.Text(n));
  string title=field("SUMMARY"),location=field("LOCATION"),notes=field("DESCRIPTION");if(title.Length>4096||location.Length>4096||notes.Length>32768||(budget.Detail+=title.Length+location.Length+notes.Length)>1500000)throw new IOException("Calendar event detail exceeds limits.");output.Add(new CloudEvent{EventId=Id(f.Id,uid,key),CalendarId=f.Id,Calendar=f.Name,Title=title==""?"(Untitled)":title,Location=location,Notes=notes,Start=begin,End=end,AllDay=start.AllDay,Argb=f.Argb});
 }
 internal static CloudSnapshot Parse(string raw,CalendarSubscription feed,DateTime from,DateTime to){
  var output=new List<CloudEvent>();var budget=new Budget();var items=ParseItems(raw);if(items.Any(i=>i.Text("UID")==""))throw new IOException("Missing calendar event identifier.");
  foreach(var group in items.GroupBy(i=>i.Text("UID"))){
   var master=group.Where(i=>i.Get("RECURRENCE-ID")==null).OrderByDescending(Sequence).FirstOrDefault();
   var overrides=new Dictionary<string,Item>();foreach(var e in group.Where(i=>i.Get("RECURRENCE-ID")!=null).OrderBy(Sequence)){var p=e.Get("RECURRENCE-ID");if(p.Params.ContainsKey("RANGE"))throw new IOException("Unsupported recurring exception range.");overrides[Date(p).Key()]=e;}
   if(master!=null&&!master.Cancelled){
    var start=Date(master.Get("DTSTART"));var duration=Duration(master,start,start.AllDay?TimeSpan.FromDays(1):TimeSpan.Zero);
    if(master.Fields.Count(x=>x.Name=="RRULE")>1||master.Get("EXRULE")!=null)throw new IOException("Unsupported recurrence rule.");
    var exclude=new HashSet<string>(Values(master,"EXDATE").Select(s=>s.Key()));
    var seen=new HashSet<string>();
    foreach(var stamp in Recurrence(master,start,to,budget).Concat(Values(master,"RDATE"))){
     string key=stamp.Key();if(!seen.Add(key)||exclude.Contains(key)||overrides.ContainsKey(key))continue;
     Add(output,feed,group.Key,stamp,key,master,null,duration,from,to,budget);
    }
    foreach(var pair in overrides){var e=pair.Value;if(e.Cancelled)continue;var stamp=Date(e.Get("DTSTART")??e.Get("RECURRENCE-ID"));Add(output,feed,group.Key,stamp,pair.Key,e,master,Duration(e,stamp,duration),from,to,budget);}
   }else if(master==null){
    foreach(var pair in overrides){var e=pair.Value;if(e.Cancelled)continue;var stamp=Date(e.Get("DTSTART")??e.Get("RECURRENCE-ID"));Add(output,feed,group.Key,stamp,pair.Key,e,null,Duration(e,stamp,stamp.AllDay?TimeSpan.FromDays(1):TimeSpan.Zero),from,to,budget);}
   }
  }
  return new CloudSnapshot{Events=output.OrderBy(e=>e.Start).ToList(),Calendars=new List<CloudCalendar>{new CloudCalendar{Id=feed.Id,Name=feed.Name,Argb=feed.Argb}},From=from,To=to,LastSync=DateTime.Now};
 }
}
