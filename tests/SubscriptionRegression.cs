using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;

static class SubscriptionRegression {
 static int count;
 static void Check(bool condition,string name){if(!condition)throw new Exception(name);count++;}
 static void Reject(Action action,string name){try{action();}catch(Exception){count++;return;}throw new Exception("Accepted "+name);}
 static string Event(string body){return "BEGIN:VEVENT\r\n"+body+"\r\nEND:VEVENT\r\n";}
 static string Calendar(params string[] events){return "BEGIN:VCALENDAR\r\nVERSION:2.0\r\n"+string.Concat(events)+"END:VCALENDAR\r\n";}
 static CalendarSubscription Feed(string id="ics:fixture"){return new CalendarSubscription{Id=id,Name="Synthetic work",Url="https://example.com/private-fixture.ics",Argb=Color.SteelBlue.ToArgb()};}
 static CloudSnapshot Parse(string content,CalendarSubscription feed=null){return SubscriptionCalendar.Parse(content,feed??Feed(),new DateTime(2026,1,1),new DateTime(2027,1,1));}
 static void Main(){
  string root=Path.Combine(Path.GetTempPath(),"TempoSubscriptionTests-"+Guid.NewGuid().ToString("N"));
  try{
   Check(SubscriptionDownload.Normalize("webcal://example.com/a.ics").AbsoluteUri=="https://example.com/a.ics","webcal conversion");
   Check(SubscriptionDownload.Normalize("https://example.com/opaque?key=fixture").Query=="?key=fixture","secret query retained");
   foreach(string url in new[]{"http://example.com/a","file:///c:/a","https://user:pass@example.com/a","https://example.com:444/a","https://localhost/a","https://127.0.0.1/a","https://[::1]/a","https://test.local/a","https://example.com/a#fragment"})Reject(()=>SubscriptionDownload.Normalize(url),url);
   foreach(string ip in new[]{"127.0.0.1","10.0.0.1","172.16.0.1","192.168.1.1","169.254.169.254","100.64.0.1","::1","fc00::1","fe80::1","::ffff:127.0.0.1"})Check(!SubscriptionDownload.PublicAddress(IPAddress.Parse(ip)),"private IP "+ip);
   Check(SubscriptionDownload.PublicAddress(IPAddress.Parse("8.8.8.8")),"public IPv4");Check(SubscriptionDownload.PublicAddress(IPAddress.Parse("2606:4700::1111")),"public IPv6");
   var one=Parse(Calendar(Event("UID:a\r\nDTSTART;VALUE=DATE:20260406\r\nDTEND;VALUE=DATE:20260408\r\nSUMMARY:All\\, day\r\nDESCRIPTION:Line one\\nLine\r\n two\r\nLOCATION:A\\; B\r\nBEGIN:VALARM\r\nDESCRIPTION:Ignore\r\nEND:VALARM"))).Events.Single();
   Check(one.AllDay&&one.Start==new DateTime(2026,4,6)&&one.End==new DateTime(2026,4,8),"all-day exclusive end");
   Check(one.Title=="All, day"&&one.Location=="A; B"&&one.Notes=="Line one\nLinetwo","unfold/escape");
   var utc=Parse(Calendar(Event("UID:u\r\nDTSTART:20260406T140000Z\r\nDURATION:PT45M\r\nSUMMARY:UTC"))).Events.Single();
   Check(utc.Start==new DateTime(2026,4,6,14,0,0,DateTimeKind.Utc).ToLocalTime()&&utc.End-utc.Start==TimeSpan.FromMinutes(45),"UTC duration");
   var zone=Parse(Calendar(Event("UID:z\r\nDTSTART;TZID=Central Standard Time:20260302T090000\r\nDURATION:PT1H\r\nRRULE:FREQ=WEEKLY;COUNT=3\r\nSUMMARY:Office"))).Events;
   Check(zone.Count==3,"weekly count");
   Check(zone[0].Start==new DateTime(2026,3,2,15,0,0,DateTimeKind.Utc).ToLocalTime()&&zone[1].Start==new DateTime(2026,3,9,14,0,0,DateTimeKind.Utc).ToLocalTime(),"DST wall time");
   var iana=Parse(Calendar(Event("UID:z\r\nDTSTART;TZID=America/Chicago:20260309T090000\r\nSUMMARY:Office"))).Events.Single();Check(iana.Start==zone[1].Start,"IANA mapping");
   var series=Calendar(Event("UID:r\r\nDTSTART:20260406T100000\r\nDTEND:20260406T110000\r\nRRULE:FREQ=WEEKLY;COUNT=5;BYDAY=MO\r\nEXDATE:20260413T100000\r\nRDATE:20260512T100000\r\nSUMMARY:Standup"),
    Event("UID:r\r\nRECURRENCE-ID:20260420T100000\r\nDTSTART:20260421T120000\r\nSUMMARY:Moved"),
    Event("UID:r\r\nRECURRENCE-ID:20260427T100000\r\nSTATUS:CANCELLED"));
   var events=Parse(series).Events;
   Check(events.Count==4,"weekly exceptions and RDATE");
   var moved=events.Single(x=>x.Title=="Moved");Check(moved.Start==new DateTime(2026,4,21,12,0,0)&&moved.End==new DateTime(2026,4,21,13,0,0),"moved instance inherits duration");
   Check(events.All(x=>x.Start.Day!=13&&x.Start.Day!=27),"excluded and cancelled");
   Check(events.Select(x=>x.EventId).Distinct().Count()==events.Count,"distinct instance IDs");
   Check(events.Select(x=>x.EventId).SequenceEqual(Parse(series).Events.Select(x=>x.EventId)),"stable instance IDs");
   Check(!events.Select(x=>x.EventId).Intersect(Parse(series,Feed("ics:other")).Events.Select(x=>x.EventId)).Any(),"provider-scoped IDs");
   var monthly=Parse(Calendar(Event("UID:m\r\nDTSTART:20260130T090000\r\nRRULE:FREQ=MONTHLY;COUNT=3;BYDAY=MO,TU,WE,TH,FR;BYSETPOS=-1\r\nSUMMARY:Last business day"))).Events;
   Check(monthly.Select(x=>x.Start.Date).SequenceEqual(new[]{new DateTime(2026,1,30),new DateTime(2026,2,27),new DateTime(2026,3,31)}),"monthly BYSETPOS");
   var ordinal=Parse(Calendar(Event("UID:o\r\nDTSTART:20260105T090000\r\nRRULE:FREQ=MONTHLY;COUNT=3;BYDAY=1MO"))).Events;Check(ordinal[1].Start.Day==2&&ordinal[2].Start.Day==2,"monthly ordinal weekday");
   var yearly=Parse(Calendar(Event("UID:y\r\nDTSTART;VALUE=DATE:20240101\r\nRRULE:FREQ=YEARLY;BYMONTH=1;BYMONTHDAY=1"))).Events;Check(yearly.Count==1&&yearly[0].Start==new DateTime(2026,1,1),"yearly date");
   var daily=Parse(Calendar(Event("UID:d\r\nDTSTART:20260406T090000\r\nRRULE:FREQ=DAILY;INTERVAL=2;UNTIL=20260410T090000"))).Events;Check(daily.Count==3&&daily[2].Start.Day==10,"daily interval UNTIL");
   var bymonth=Parse(Calendar(Event("UID:n\r\nDTSTART;VALUE=DATE:20260131\r\nRRULE:FREQ=MONTHLY;COUNT=3;BYMONTHDAY=-1"))).Events;Check(bymonth[1].Start.Day==28&&bymonth[2].Start.Day==31,"negative month day");
   Check(Parse(Calendar(Event("UID:c\r\nSTATUS:CANCELLED"))).Events.Count==0,"cancelled master");
   Check(Parse(Calendar()).Events.Count==0,"empty valid calendar");
   Reject(()=>Parse("<html>login</html>"),"HTML not a feed");
   Reject(()=>Parse("BEGIN:VCALENDAR\r\nBEGIN:VEVENT\r\nUID:x"),"truncated feed");
   Reject(()=>Parse(Calendar(Event("UID:t\r\nDTSTART;TZID=Unknown/TZ:20260406T090000"))),"unknown zone");
   Reject(()=>Parse(Calendar(Event("UID:t\r\nDTSTART:20260406T090000\r\nRRULE:FREQ=HOURLY"))),"unsupported rule");
   Reject(()=>Parse(Calendar(Event("UID:t\r\nDTSTART:20260406T090000\r\nRRULE:FREQ=DAILY;BYHOUR=9"))),"unsupported property");
   Reject(()=>Parse(Calendar(Event("DTSTART:20260406T090000"))),"missing UID");
   var feed=Feed();feed.Snapshot=Parse(series,feed);feed.Hidden=true;var second=Feed("ics:second");second.Snapshot=Parse(Calendar(Event("UID:b\r\nDTSTART;VALUE=DATE:20260407")),second);
   Directory.CreateDirectory(root);var sentinel=Path.Combine(root,"icloud.dat");File.WriteAllText(sentinel,"synthetic untouched");
   SubscriptionStore.Save(root,new List<CalendarSubscription>{feed,second});
   byte[] encrypted=File.ReadAllBytes(Path.Combine(root,"subscriptions.dat"));
   Check(!Encoding.UTF8.GetString(encrypted).Contains("private-fixture"),"link encrypted");
   Check(!Encoding.UTF8.GetString(encrypted).Contains("Standup"),"event encrypted");
   var reread=SubscriptionStore.Read(root);Check(reread.Count==2&&reread[0].Hidden&&reread[0].Url==feed.Url&&reread[0].Argb==feed.Argb,"feed settings round-trip");
   Check(reread[0].Snapshot.Events.Select(e=>e.EventId).SequenceEqual(feed.Snapshot.Events.Select(e=>e.EventId)),"cache and IDs preserved");
   Check(reread[1].Snapshot.Events.Single().Start.Date==new DateTime(2026,4,7),"all-day cache round-trip");
   Check(reread[0].Snapshot.Events.Single(x=>x.Title=="Moved").Start==moved.Start,"timed cache round-trip");
   reread.RemoveAt(0);SubscriptionStore.Save(root,reread);Check(SubscriptionStore.Read(root).Single().Id=="ics:second","remove feed and cached events");
   Check(File.ReadAllText(sentinel)=="synthetic untouched","iCloud file untouched");
   File.WriteAllText(Path.Combine(root,"subscriptions.dat"),"invalid");Reject(()=>SubscriptionStore.Read(root),"invalid encrypted store");
   Console.WriteLine("Passed "+count+" subscription regression checks.");
  }finally{if(Directory.Exists(root))Directory.Delete(root,true);}
 }
}
