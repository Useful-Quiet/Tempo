using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Xml.Linq;
using System.Security.Cryptography;

static class ICloud {
 static readonly XNamespace D="DAV:", C="urn:ietf:params:xml:ns:caldav", A="http://apple.com/ns/ical/";
 static readonly string Secret=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Tempo","icloud.dat");
 public static bool Configured {get{return File.Exists(Secret);}}
 public static void Save(string user,string password){Directory.CreateDirectory(Path.GetDirectoryName(Secret));File.WriteAllBytes(Secret,ProtectedData.Protect(Encoding.UTF8.GetBytes(user+"\n"+password),null,DataProtectionScope.CurrentUser));}
 public static void Disconnect(){if(File.Exists(Secret))File.Delete(Secret);}
 public static string[] Load(){return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(Secret),null,DataProtectionScope.CurrentUser)).Split(new[]{'\n'},2);}
 static Uri Safe(Uri root,string href){var u=new Uri(root,href);if(u.Scheme!="https"||!(u.Host=="caldav.icloud.com"||u.Host.EndsWith("-caldav.icloud.com",StringComparison.OrdinalIgnoreCase))||u.Port!=443||u.UserInfo!="")throw new IOException("Unexpected calendar server address.");return u;}
 static XDocument Request(Uri uri,string method,string depth,XElement body,string user,string pass){
  ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  for(int i=0;i<6;i++){
   var req=(HttpWebRequest)WebRequest.Create(uri);req.Method=method;req.AllowAutoRedirect=false;req.Timeout=20000;req.ReadWriteTimeout=20000;req.Headers["Depth"]=depth;req.Headers[HttpRequestHeader.Authorization]="Basic "+Convert.ToBase64String(Encoding.UTF8.GetBytes(user+":"+pass));req.ContentType="application/xml; charset=utf-8";req.UserAgent="Tempo/0.2.0";
   byte[] bytes=Encoding.UTF8.GetBytes(body.ToString());req.ContentLength=bytes.Length;using(var stream=req.GetRequestStream())stream.Write(bytes,0,bytes.Length);
   using(var response=(HttpWebResponse)req.GetResponse()){
    if((int)response.StatusCode>=300&&(int)response.StatusCode<400){uri=Safe(uri,response.Headers["Location"]);continue;}
    using(var stream=response.GetResponseStream())using(var reader=System.Xml.XmlReader.Create(stream,new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=30000000}))return XDocument.Load(reader);
   }
  }throw new IOException("Too many calendar redirects.");
 }
 static XElement Props(params XName[] names){return new XElement(D+"propfind",new XElement(D+"prop",names.Select(n=>new XElement(n))));}
 static string Href(XDocument doc,XName name){var h=doc.Descendants(name).Elements(D+"href").FirstOrDefault();if(h==null)throw new IOException("Calendar discovery failed.");return h.Value;}
 public static List<Entry> Fetch(string user,string pass,DateTime from,DateTime to){
  var root=new Uri("https://caldav.icloud.com/");
  var principal=Safe(root,Href(Request(root,"PROPFIND","0",Props(D+"current-user-principal"),user,pass),D+"current-user-principal"));
  var home=Safe(principal,Href(Request(principal,"PROPFIND","0",Props(C+"calendar-home-set"),user,pass),C+"calendar-home-set"));
  var collections=Request(home,"PROPFIND","1",Props(D+"resourcetype",D+"displayname",A+"calendar-color"),user,pass);
  var entries=new List<Entry>();
  string start=from.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'"),end=to.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'");
  foreach(var item in collections.Descendants(D+"response")){
   var prop=item.Elements(D+"propstat").Where(p=>((string)p.Element(D+"status")??"").Contains(" 200 ")).Select(p=>p.Element(D+"prop")).FirstOrDefault(p=>p!=null&&p.Descendants(C+"calendar").Any());if(prop==null)continue;
   var href=(string)item.Element(D+"href");if(string.IsNullOrEmpty(href))continue;
   string name=(string)prop.Element(D+"displayname")??"Calendar";Color color=Color.SteelBlue;try{string hex=(string)prop.Element(A+"calendar-color");if(hex!=null&&hex.Length>=7)color=ColorTranslator.FromHtml(hex.Substring(0,7));}catch{}
   var query=new XElement(C+"calendar-query",new XElement(D+"prop",new XElement(C+"calendar-data",new XElement(C+"expand",new XAttribute("start",start),new XAttribute("end",end)))),new XElement(C+"filter",new XElement(C+"comp-filter",new XAttribute("name","VCALENDAR"),new XElement(C+"comp-filter",new XAttribute("name","VEVENT"),new XElement(C+"time-range",new XAttribute("start",start),new XAttribute("end",end))))));
   var data=Request(Safe(home,href),"REPORT","1",query,user,pass);
   foreach(var cal in data.Descendants(C+"calendar-data"))Parse(cal.Value,name,color,entries,from,to);
  }return entries.OrderBy(e=>e.Start).ToList();
 }
 static string Unescape(string s){return s.Replace("\\n"," ").Replace("\\N"," ").Replace("\\,",",").Replace("\\;",";").Replace("\\\\","\\");}
 static void Parse(string raw,string name,Color color,List<Entry> entries,DateTime from,DateTime to){
  raw=raw.Replace("\r\n","\n").Replace("\n ","").Replace("\n\t","");
  string title="",stamp="",key="";bool active=false,cancel=false;
  foreach(string line in raw.Split('\n')){
   if(line=="BEGIN:VEVENT"){active=true;cancel=false;title="";stamp="";key="";continue;}
   if(line=="END:VEVENT"){if(active&&!cancel){DateTime date;bool all=stamp.Length==8;if(TryDate(stamp,key,out date)&&date>=from&&date<to){var e=new Entry(date,string.IsNullOrEmpty(title)?"(Untitled)":title,name,color);e.AllDay=all;entries.Add(e);}}active=false;continue;}
   if(!active)continue;int colon=line.IndexOf(':');if(colon<0)continue;string k=line.Substring(0,colon),v=line.Substring(colon+1);if(k=="SUMMARY"||k.StartsWith("SUMMARY;"))title=Unescape(v);if(k=="DTSTART"||k.StartsWith("DTSTART;")){key=k;stamp=v;}if(k=="STATUS"&&v=="CANCELLED")cancel=true;
  }
 }
 static bool TryDate(string s,string key,out DateTime date){
  if(s.EndsWith("Z")){if(DateTime.TryParseExact(s,"yyyyMMdd'T'HHmmss'Z'",CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out date)){date=date.ToLocalTime();return true;}return false;}
  if(DateTime.TryParseExact(s,new[]{"yyyyMMdd","yyyyMMdd'T'HHmmss"},CultureInfo.InvariantCulture,DateTimeStyles.None,out date)){int i=key.IndexOf("TZID=");if(i>=0){string zone=key.Substring(i+5).Split(';')[0].Trim('"');try{date=TimeZoneInfo.ConvertTimeToUtc(date,TimeZoneInfo.FindSystemTimeZoneById(zone)).ToLocalTime();}catch{ /* expanded CalDAV events normally arrive in UTC */ }}return true;}return false;
 }
}
