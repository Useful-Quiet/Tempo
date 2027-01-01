using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

public sealed class WidgetProfile {
 public string Id {get;set;}
 public string Name {get;set;}
 public Dictionary<string,string> Settings {get;set;}
 public Dictionary<string,bool> Visibility {get;set;}
 public bool Hidden {get;set;}
 public WidgetProfile(){Settings=new Dictionary<string,string>();Visibility=new Dictionary<string,bool>();}
 internal bool Visible(string id,bool fallback){bool value;return Visibility.TryGetValue(id??"",out value)?value:fallback;}
}
internal static class WidgetStore {
 internal const int MaxWidgets=12;
 internal static string DirectoryPath {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Tempo");}}
 internal static WidgetProfile Create(string name){return new WidgetProfile{Id=Guid.NewGuid().ToString("N"),Name=name};}
 internal static List<WidgetProfile> Read(string dir){
  string path=Path.Combine(dir,"widgets.dat");
  if(!File.Exists(path)){
   var first=Create("Tempo");
   string legacy=Path.Combine(dir,"settings.txt");
   if(File.Exists(legacy))foreach(var l in File.ReadAllLines(legacy)){int i=l.IndexOf('=');if(i>0)first.Settings[l.Substring(0,i)]=l.Substring(i+1);}
   return new List<WidgetProfile>{first};
  }
  if(new FileInfo(path).Length>4000000)throw new IOException("Widget settings exceed limits.");
  var result=new JavaScriptSerializer().Deserialize<List<WidgetProfile>>(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser)));
  Validate(result);return result;
 }
 internal static void Validate(List<WidgetProfile> profiles){
  if(profiles==null||profiles.Count>MaxWidgets||profiles.Any(p=>p==null||String.IsNullOrWhiteSpace(p.Name)||p.Name.Length>64||p.Id==null||p.Id.Length!=32||!p.Id.All(Uri.IsHexDigit)||p.Settings==null||p.Visibility==null)||profiles.Select(p=>p.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=profiles.Count)throw new IOException("Invalid widget settings.");
 }
 internal static void Save(string dir,List<WidgetProfile> profiles){
  Validate(profiles);Directory.CreateDirectory(dir);
  string path=Path.Combine(dir,"widgets.dat"),tmp=path+".new";
  var bytes=ProtectedData.Protect(Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(profiles)),null,DataProtectionScope.CurrentUser);
  File.WriteAllBytes(tmp,bytes);if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
 }
 // Combine the visible date horizons in one request, retaining existing provider
 // parser and network bounds. Hidden widgets retain their last viewing horizon.
 internal static Tuple<DateTime,DateTime> Horizon(IEnumerable<DateTime> dates){
  var months=dates.Select(d=>new DateTime(d.Year,d.Month,1)).ToList();
  if(months.Count==0)months.Add(new DateTime(DateTime.Today.Year,DateTime.Today.Month,1));
  return Tuple.Create(months.Min().AddMonths(-1),months.Max().AddMonths(3));
 }
 internal static bool Covers(DateTime from,DateTime to,Tuple<DateTime,DateTime> needed){return from<=needed.Item1&&to>=needed.Item2;}
}
internal sealed class WidgetContext : ApplicationContext {
 internal static WidgetContext Current {get;private set;}
 readonly List<WidgetProfile> profiles;
 internal readonly List<Tempo> Widgets=new List<Tempo>();
 readonly NotifyIcon tray;
 readonly ContextMenuStrip trayMenu=new ContextMenuStrip();
 readonly Timer syncTimer=new Timer();
 bool disposed;
 internal WidgetContext(){
  profiles=WidgetStore.Read(WidgetStore.DirectoryPath);
  // Commit the legacy import before opening windows. Never overwrite unreadable storage.
  WidgetStore.Save(WidgetStore.DirectoryPath,profiles);
  Current=this;
  tray=new NotifyIcon{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)??SystemIcons.Application,Text="Tempo "+typeof(Tempo).Assembly.GetName().Version.ToString(3)+" (preview)",Visible=true,ContextMenuStrip=trayMenu};
  trayMenu.Opening+=(s,e)=>BuildTrayMenu();
  tray.DoubleClick+=(s,e)=>{if(Widgets.Count==0)AddWidget();else foreach(var widget in Widgets.ToArray())widget.RevealWidget();};
  foreach(var p in profiles)Widgets.Add(new Tempo(p));
  if(Widgets.Count>0)Widgets[0].InitializeProviders();
  foreach(var widget in Widgets.ToArray()){widget.Show();if(widget.Profile.Hidden)widget.RestoreHidden();}
  syncTimer.Interval=30000;syncTimer.Tick+=(s,e)=>{if(Widgets.Count>0)Widgets[0].Sync();};syncTimer.Start();
  if(Widgets.Count>0)Widgets[0].Sync();
 }
 internal bool Save(){
  try{WidgetStore.Save(WidgetStore.DirectoryPath,profiles);return true;}
  catch{tray.ShowBalloonTip(4000,"Tempo","Widget settings could not be saved. Existing saved data was kept.",ToolTipIcon.Warning);return false;}
 }
 internal void InvalidateAll(){foreach(var widget in Widgets.ToArray())if(!widget.IsDisposed)widget.Invalidate();}
 internal Tuple<DateTime,DateTime> Horizon(){return WidgetStore.Horizon(Widgets.Select(w=>w.SelectedDate));}
 internal bool DesktopWindow(IntPtr hwnd){return Widgets.Any(w=>w.IsDesktopWidget&&w.IsHandleCreated&&(w.Handle==hwnd||w.OwnsDecoration(hwnd)));}
 void BuildTrayMenu(){
  foreach(ToolStripItem item in trayMenu.Items.Cast<ToolStripItem>().ToArray())item.Dispose();trayMenu.Items.Clear();
  trayMenu.Items.Add("New widget",null,(s,e)=>AddWidget()).Enabled=profiles.Count<WidgetStore.MaxWidgets;
  foreach(var widget in Widgets.ToArray()){
   var item=new ToolStripMenuItem(widget.Profile.Name+(widget.Profile.Hidden?" (hidden)":""));
   item.DropDownItems.Add("Show",null,(s,e)=>widget.RevealWidget());
   item.DropDownItems.Add("Hide",null,(s,e)=>widget.HideWidget());
   item.DropDownItems.Add("Settings",null,(s,e)=>{widget.RevealWidget();widget.ShowSettings();});
   item.DropDownItems.Add("Rename",null,(s,e)=>{widget.RevealWidget();widget.RenameWidget();});
   item.DropDownItems.Add("Remove",null,(s,e)=>widget.RemoveWidget());
   trayMenu.Items.Add(item);
  }
  trayMenu.Items.Add(new ToolStripSeparator());
  trayMenu.Items.Add("Check for updates",null,async(s,e)=>await GitHubUpdater.CheckAsync(null));
  trayMenu.Items.Add(new ToolStripMenuItem("Start with Windows",null,(s,e)=>{try{Installer.ToggleStartup();}catch(Exception ex){MessageBox.Show(ex.Message,"Tempo");}}){Checked=Installer.Startup});
  trayMenu.Items.Add("Exit Tempo",null,(s,e)=>Application.Exit());
 }
 internal void AddWidget(){
  if(profiles.Count>=WidgetStore.MaxWidgets){MessageBox.Show("Tempo supports up to twelve widgets.","Tempo");return;}
  int n=2;while(profiles.Any(profile=>String.Equals(profile.Name,"Tempo "+n,StringComparison.OrdinalIgnoreCase)))n++;
  var p=WidgetStore.Create(profiles.Count==0?"Tempo":"Tempo "+n);
  // Offset new widgets within the current monitor work area.
  var area=Screen.PrimaryScreen.WorkingArea;int dpi=DpiSupport.MonitorDpi(Screen.PrimaryScreen);
  int offset=DpiSupport.Scale(32*(profiles.Count%8),96,dpi);
  p.Settings["x"]=(area.Right-DpiSupport.Scale(380,96,dpi)-offset).ToString();
  p.Settings["y"]=(area.Top+DpiSupport.Scale(30,96,dpi)+offset).ToString();
  profiles.Add(p);if(!Save()){profiles.Remove(p);return;}
  var widget=new Tempo(p);Widgets.Add(widget);widget.InitializeProviders();widget.Show();widget.RevealWidget();widget.Sync();
 }
 internal bool Contains(WidgetProfile p){return profiles.Contains(p);}
 internal void Remove(Tempo widget){
  int index=profiles.IndexOf(widget.Profile);if(index<0)return;
  profiles.RemoveAt(index);if(!Save()){profiles.Insert(index,widget.Profile);return;}
  Widgets.Remove(widget);widget.CloseRemoved();InvalidateAll();
 }
 protected override void Dispose(bool disposing){
  if(disposing&&!disposed){disposed=true;syncTimer.Stop();syncTimer.Dispose();tray.Visible=false;tray.Dispose();trayMenu.Dispose();Current=null;}
  base.Dispose(disposing);
 }
}

 // All layout decisions use 96-DPI logical coordinates, never persisted pixels.
 internal sealed class WidgetLayout {
  internal Rectangle Month,Agenda;
  internal static string Arrangement(string value){return value=="Side-by-side"||value=="Automatic"?value:"Stacked";}
  internal static string Density(string value){return value=="Compact"?"Compact":"Standard";}
  internal static int EventRow(string density){return Density(density)=="Compact"?35:43;}
  internal static int DayRow(string density){return Density(density)=="Compact"?20:23;}
  internal static Rectangle ClipHit(Rectangle row,Rectangle viewport){return Rectangle.Intersect(row,viewport);}
  internal static WidgetLayout Calculate(string view,string arrangement,int width,int height){
   var result=new WidgetLayout();int w=Math.Max(0,width-24),h=Math.Max(0,height-81);
   if(w==0||h==0)return result;
   var body=new Rectangle(12,51,w,h);
   if(view=="Month"){result.Month=new Rectangle(body.X,body.Y,body.Width,Math.Min(h,Math.Max(230,height-90)));return result;}
   if(view!="Month + agenda"){result.Agenda=body;return result;}
   string mode=Arrangement(arrangement);
   bool side=mode!="Stacked"&&w>=616&&h>=205&&(mode=="Side-by-side"||width>=height);
   if(side){int left=(w-12)/2;result.Month=new Rectangle(body.X,body.Y,left,h);result.Agenda=new Rectangle(body.X+left+12,body.Y,w-left-12,h);}
   else{
    int cal=Math.Min(Math.Min(260,Math.Max(205,(height-110)/2)),Math.Max(0,h-12-68));
    if(cal<125){cal=Math.Min(h,Math.Max(0,(h-12)/2));}
    result.Month=new Rectangle(body.X,body.Y,w,cal);
    int offset=Math.Min(h,cal+12);result.Agenda=new Rectangle(body.X,body.Y+offset,w,h-offset);
   }
   return result;
  }
 }

 // Pure logical-coordinate geometry and ordering for the standalone Month
 // renderer. Keep the legacy Month + agenda pane unchanged.
 internal sealed class MonthGrid {
  internal readonly DateTime Start;
  internal readonly bool Detailed;
  readonly Rectangle grid;
  internal MonthGrid(Rectangle area,DateTime month){
   var first=new DateTime(month.Year,month.Month,1);
   Start=first.AddDays(-(int)first.DayOfWeek);
   grid=new Rectangle(area.X+8,area.Y+61,Math.Max(0,area.Width-16),Math.Max(0,area.Height-65));
   Detailed=grid.Width/7-2>=78&&grid.Height/6-2>=39;
  }
  internal Rectangle Cell(int index){
   int col=index%7,row=index/7;
   int left=grid.X+grid.Width*col/7,top=grid.Y+grid.Height*row/6;
   int right=grid.X+grid.Width*(col+1)/7,bottom=grid.Y+grid.Height*(row+1)/6;
   return new Rectangle(left,top,Math.Max(0,right-left-2),Math.Max(0,bottom-top-2));
  }
  internal static int Capacity(Rectangle cell){return Math.Max(0,(cell.Height-21)/18);}
  internal static int VisibleCount(int capacity,int count){return capacity<=0?0:Math.Max(0,count>capacity?Math.Max(1,capacity-1):count);}
  internal static Rectangle Row(Rectangle cell,int index){
   if(index<0||index>=Capacity(cell))return Rectangle.Empty;
   return new Rectangle(cell.X+2,cell.Y+19+index*18,Math.Max(0,cell.Width-4),16);
  }
  internal static Rectangle Overflow(Rectangle cell,int count){
   int capacity=Capacity(cell);if(capacity==0||count<=capacity)return Rectangle.Empty;
   if(capacity==1)return new Rectangle(cell.X+cell.Width/2,cell.Y+1,cell.Width-cell.Width/2-3,17);
   return Row(cell,VisibleCount(capacity,count));
  }
  internal static bool Occurs(Entry e,DateTime d){return e.Start<d.Date.AddDays(1)&&(e.End>e.Start?e.End>d.Date:e.Start>=d.Date);}
  internal static List<Entry> ForDay(IEnumerable<Entry> events,DateTime date){
   return events.Where(e=>Occurs(e,date)).OrderBy(e=>e.AllDay?0:1).ThenBy(e=>e.Start).ThenBy(e=>e.Title,StringComparer.CurrentCultureIgnoreCase).ToList();
  }
  internal static string Title(Entry e){return String.IsNullOrWhiteSpace(e.Title)?"Untitled event":e.Title;}
  internal static string TimeLabel(Entry e,DateTime date){return e.AllDay?"All day":e.Start.Date<date.Date?"Continues":e.Start.ToString("h:mm tt");}
  internal static string RowLabel(Entry e,DateTime date){
   string title=Title(e).Replace("\r"," ").Replace("\n"," ");
   if(e.AllDay)return title;
   if(e.Start.Date<date.Date)return "↪ "+title;
   return e.Start.ToString(e.Start.Minute==0?"h tt":"h:mm tt")+" "+title;
  }
 }
