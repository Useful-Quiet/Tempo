using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Reflection;
[assembly: AssemblyVersion("0.8.1.0")]
[assembly: AssemblyFileVersion("0.8.1.0")]
[assembly: AssemblyProduct("Tempo")]

static class Program {
 [STAThread] static void Main(string[] args){ DpiSupport.Enable(); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); try { int parent=0; int p=Array.IndexOf(args,"--parent"); if(p>=0&&p+1<args.Length)int.TryParse(args[p+1],out parent); if(args.Contains("--remove")){Installer.Remove(int.Parse(args[1]));return;} if(args.Contains("--uninstall")){Installer.BeginUninstall();return;} if(args.Contains("--install")||(!Installer.RunningInstalled&&!args.Contains("--run"))){if(args.Contains("--quiet")||MessageBox.Show("Install Tempo for your Windows account?","Tempo",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes){Installer.Install(args.Contains("--quiet"),parent);return;}return;} }catch(Exception ex){MessageBox.Show(ex.Message,"Tempo",MessageBoxButtons.OK,MessageBoxIcon.Error);return;} bool first; using(var mutex=new System.Threading.Mutex(true,"Local\\Tempo-Desktop",out first)){if(!first)return; try{using(var context=new WidgetContext())Application.Run(context);}catch(Exception ex){MessageBox.Show("Tempo could not start. Existing settings were kept.\n"+ex.Message,"Tempo",MessageBoxButtons.OK,MessageBoxIcon.Error);}} }
}
// Single source for all human-readable version displays; never hardcode a release label.
internal static class AppVersion {
 internal static readonly string Number=typeof(AppVersion).Assembly.GetName().Version.ToString(3);
 internal static readonly string SettingsLabel="Version "+Number;
 internal static readonly string MenuLabel=SettingsLabel+" preview";
 internal static readonly string TrayLabel="Tempo "+Number+" (preview)";
}
class Entry { public bool AllDay; public DateTime Start, End; public string CalendarId="", EventId="", Location="", Notes=""; public string Title, Calendar; public Color Color; public Entry(DateTime t,string n,string c,Color color){Start=End=t;Title=n;Calendar=c;Color=color;} }
partial class Tempo : Form {
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int a,ref int v,int s);
 [DllImport("user32.dll")] static extern bool ReleaseCapture();
 [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
 internal WidgetProfile Profile {get;private set;}
 readonly Dictionary<string,string> prefs;
 readonly List<KeyValuePair<Rectangle,Action>> hits=new List<KeyValuePair<Rectangle,Action>>();
 readonly Timer saveTimer=new Timer(), clock=new Timer();
 DateTime selected=DateTime.Today, month=DateTime.Today, lastDay=DateTime.Today;
 string view="Month + agenda", theme="System", arrangement="Stacked", density="Standard"; bool earth, sharp, locked, ready, animations=true; int scroll;
 Color panel,fg,dim,card,line,accent; Font normal,small,heading,big; ContextMenuStrip menu; bool light;
 int widgetDpi=96; bool changingDisplay, movingWidget; string displaySignature="", savedMonitor=""; int savedDpi=96; Rectangle savedArea;
 internal Tempo(WidgetProfile profile){
 Profile=profile;prefs=profile.Settings;
  Text=profile.Name; FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; StartPosition=FormStartPosition.Manual; AutoScaleMode=AutoScaleMode.None; DoubleBuffered=true; SetStyle(ControlStyles.ResizeRedraw,true);
  view=Get("view","Month + agenda"); arrangement=WidgetLayout.Arrangement(Get("arrangement","")); density=WidgetLayout.Density(Get("density","")); theme=Get("theme","System"); earth=Get("earth","0")=="1"; animations=Get("animations","1")=="1"; sharp=Get("sharp","0")=="1"; locked=Get("locked","0")=="1";
  RestoreDisplay();
  InitDesktopMode();
  normal=MakeFont(10,FontStyle.Regular);small=MakeFont(8.5f,FontStyle.Regular);heading=MakeFont(12,FontStyle.Bold);big=MakeFont(23,FontStyle.Bold);
  ApplyTheme(); Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
  BuildMenu(); saveTimer.Interval=400; saveTimer.Tick+=(s,e)=>{saveTimer.Stop();SavePrefs();}; clock.Interval=30000;clock.Tick+=(s,e)=>{if(lastDay!=DateTime.Today){lastDay=DateTime.Today;Invalidate();} if(theme=="System"&&light!=SystemLight()){ApplyTheme();Invalidate();}};clock.Start(); ready=true;
 }
 Font MakeFont(float size,FontStyle style){return new Font("Segoe UI Variable Text",size*96f/72f,style,GraphicsUnit.Pixel);}
 string Get(string key,string fallback){string v;return prefs.TryGetValue(key,out v)?v:fallback;}
 int Num(string key,int fallback){int v;return int.TryParse(Get(key,""),out v)?v:fallback;}
 void SavePrefs(){
  if(WidgetContext.Current==null||!WidgetContext.Current.Contains(Profile))return;
  foreach(var l in new[]{"x="+lastWidgetBounds.X,"y="+lastWidgetBounds.Y,"w="+lastWidgetBounds.Width,"h="+lastWidgetBounds.Height,"monitor="+savedMonitor,"dpi="+savedDpi,"areaX="+savedArea.X,"areaY="+savedArea.Y,"view="+view,"arrangement="+arrangement,"density="+density,"theme="+theme,"earth="+(earth?1:0),"glass=0","animations="+(animations?1:0),"sharp="+(sharp?1:0),"locked="+(locked?1:0),"placement="+DesktopPlacement.WriteMode(desktopMode)}){
   int i=l.IndexOf('=');prefs[l.Substring(0,i)]=l.Substring(i+1);
  }
  WidgetContext.Current.Save();
 }
 internal DateTime SelectedDate {get{return selected;}}
 internal bool IsDesktopWidget {get{return desktopMode&&!widgetHidden;}}
 internal void RenameWidget(){
  using(var dialog=new StyledDialog(this,"Rename widget",388,172)){
   dialog.AddLabel("Widget name",16,48,356);var input=dialog.Input(16,75,356,false);input.MaxLength=64;input.Text=Profile.Name;
   var save=dialog.MakeButton("Save",248,125,124,32,accent);dialog.Controls.Add(save);dialog.AcceptButton=save;
   save.Click+=(a,b)=>{string name=input.Text.Trim();if(name.Length==0)return;if(WidgetContext.Current.Widgets.Any(w=>w!=this&&String.Equals(w.Profile.Name,name,StringComparison.OrdinalIgnoreCase))){MessageBox.Show(dialog,"Use a distinct widget name.","Tempo");return;}var old=Profile.Name;Profile.Name=name;if(WidgetContext.Current.Save()){Text=name;Invalidate();dialog.DialogResult=DialogResult.OK;}else Profile.Name=old;};
   dialog.ShowDialog(this);
  }
 }
 internal void RemoveWidget(){if(MessageBox.Show("Remove widget "+Profile.Name+"? Your calendars and other widgets will be kept.","Tempo",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes)WidgetContext.Current.Remove(this);}
 bool removed;
 internal void CloseRemoved(){removed=true;Close();}
 protected override void OnFormClosing(FormClosingEventArgs e){if(!removed&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;HideWidget();}base.OnFormClosing(e);}
 static bool providersLoaded;
 internal void InitializeProviders(){if(providersLoaded)return;providersLoaded=true;LoadCloudCache();LoadSubscriptions();}
 static void InvalidateWidgets(){if(WidgetContext.Current!=null)WidgetContext.Current.InvalidateAll();}
 bool SystemLight(){try{using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))return k!=null&&Convert.ToInt32(k.GetValue("AppsUseLightTheme",0))==1;}catch{return false;}}
 Color Mix(Color a,Color b,double t){return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));}
 void ApplyTheme(){light=theme=="Light"||(theme=="System"&&SystemLight());panel=light?Color.FromArgb(243,243,245):Color.FromArgb(32,32,34);if(earth)panel=light?Color.FromArgb(241,239,229):Color.FromArgb(37,41,35);fg=light?Color.FromArgb(23,23,27):Color.FromArgb(244,244,247);dim=Mix(panel,fg,.83);card=Mix(panel,fg,.07);line=Mix(panel,fg,.13);accent=earth?Color.FromArgb(155,180,125):Color.FromArgb(76,194,255);BackColor=panel;Opacity=1;if(IsHandleCreated){int corner=sharp?1:2;int dark=light?0:1;try{DwmSetWindowAttribute(Handle,33,ref corner,4);DwmSetWindowAttribute(Handle,20,ref dark,4);}catch{}}}
 protected override void OnShown(EventArgs e){base.OnShown(e);UpdateWidgetDpi(DpiSupport.WindowDpi(Handle));CaptureWidgetBounds();ApplyTheme();StartDesktopPlacement();SyncDecoration();}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x80;return p;}}
 protected override void OnMove(EventArgs e){base.OnMove(e);CaptureWidgetBounds();QueueSave();SyncDecoration();} protected override void OnResize(EventArgs e){base.OnResize(e);CaptureWidgetBounds();QueueSave();SyncDecoration();}
  void RestoreDisplay(){
  var primary=Screen.PrimaryScreen;var area=primary.WorkingArea;
  int oldDpi=DpiSupport.Valid(Num("dpi",96));bool existing=prefs.ContainsKey("w")&&prefs.ContainsKey("h");
  var saved=new Rectangle(Num("x",area.Right-DpiSupport.Scale(380,96,DpiSupport.MonitorDpi(primary))),Num("y",area.Top+DpiSupport.Scale(30,96,DpiSupport.MonitorDpi(primary))),Math.Max(1,Math.Min(12800,Num("w",360))),Math.Max(1,Math.Min(12800,Num("h",560))));
  var screen=Screen.AllScreens.FirstOrDefault(x=>x.DeviceName==Get("monitor",""))??Screen.FromRectangle(saved);
  widgetDpi=DpiSupport.MonitorDpi(screen);var target=screen.WorkingArea;
  bool same=Get("monitor","")==screen.DeviceName;
  var oldArea=new Rectangle(Num("areaX",target.X),Num("areaY",target.Y),target.Width,target.Height);
  if(!existing){saved.Width=DpiSupport.Scale(360,96,widgetDpi);saved.Height=DpiSupport.Scale(560,96,widgetDpi);oldDpi=widgetDpi;}
  saved.Width=Math.Max(DpiSupport.Scale(320,96,oldDpi),saved.Width);saved.Height=Math.Max(DpiSupport.Scale(420,96,oldDpi),saved.Height);
  Bounds=DpiSupport.Restore(saved,oldArea,target,oldDpi,widgetDpi,same);UpdateWidgetDpi(widgetDpi);
  RememberDisplay(screen);displaySignature=DisplaySignature();
 }
 static string DisplaySignature(){return string.Join("|",Screen.AllScreens.OrderBy(x=>x.DeviceName).Select(x=>x.DeviceName+x.Bounds+x.WorkingArea+DpiSupport.MonitorDpi(x)).ToArray());}
 void RememberDisplay(Screen screen){savedMonitor=screen.DeviceName;savedArea=screen.WorkingArea;savedDpi=widgetDpi;}
 void UpdateWidgetDpi(int dpi){widgetDpi=DpiSupport.Valid(dpi);var area=Screen.FromRectangle(Bounds).WorkingArea;MinimumSize=new Size(Math.Min(area.Width,DpiSupport.Scale(320,96,widgetDpi)),Math.Min(area.Height,DpiSupport.Scale(420,96,widgetDpi)));hits.Clear();Invalidate();}
 void RecoverDisplay(){
  if(!ready||changingDisplay||movingWidget||widgetHidden||WindowState!=FormWindowState.Normal||!IsHandleCreated||!DesktopAnchor.IsWindowEnabled(Handle)||(menu!=null&&menu.Visible))return;
  string signature=DisplaySignature();if(signature==displaySignature)return;
  changingDisplay=true;try{
   var screen=Screen.AllScreens.FirstOrDefault(x=>x.DeviceName==savedMonitor)??Screen.FromRectangle(lastWidgetBounds);
   int dpi=DpiSupport.MonitorDpi(screen);var restored=DpiSupport.Restore(lastWidgetBounds,savedArea,screen.WorkingArea,savedDpi,dpi,screen.DeviceName==savedMonitor);
   MinimumSize=Size.Empty;Bounds=restored;UpdateWidgetDpi(DpiSupport.WindowDpi(Handle));Bounds=DpiSupport.Fit(Bounds,Screen.FromRectangle(Bounds).WorkingArea);
   displaySignature=signature;
  }finally{changingDisplay=false;}CaptureWidgetBounds();QueueSave();
 }
 void QueueSave(){if(!ready)return;saveTimer.Stop();saveTimer.Start();}
 void Change(){ApplyTheme();BuildMenu();QueueSave();Invalidate();SyncDecoration();}
 void BuildMenu(){var old=menu;menu=new ContextMenuStrip();menu.Items.Add("Show widget",null,(s,e)=>RevealWidget());menu.Items.Add("New widget",null,(s,e)=>WidgetContext.Current.AddWidget());menu.Items.Add("Rename widget",null,(s,e)=>RenameWidget());menu.Items.Add("Remove widget",null,(s,e)=>RemoveWidget());var v=new ToolStripMenuItem("View");foreach(string item in new[]{"Month + agenda","Month","Agenda","Week"}){string value=item;v.DropDownItems.Add(new ToolStripMenuItem(value,null,(s,e)=>{view=value;scroll=0;Change();}){Checked=view==value});}menu.Items.Add(v);menu.Items.Add("Layout and density",null,(s,e)=>LayoutSettings());var t=new ToolStripMenuItem("Theme");foreach(string item in new[]{"System","Light","Dark"}){string value=item;t.DropDownItems.Add(new ToolStripMenuItem(value,null,(s,e)=>{theme=value;Change();}){Checked=theme==value});}menu.Items.Add(t);menu.Items.Add(new ToolStripMenuItem("Earth-tone palette",null,(s,e)=>{earth=!earth;Change();}){Checked=earth});menu.Items.Add(new ToolStripMenuItem("Animations",null,(s,e)=>{animations=!animations;Change();}){Checked=animations});menu.Items.Add("Exterior decoration",null,(s,e)=>DecorationSettings());menu.Items.Add(new ToolStripMenuItem("Sharper corners",null,(s,e)=>{sharp=!sharp;Change();}){Checked=sharp});menu.Items.Add(new ToolStripMenuItem("Lock position and size",null,(s,e)=>{locked=!locked;Change();}){Checked=locked});menu.Items.Add("Today",null,(s,e)=>Today());var placement=new ToolStripMenuItem("Placement");placement.DropDownItems.Add(new ToolStripMenuItem("Desktop mode",null,(s,e)=>SetDesktopMode(true)){Checked=desktopMode});placement.DropDownItems.Add(new ToolStripMenuItem("Floating mode",null,(s,e)=>SetDesktopMode(false)){Checked=!desktopMode});menu.Items.Add(placement);menu.Items.Add("Hide widget",null,(s,e)=>HideWidget());menu.Items.Add(new ToolStripSeparator());menu.Items.Add("Check for updates",null,async (s,e)=>await GitHubUpdater.CheckAsync(this));menu.Items.Add(new ToolStripMenuItem("Start with Windows",null,(s,e)=>{try{Installer.ToggleStartup();BuildMenu();}catch(Exception ex){MessageBox.Show(ex.Message,"Tempo");}}){Checked=Installer.Startup});menu.Items.Add("Connect iCloud",null,(s,e)=>Account());menu.Items.Add("Calendar subscriptions",null,(s,e)=>ManageSubscriptions());menu.Items.Add("Sync now",null,(s,e)=>Sync(true,true));menu.Items.Add("Disconnect iCloud",null,(s,e)=>DisconnectCloud());menu.Items.Add(new ToolStripMenuItem(AppVersion.MenuLabel){Enabled=false});menu.Items.Add("Exit Tempo",null,(s,e)=>Application.Exit());ContextMenuStrip=menu;if(old!=null){BeginInvokeIfReady(old);}}


 static List<Entry> synced=new List<Entry>(); static List<CloudCalendar> calendars=new List<CloudCalendar>(); static CloudPreferences sharedPrefs=new CloudPreferences(); CloudPreferences cloudPrefs {get{return sharedPrefs;}set{sharedPrefs=value;}} static bool syncing; static int generation; static DateTime rangeStart,rangeEnd,sharedNextSync,sharedLastSync,requestFrom,requestTo; DateTime nextSync {get{return sharedNextSync;}set{sharedNextSync=value;}} DateTime lastSync {get{return sharedLastSync;}set{sharedLastSync=value;}} static string syncStatus="iCloud not connected";
 void LoadCloudCache(){if(!ICloud.Configured)return;cloudPrefs=CloudStore.ReadPreferences();var cache=CloudStore.ReadCache();if(cache!=null&&cache.Events!=null&&cache.Calendars!=null){ApplySnapshot(cache);syncStatus="Cached | "+lastSync.ToString("MMM d, h:mm tt");Invalidate();}}
 void ApplySnapshot(CloudSnapshot snap){synced=snap.Events.Select(e=>e.ToEntry()).ToList();calendars=snap.Calendars;rangeStart=snap.From;rangeEnd=snap.To;lastSync=snap.LastSync;}
 internal async void Sync(bool force=false,bool forceSubscriptions=false){if(WidgetContext.Current==null)return;SyncSubscriptions(forceSubscriptions);if(syncing||!ICloud.Configured)return;var range=WidgetContext.Current.Horizon();var start=range.Item1;var end=range.Item2;if(!force&&DateTime.Now<nextSync&&WidgetStore.Covers(requestFrom,requestTo,range))return;requestFrom=start;requestTo=end;syncing=true;int g=generation;syncStatus="Syncing iCloud...";InvalidateWidgets();try{var credentials=ICloud.Load();var result=await System.Threading.Tasks.Task.Run(()=>ICloud.Fetch(credentials[0],credentials[1],start,end));if(WidgetContext.Current==null||g!=generation)return;ApplySnapshot(result);syncStatus="iCloud synced "+lastSync.ToString("h:mm tt");try{CloudStore.SaveCache(result);}catch{syncStatus="Synced | offline cache unavailable";}nextSync=DateTime.Now.AddMinutes(cloudPrefs.Interval);}catch(System.Net.WebException ex){if(g==generation){var response=ex.Response as System.Net.HttpWebResponse;bool auth=response!=null&&(response.StatusCode==System.Net.HttpStatusCode.Unauthorized||response.StatusCode==System.Net.HttpStatusCode.Forbidden);syncStatus=auth?"iCloud sign-in failed":lastSync==DateTime.MinValue?"Sync failed | retry in settings":"Offline | "+lastSync.ToString("MMM d, h:mm tt");nextSync=DateTime.Now.AddMinutes(cloudPrefs.Interval);if(response!=null)response.Dispose();}}catch(Exception){if(g==generation){syncStatus=lastSync==DateTime.MinValue?"Sync failed | retry in settings":"Cached | "+lastSync.ToString("MMM d, h:mm tt");nextSync=DateTime.Now.AddMinutes(cloudPrefs.Interval);}}finally{syncing=false;InvalidateWidgets();if(g!=generation&&ICloud.Configured&&WidgetContext.Current!=null&&WidgetContext.Current.Widgets.Count>0)WidgetContext.Current.Widgets[0].Sync(true);}}
 void SaveCloudPreferences(){try{CloudStore.SavePreferences(cloudPrefs);}catch(Exception){MessageBox.Show(this,"Calendar preferences could not be saved.","Tempo");}InvalidateWidgets();}
 void ManageCalendars(){var all=AllCalendars();using(var dialog=new StyledDialog(this,"Widget calendars (shared colors)",388,Math.Min(490,Math.Max(126,66+53*all.Count)))){var list=new FlowLayoutPanel{Bounds=new Rectangle(14,52,360,dialog.ClientSize.Height-66),FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,BackColor=panel};dialog.Controls.Add(list);foreach(var c in all.OrderBy(x=>x.Name)){var row=new Panel{Width=all.Count>8?340:360,Height=48,BackColor=card,Margin=new Padding(0,0,0,5)};var label=new Label{Text=c.Name+(c.Id.StartsWith("ics:")?" (link)":""),Left=9,Top=12,Width=170,Height=26,ForeColor=fg,AutoEllipsis=true};var sw=dialog.MakeButton("",182,9,34,30,CalendarColor(c.Id,Color.FromArgb(c.Argb)));var reset=dialog.MakeButton("Reset",222,9,58,30,line);var toggle=dialog.MakeToggle(CalendarVisible(c.Id),290,14);toggle.Click+=(a,b)=>{bool desired=!toggle.Checked;if(SetCalendarVisibility(c.Id,desired))toggle.Checked=desired;};sw.Click+=(a,b)=>{Color picked;if(PickColor(dialog,CalendarColor(c.Id,Color.FromArgb(c.Argb)),out picked)){if(SetCalendarColor(c.Id,picked)){sw.Tint=picked;sw.Invalidate();}}};reset.Click+=(a,b)=>{if(ResetCalendarColor(c.Id)){sw.Tint=CalendarColor(c.Id,Color.FromArgb(c.Argb));sw.Invalidate();}};row.Paint+=(a,b)=>{b.Graphics.SmoothingMode=SmoothingMode.AntiAlias;Fill(b.Graphics,row.ClientRectangle,card,10);};row.Controls.AddRange(new Control[]{label,sw,reset,toggle});label.BackColor=card;sw.BackColor=card;reset.BackColor=card;list.Controls.Add(row);}if(all.Count==0)list.Controls.Add(new Label{Text="No calendars yet. Connect iCloud or add a link.",AutoSize=true});dialog.ShowDialog(this);}}
 static bool Occurs(Entry e,DateTime d){return MonthGrid.Occurs(e,d);}
 void Details(Entry e){
  string time=e.AllDay?e.Start.ToString("MMM d, yyyy")+(e.End.Date>e.Start.Date.AddDays(1)?" - "+e.End.AddDays(-1).ToString("MMM d, yyyy"):"")+" (all day)":e.Start.ToString("MMM d, yyyy h:mm tt")+(e.End>e.Start?" - "+e.End.ToString("MMM d, yyyy h:mm tt"):"");
  var sections=new List<KeyValuePair<string,string>>();sections.Add(new KeyValuePair<string,string>("Date and time",time));if(!string.IsNullOrWhiteSpace(e.Location))sections.Add(new KeyValuePair<string,string>("Location",e.Location));if(!string.IsNullOrWhiteSpace(e.Notes))sections.Add(new KeyValuePair<string,string>("Notes",e.Notes));
  int titleHeight=Math.Max(32,TextRenderer.MeasureText(e.Title,heading,new Size(350,0),TextFormatFlags.WordBreak).Height+8);
  int bodyHeight=0;foreach(var section in sections)bodyHeight+=Math.Max(64,TextRenderer.MeasureText(section.Value,normal,new Size(318,0),TextFormatFlags.WordBreak).Height+38)+8;
  int available=Math.Min(420,bodyHeight);
  using(var dialog=new StyledDialog(this,"Event details",388,Math.Min(660,52+titleHeight+34+available+58))){
   var title=new Label{Text=e.Title,Left=14,Top=48,Width=360,Height=titleHeight,Font=heading,ForeColor=fg,BackColor=panel};dialog.Controls.Add(title);
   int y=48+titleHeight;var marker=new Panel{Bounds=new Rectangle(15,y+6,9,9),BackColor=e.Color};dialog.Controls.Add(marker);dialog.AddLabel(e.Calendar,30,y,344);y+=30;
   var body=new Panel{Bounds=new Rectangle(14,y,360,Math.Max(60,dialog.ClientSize.Height-y-56)),AutoScroll=true,BackColor=panel};dialog.Controls.Add(body);int pos=0;
   foreach(var section in sections){int height=Math.Max(64,TextRenderer.MeasureText(section.Value,normal,new Size(318,0),TextFormatFlags.WordBreak).Height+38);var row=new Panel{Bounds=new Rectangle(0,pos,bodyHeight>available?336:360,height),BackColor=card};row.Paint+=(a,b)=>{b.Graphics.SmoothingMode=SmoothingMode.AntiAlias;Fill(b.Graphics,row.ClientRectangle,card,12);};row.Controls.Add(new Label{Text=section.Key,Bounds=new Rectangle(12,8,row.Width-24,20),Font=small,ForeColor=dim,BackColor=card});row.Controls.Add(new Label{Text=section.Value,Bounds=new Rectangle(12,28,row.Width-24,height-32),Font=normal,ForeColor=fg,BackColor=card});body.Controls.Add(row);pos+=height+8;}
   var close=dialog.MakeButton("Close",258,dialog.ClientSize.Height-44,116,32,accent);close.Click+=(a,b)=>dialog.Close();dialog.Controls.Add(close);dialog.ShowDialog(this);
  }
 }
 void Account(){using(var dialog=new StyledDialog(this,"Connect iCloud",372,292)){var user=dialog.Input(16,80,340,false);var pass=dialog.Input(16,146,340,true);dialog.AddLabel("Apple Account email",16,54,340);dialog.AddLabel("App-specific password",16,120,340);dialog.AddLabel("Encrypted on this Windows account.",16,192,340);var ok=dialog.MakeButton("Connect",228,238,128,36,accent);ok.Click+=(a,b)=>{if(string.IsNullOrWhiteSpace(user.Text)||string.IsNullOrWhiteSpace(pass.Text)){dialog.AddLabel("Enter both fields.",16,216,200);return;}dialog.DialogResult=DialogResult.OK;};dialog.Controls.Add(ok);dialog.AcceptButton=ok;if(dialog.ShowDialog(this)==DialogResult.OK){try{CloudStore.Clear();ICloud.Save(user.Text.Trim(),pass.Text.Trim());generation++;synced.Clear();calendars.Clear();cloudPrefs=new CloudPreferences();lastSync=DateTime.MinValue;rangeStart=rangeEnd=requestFrom=requestTo=DateTime.MinValue;nextSync=DateTime.MinValue;InvalidateWidgets();Sync(true);}catch(Exception ex){MessageBox.Show(ex.Message,"Tempo");}}}}
 void DisconnectCloud(){try{ICloud.Disconnect();generation++;synced.Clear();calendars.Clear();cloudPrefs=new CloudPreferences();lastSync=DateTime.MinValue;CloudStore.Clear();syncStatus="iCloud not connected";rangeStart=rangeEnd=requestFrom=requestTo=DateTime.MinValue;InvalidateWidgets();}catch(Exception ex){MessageBox.Show(ex.Message,"Tempo");}}


 class AnimatedDialog:Form {
  readonly Tempo owner; Timer transition; bool closingAfterFade; DialogResult finalResult;
  protected AnimatedDialog(Tempo t){owner=t;AutoScaleMode=AutoScaleMode.None;}
  bool Animate{get{return owner.animations&&SystemInformation.IsMenuAnimationEnabled&&!SystemInformation.HighContrast;}}
  void StopTransition(){if(transition!=null){transition.Stop();transition.Dispose();transition=null;}}
  void Fade(double start,double end,int duration,Action done){StopTransition();var watch=System.Diagnostics.Stopwatch.StartNew();transition=new Timer{Interval=15};Opacity=start;transition.Tick+=(a,b)=>{double p=Math.Min(1,watch.Elapsed.TotalMilliseconds/duration);Opacity=start+(end-start)*(p*p*(3-2*p));if(p>=1){StopTransition();done();}};transition.Start();}
  protected int layoutDpi=96; Size logicalSize; bool layoutReady, applyingLayout; readonly List<Font> layoutFonts=new List<Font>();
  public void ScaleNew(Control c){if(layoutDpi!=96)ScaleControlTree(c,96,layoutDpi);}
  void CollectFonts(Control c,int from,int to,List<KeyValuePair<Control,Font>> fonts){
   var f=c.Font;float px=f.Unit==GraphicsUnit.Pixel?f.Size:f.SizeInPoints*96f/72f;
   var scaled=new Font(f.FontFamily,px*to/from,f.Style,GraphicsUnit.Pixel);layoutFonts.Add(scaled);fonts.Add(new KeyValuePair<Control,Font>(c,scaled));
   foreach(Control child in c.Controls)CollectFonts(child,from,to,fonts);
  }
  void ScaleControlTree(Control c,int from,int to){
   if(from==to)return;var fonts=new List<KeyValuePair<Control,Font>>();CollectFonts(c,from,to,fonts);
   c.SuspendLayout();try{float ratio=(float)to/from;c.Scale(new SizeF(ratio,ratio));foreach(var pair in fonts)pair.Key.Font=pair.Value;}finally{c.ResumeLayout(true);}
  }
  void ApplyLayout(int dpi,Rectangle area){
   if(applyingLayout)return;applyingLayout=true;try{
   if(!layoutReady){logicalSize=ClientSize;layoutReady=true;}
   int target=DpiSupport.DialogDpi(logicalSize,area,dpi);if(target!=layoutDpi){ScaleControlTree(this,layoutDpi,target);layoutDpi=target;}
   ClientSize=new Size(DpiSupport.Scale(logicalSize.Width,96,layoutDpi),DpiSupport.Scale(logicalSize.Height,96,layoutDpi));Invalidate();
   }finally{applyingLayout=false;}
  }
  public void PreparePopup(Rectangle area){ApplyLayout(owner.widgetDpi,area);}
  protected override void OnLoad(EventArgs e){
   if(!layoutReady){var parent=Owner??owner;var area=Screen.FromControl(parent).WorkingArea;ApplyLayout(DpiSupport.WindowDpi(parent.Handle),area);
    var b=parent.Bounds;Bounds=DpiSupport.Fit(new Rectangle(b.Left+(b.Width-Width)/2,b.Top+(b.Height-Height)/2,Width,Height),area);}
   base.OnLoad(e);if(Animate)Opacity=0;
  }
  protected override void WndProc(ref Message m){
   if(m.Msg==0x02e0&&layoutReady&&!applyingLayout&&m.LParam!=IntPtr.Zero){var suggested=DpiSupport.Suggested(m.LParam);var area=Screen.FromRectangle(suggested).WorkingArea;ApplyLayout((int)((long)m.WParam&0xffff),area);Bounds=DpiSupport.Fit(new Rectangle(suggested.Location,Size),area);m.Result=IntPtr.Zero;return;}base.WndProc(ref m);
  }
  protected override void OnShown(EventArgs e){base.OnShown(e);if(Animate)Fade(Opacity,1,120,()=>{});else Opacity=1;}
  protected override void OnFormClosing(FormClosingEventArgs e){base.OnFormClosing(e);if(e.Cancel)return;if(!(this is SettingsPopup)&&!closingAfterFade&&Animate&&e.CloseReason==CloseReason.UserClosing&&Opacity>0){e.Cancel=true;finalResult=DialogResult;DialogResult=DialogResult.None;Fade(Opacity,0,90,()=>{closingAfterFade=true;DialogResult=finalResult;Close();});}else StopTransition();}
  protected override void Dispose(bool disposing){if(disposing)StopTransition();base.Dispose(disposing);if(disposing){foreach(var f in layoutFonts)f.Dispose();layoutFonts.Clear();}}
 }
 class StyledButton:System.Windows.Forms.Button{
  readonly Tempo t; public Color Tint; public bool Toggle; bool checkedValue; double knob; Timer toggleTimer; bool hot; public bool Checked{get{return checkedValue;}set{if(checkedValue==value)return;checkedValue=value;if(!IsHandleCreated||!t.animations||!SystemInformation.IsMenuAnimationEnabled||SystemInformation.HighContrast){knob=value?1:0;Invalidate();return;}if(toggleTimer!=null){toggleTimer.Stop();toggleTimer.Dispose();}double from=knob,to=value?1:0;var watch=System.Diagnostics.Stopwatch.StartNew();toggleTimer=new Timer{Interval=15};toggleTimer.Tick+=(a,b)=>{double p=Math.Min(1,watch.Elapsed.TotalMilliseconds/140);knob=from+(to-from)*p*p*(3-2*p);Invalidate();if(p>=1){toggleTimer.Stop();toggleTimer.Dispose();toggleTimer=null;}};toggleTimer.Start();}} protected override void Dispose(bool disposing){if(disposing&&toggleTimer!=null){toggleTimer.Stop();toggleTimer.Dispose();toggleTimer=null;}base.Dispose(disposing);}
  public StyledButton(Tempo owner){t=owner;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);Cursor=Cursors.Hand;}
  protected override void OnMouseEnter(EventArgs e){hot=true;Invalidate();base.OnMouseEnter(e);}
  protected override void OnMouseLeave(EventArgs e){hot=false;Invalidate();base.OnMouseLeave(e);}
  protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;var c=Toggle?(Checked?t.accent:t.line):Tint;t.Fill(g,Rectangle.Inflate(ClientRectangle,-1,-1),hot?t.Mix(c,t.fg,.12):c,Height/2);if(Toggle){using(var b=new SolidBrush(Checked?Color.FromArgb(24,30,28):t.dim))g.FillEllipse(b,4+(int)Math.Round(knob*(Width-Height)),4,Height-8,Height-8);}else{Color text=Tint==t.accent?Color.FromArgb(24,30,28):t.fg;t.Txt(g,Text,Font,text,ClientRectangle,true);}if(Focused){using(var p=new Pen(t.accent))g.DrawEllipse(p,2,2,Width-5,Height-5);}}
 }
 class StyledDialog:AnimatedDialog{
  readonly Tempo t; readonly string title; 
  public StyledDialog(Tempo owner,string name,int w,int h):base(owner){t=owner;title=name;Text=name;ClientSize=new Size(w,h);FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.CenterParent;ShowInTaskbar=false;BackColor=t.panel;ForeColor=t.fg;Font=t.normal;DoubleBuffered=true;KeyPreview=true;var close=MakeButton("×",w-48,10,32,30,t.card);close.Click+=(a,b)=>Close();Controls.Add(close);}
  public StyledButton MakeButton(string text,int x,int y,int w,int h,Color tint){return new StyledButton(t){Text=text,Bounds=new Rectangle(x,y,w,h),Tint=tint,BackColor=t.panel,Font=t.normal};}
  public StyledButton MakeToggle(bool value,int x,int y){return new StyledButton(t){Bounds=new Rectangle(x,y,42,22),Toggle=true,Checked=value,BackColor=t.card,AccessibleName="Calendar visibility"};}
  public void AddLabel(string text,int x,int y,int w){var label=new Label{Text=text,Bounds=new Rectangle(x,y,w,24),ForeColor=t.fg,BackColor=t.panel,Font=t.normal};ScaleNew(label);Controls.Add(label);}
  public TextBox Input(int x,int y,int w,bool secret){var wrap=new Panel{Bounds=new Rectangle(x,y,w,36),BackColor=t.panel};wrap.Paint+=(a,b)=>{b.Graphics.SmoothingMode=SmoothingMode.AntiAlias;t.Fill(b.Graphics,wrap.ClientRectangle,t.card,10);};var box=new TextBox{Bounds=new Rectangle(10,8,w-20,22),BorderStyle=BorderStyle.None,BackColor=t.card,ForeColor=t.fg,Font=t.normal,UseSystemPasswordChar=secret};wrap.Controls.Add(box);Controls.Add(wrap);return box;}
  protected override void OnShown(EventArgs e){base.OnShown(e);}
  protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(t.panel);e.Graphics.ScaleTransform(layoutDpi/96f,layoutDpi/96f);t.Txt(e.Graphics,title,t.heading,t.fg,new Rectangle(16,9,DpiSupport.Scale(Width,layoutDpi,96)-72,32));}
  protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Escape)Close();base.OnKeyDown(e);}
  protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left&&e.Y<DpiSupport.Scale(45,96,layoutDpi)){ReleaseCapture();SendMessage(Handle,0xA1,new IntPtr(2),IntPtr.Zero);}}
 }
 bool PickColor(IWin32Window owner,Color initial,out Color result,string title="Calendar color"){Color chosen=initial;using(var dialog=new StyledDialog(this,title,356,394)){var palette=new[]{Color.FromArgb(155,180,125),Color.FromArgb(216,172,100),Color.FromArgb(183,123,96),Color.FromArgb(162,132,94),Color.FromArgb(76,194,255),Color.FromArgb(135,106,183),Color.FromArgb(255,50,105),Color.FromArgb(94,180,155),Color.FromArgb(255,204,0),Color.FromArgb(110,130,165),Color.FromArgb(239,239,220),Color.FromArgb(95,95,95)};var hex=dialog.Input(16,256,324,false);dialog.AddLabel("Color preview",16,304,160);var preview=dialog.MakeButton("",16,328,100,36,initial);Action<Color> select=c=>{chosen=c;hex.Text="#"+c.R.ToString("X2")+c.G.ToString("X2")+c.B.ToString("X2");preview.Tint=c;preview.Invalidate();};dialog.AddLabel("Preset colors",16,48,324);for(int i=0;i<palette.Length;i++){Color c=palette[i];var b=dialog.MakeButton("",16+i%6*54,76+i/6*42,46,34,c);b.Click+=(a,z)=>select(c);dialog.Controls.Add(b);}dialog.AddLabel("Custom RGB color",16,164,324);var sliders=new TrackBar[3];for(int i=0;i<3;i++){var bar=new TrackBar{Minimum=0,Maximum=255,TickStyle=TickStyle.None,AutoSize=false,Bounds=new Rectangle(34,188+i*18,302,18),BackColor=panel,Value=i==0?initial.R:i==1?initial.G:initial.B};sliders[i]=bar;dialog.Controls.Add(bar);dialog.Controls.Add(new Label{Text="RGB"[i].ToString(),Bounds=new Rectangle(16,188+i*18,18,18),BackColor=panel,ForeColor=fg});}foreach(var bar in sliders)bar.Scroll+=(a,b)=>select(Color.FromArgb(sliders[0].Value,sliders[1].Value,sliders[2].Value));select(initial);hex.TextChanged+=(a,b)=>{string value=hex.Text.Trim();int rgb;if(value.Length==7&&value[0]=='#'&&int.TryParse(value.Substring(1),System.Globalization.NumberStyles.HexNumber,null,out rgb)){chosen=Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255);preview.Tint=chosen;preview.Invalidate();foreach(var bar in sliders)bar.Value=bar==sliders[0]?chosen.R:bar==sliders[1]?chosen.G:chosen.B;}};var save=dialog.MakeButton("Apply",214,328,126,36,accent);save.Click+=(a,b)=>{int rgb;if(hex.Text.Length==7&&hex.Text[0]=='#'&&int.TryParse(hex.Text.Substring(1),System.Globalization.NumberStyles.HexNumber,null,out rgb))dialog.DialogResult=DialogResult.OK;};dialog.Controls.AddRange(new Control[]{preview,save});bool accepted=dialog.ShowDialog(owner)==DialogResult.OK;result=chosen;return accepted;}}
 void LayoutSettings(){
  using(var dialog=new StyledDialog(this,"Layout and density",388,252)){
   dialog.AddLabel("Month + agenda arrangement",16,48,356);
   var layout=new ComboBox{Bounds=new Rectangle(16,76,356,32),DropDownStyle=ComboBoxStyle.DropDownList,BackColor=card,ForeColor=fg,AccessibleName="Month and agenda arrangement"};
   layout.Items.AddRange(new object[]{"Stacked","Side-by-side","Automatic"});layout.SelectedItem=arrangement;
   dialog.AddLabel("Side-by-side uses stacked layout if space is limited.",16,110,356);
   dialog.AddLabel("Agenda density",16,140,356);
   var spacing=new ComboBox{Bounds=new Rectangle(16,167,356,32),DropDownStyle=ComboBoxStyle.DropDownList,BackColor=card,ForeColor=fg,AccessibleName="Agenda density"};
   spacing.Items.AddRange(new object[]{"Standard","Compact"});spacing.SelectedItem=density;
   var apply=dialog.MakeButton("Apply",248,210,124,32,accent);dialog.Controls.AddRange(new Control[]{layout,spacing,apply});dialog.AcceptButton=apply;apply.Click+=(a,b)=>{dialog.DialogResult=DialogResult.OK;};
   if(dialog.ShowDialog(this)==DialogResult.OK){arrangement=WidgetLayout.Arrangement(layout.SelectedItem as string);density=WidgetLayout.Density(spacing.SelectedItem as string);scroll=0;Change();SavePrefs();}
  }
 }
 internal void ShowSettings(){using(var p=new SettingsPopup(this)){var a=Screen.FromControl(this).WorkingArea;p.PreparePopup(a);var pt=PointToScreen(new Point(Width-p.Width,DpiSupport.Scale(44,96,widgetDpi)));p.Location=new Point(Math.Max(a.Left,Math.Min(pt.X,a.Right-p.Width)),Math.Max(a.Top,Math.Min(pt.Y,a.Bottom-p.Height)));p.ShowDialog(this);}}
 class SettingsPopup:AnimatedDialog{
  readonly Tempo t; readonly List<KeyValuePair<Rectangle,Action>> actions=new List<KeyValuePair<Rectangle,Action>>(); int tab; Point hover=new Point(-1,-1);
  public SettingsPopup(Tempo owner):base(owner){t=owner;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;ClientSize=new Size(328,488);DoubleBuffered=true;KeyPreview=true;BackColor=t.panel;TopMost=true;}
  protected override void OnShown(EventArgs e){base.OnShown(e);int corner=t.sharp?1:2;try{DwmSetWindowAttribute(Handle,33,ref corner,4);}catch{}}
  void Label(Graphics g,string text,int y){t.Txt(g,text,t.small,t.dim,new Rectangle(14,y,300,22));}
  void Pill(Graphics g,string text,Rectangle r,bool selected,Action a){t.Fill(g,r,selected?t.accent:r.Contains(hover)?t.line:t.card,r.Height/2);t.Txt(g,text,t.normal,selected?Color.FromArgb(22,26,24):t.fg,r,true);actions.Add(new KeyValuePair<Rectangle,Action>(r,a));}
  void Row(Graphics g,string title,int y,bool on,Action a){var r=new Rectangle(14,y,300,38);if(r.Contains(hover))t.Fill(g,r,t.card,10);t.Txt(g,title,t.normal,t.fg,new Rectangle(18,y,240,38));var sw=new Rectangle(270,y+9,40,20);t.Fill(g,sw,on?t.accent:t.line,10);using(var b=new SolidBrush(on?Color.FromArgb(22,26,24):t.dim))g.FillEllipse(b,on?sw.Right-16:sw.Left+4,sw.Top+4,12,12);actions.Add(new KeyValuePair<Rectangle,Action>(r,a));}
  void Options(Graphics g,string[] names,int y,string selected,Action<string> set){int w=300/names.Length;for(int i=0;i<names.Length;i++){string n=names[i];Pill(g,n,new Rectangle(14+i*w+2,y,w-4,34),selected==n,()=>{set(n);RefreshTheme();});}}
  void RefreshTheme(){t.Change();BackColor=t.panel;Invalidate();}
  protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(t.panel);g.ScaleTransform(layoutDpi/96f,layoutDpi/96f);g.SmoothingMode=SmoothingMode.AntiAlias;actions.Clear();t.Txt(g,"Settings",t.heading,t.fg,new Rectangle(14,8,250,32));Pill(g,"×",new Rectangle(280,9,34,30),false,()=>Close());Pill(g,"Appearance",new Rectangle(14,46,98,34),tab==0,()=>{tab=0;Invalidate();});Pill(g,"Widget",new Rectangle(116,46,98,34),tab==1,()=>{tab=1;Invalidate();});Pill(g,"Calendars",new Rectangle(218,46,96,34),tab==2,()=>{tab=2;Invalidate();});
   if(tab==0){Label(g,"Theme",90);Options(g,new[]{"System","Light","Dark"},114,t.theme,n=>t.theme=n);Label(g,"Palette",154);Options(g,new[]{"Classic","Earth"},178,t.earth?"Earth":"Classic",n=>t.earth=n=="Earth");Label(g,"Corners",218);Options(g,new[]{"Rounded","Sharper"},242,t.sharp?"Sharper":"Rounded",n=>t.sharp=n=="Sharper");Row(g,"Animations",294,t.animations,()=>{t.animations=!t.animations;RefreshTheme();});Pill(g,"Exterior decoration",new Rectangle(14,346,300,34),false,()=>{Close();t.BeginInvoke(new Action(t.DecorationSettings));});}
   else if(tab==1){Label(g,"Calendar view",90);Options(g,new[]{"Month + agenda","Month"},114,t.view,n=>{t.view=n;t.scroll=0;});Options(g,new[]{"Agenda","Week"},152,t.view,n=>{t.view=n;t.scroll=0;});Pill(g,"Layout and density",new Rectangle(14,194,300,34),false,()=>{Close();t.BeginInvoke(new Action(t.LayoutSettings));});Row(g,"Lock position and size",232,t.locked,()=>{t.locked=!t.locked;RefreshTheme();});Row(g,"Desktop mode",272,t.desktopMode,()=>{t.SetDesktopMode(!t.desktopMode);Invalidate();});Pill(g,"Hide widget",new Rectangle(14,314,146,34),false,()=>{Close();t.HideWidget();});Pill(g,"Exit Tempo",new Rectangle(168,314,146,34),false,()=>{Close();t.BeginInvoke(new Action(()=>Application.Exit()));});Label(g,t.desktopStatus,360);}
   else{Label(g,t.CalendarStatus(),90);Label(g,t.lastSync==DateTime.MinValue?"No successful iCloud sync yet":"iCloud: "+t.lastSync.ToString("MMM d, h:mm tt"),112);Pill(g,"Manage calendars ("+t.AllCalendars().Count+")",new Rectangle(14,138,300,34),false,()=>{Close();t.BeginInvoke(new Action(t.ManageCalendars));});Pill(g,"Sync now",new Rectangle(14,180,300,34),false,()=>{Close();t.Sync(true,true);});Label(g,"iCloud sync interval (minutes)",218);Options(g,new[]{"1","5","15","30"},242,t.cloudPrefs.Interval.ToString(),n=>{t.cloudPrefs.Interval=int.Parse(n);t.nextSync=DateTime.Now.AddMinutes(t.cloudPrefs.Interval);t.SaveCloudPreferences();});Pill(g,"Connect / change account",new Rectangle(14,284,300,34),false,()=>{Close();t.BeginInvoke(new Action(t.Account));});Pill(g,"Disconnect iCloud",new Rectangle(14,326,300,34),false,()=>{if(MessageBox.Show(this,"Disconnect iCloud and clear its local cache? Calendar subscriptions will remain.","Tempo",MessageBoxButtons.YesNo)==DialogResult.Yes)t.DisconnectCloud();Invalidate();});Pill(g,"Calendar subscriptions",new Rectangle(14,368,300,34),false,()=>{Close();t.BeginInvoke(new Action(t.ManageSubscriptions));});}
   Pill(g,"Check for updates",new Rectangle(14,410,300,34),false,()=>{Close();t.BeginInvoke(new Action(async ()=>await GitHubUpdater.CheckAsync(t)));});t.Txt(g,AppVersion.SettingsLabel,t.small,t.dim,new Rectangle(14,450,300,26),true);
  }
  protected override void OnMouseMove(MouseEventArgs e){hover=DpiSupport.Logical(e.Location,layoutDpi);Invalidate();base.OnMouseMove(e);}
  protected override void OnMouseLeave(EventArgs e){hover=new Point(-1,-1);Invalidate();base.OnMouseLeave(e);}
  protected override void OnMouseUp(MouseEventArgs e){if(e.Button==MouseButtons.Left){foreach(var a in actions){if(a.Key.Contains(DpiSupport.Logical(e.Location,layoutDpi))){a.Value();break;}}}base.OnMouseUp(e);}
  protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Escape)Close();base.OnKeyDown(e);}
 }

 void BeginInvokeIfReady(ContextMenuStrip old){if(IsHandleCreated)BeginInvoke(new Action(()=>old.Dispose()));else old.Dispose();}
 void Today(){selected=month=DateTime.Today;scroll=0;Invalidate();Sync();}
 List<Entry> Events(DateTime from,DateTime to){if(ICloud.Configured||subscriptions.Count>0||subscriptionsUnavailable){var result=new List<Entry>();foreach(var e in synced.Where(e=>CalendarVisible(e.CalendarId)&&e.Start<to.Date.AddDays(1)&&(e.End>e.Start?e.End>from.Date:e.Start>=from.Date))){var copy=CloudEvent.FromEntry(e).ToEntry();copy.Color=CalendarColor(e.CalendarId,e.Color);result.Add(copy);}foreach(var feed in subscriptions.Where(f=>CalendarVisible(f.Id)&&f.Snapshot!=null)){foreach(var e in feed.Snapshot.Events.Where(e=>e.Start<to.Date.AddDays(1)&&(e.End>e.Start?e.End>from.Date:e.Start>=from.Date))){var copy=e.ToEntry();copy.Calendar=feed.Name;copy.Color=Color.FromArgb(feed.Argb);result.Add(copy);}}return result.OrderBy(e=>e.Start).ToList();}var list=new List<Entry>();for(var d=from.Date;d<=to.Date;d=d.AddDays(1)){if(d.DayOfWeek>=DayOfWeek.Monday&&d.DayOfWeek<=DayOfWeek.Thursday)list.Add(new Entry(d.AddHours(8.5),"Office","Work",earth?Color.FromArgb(193,155,87):accent));if(d.Day%3==0)list.Add(new Entry(d.AddHours(12),"Lunch","Personal",Color.FromArgb(183,123,96)));if(d.Day%2==0)list.Add(new Entry(d.AddHours(18.5),"Dinner","Home",Color.FromArgb(168,186,146)));}return list;}
 void Fill(Graphics g,Rectangle r,Color c,int radius){if(r.Width<=0||r.Height<=0)return;int d=Math.Max(1,Math.Min(radius*2,Math.Min(r.Width,r.Height)));using(var p=new GraphicsPath()){p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();using(var b=new SolidBrush(c))g.FillPath(b,p);}}
 void Txt(Graphics g,string text,Font f,Color c,Rectangle r,bool center=false){if(r.Width<=0||r.Height<=0)return;using(var transform=g.Transform){if(!transform.IsIdentity){using(var brush=new SolidBrush(c))using(var fmt=new StringFormat(StringFormatFlags.NoWrap)){fmt.Alignment=center?StringAlignment.Center:StringAlignment.Near;fmt.LineAlignment=StringAlignment.Center;fmt.Trimming=StringTrimming.EllipsisCharacter;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;g.DrawString(text,f,brush,r,fmt);}return;}}TextRenderer.DrawText(g,text,f,r,c,TextFormatFlags.PreserveGraphicsClipping|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|(center?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left));}
 void Hit(Rectangle r,Action a){hits.Add(new KeyValuePair<Rectangle,Action>(r,a));}
 void Button(Graphics g,string text,Rectangle r,Action a){Fill(g,r,card,sharp?4:9);Txt(g,text,normal,fg,r,true);Hit(r,a);}
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;hits.Clear();int w=DpiSupport.Scale(ClientSize.Width,widgetDpi,96),h=DpiSupport.Scale(ClientSize.Height,widgetDpi,96);g.Clear(panel);g.ScaleTransform(widgetDpi/96f,widgetDpi/96f);
  Txt(g,Profile.Name,heading,fg,new Rectangle(15,8,w-135,35));if(w>=135){Button(g,"Today",new Rectangle(w-113,10,65,29),Today);Button(g,"...",new Rectangle(w-42,10,29,29),()=>ShowSettings());}
  var layout=WidgetLayout.Calculate(view,arrangement,w,h);
  if(layout.Month.Width>=180&&layout.Month.Height>=125){if(view=="Month")DrawDetailedMonth(g,layout.Month);else DrawMonth(g,layout.Month);}
  var a=layout.Agenda;
  if(a.Width>=180&&a.Height>=28){
   int y=a.Y;DateTime from=selected,to=selected.AddDays(6);var previous=g.Save();g.SetClip(a);
   if(view=="Week"){
    from=selected.AddDays(-(int)selected.DayOfWeek);to=from.AddDays(6);
    Txt(g,from.ToString("MMM d")+" - "+to.ToString("MMM d"),heading,fg,new Rectangle(a.X+3,y,a.Width-98,30));
    if(a.Height>=37){Button(g,"<",new Rectangle(a.Right-73,y,29,28),()=>{selected=selected.AddDays(-7);scroll=0;Invalidate();Sync();});Button(g,">",new Rectangle(a.Right-39,y,29,28),()=>{selected=selected.AddDays(7);scroll=0;Invalidate();Sync();});}y+=37;
   }else if(view=="Agenda"){
    Txt(g,selected.ToString("ddd, MMM d"),big,fg,new Rectangle(a.X+2,y,a.Width-98,42));
    if(a.Height>=49){Button(g,"<",new Rectangle(a.Right-73,y+7,29,28),()=>{selected=selected.AddDays(-1);scroll=0;Invalidate();Sync();});Button(g,">",new Rectangle(a.Right-39,y+7,29,28),()=>{selected=selected.AddDays(1);scroll=0;Invalidate();Sync();});}y+=49;
   }else{
    Txt(g,"Upcoming",heading,fg,new Rectangle(a.X+3,y,a.Width/2,24));Txt(g,selected.ToString("MMM d"),small,dim,new Rectangle(a.X+a.Width/2,y,a.Width/2-4,24));y+=28;
   }
   if(a.Bottom>y)DrawAgenda(g,from,to,new Rectangle(a.X,y,a.Width,a.Bottom-y));
   g.Restore(previous);
  }
  using(var b=new SolidBrush(panel))g.FillRectangle(b,0,h-29,w,29);using(var pen=new Pen(line))g.DrawLine(pen,12,h-28,w-12,h-28);Txt(g,CalendarStatus(),small,dim,new Rectangle(15,h-26,w-30,23));
 }
 void DrawMonth(Graphics g,Rectangle area){
  var state=g.Save();g.SetClip(area);int y=area.Y,left=area.X+8,cw=(area.Width-16)/7,ch=(area.Height-65)/6;
  Fill(g,area,card,sharp?5:14);Txt(g,month.ToString("MMMM yyyy"),heading,fg,new Rectangle(area.X+10,y+6,area.Width-106,33));
  Button(g,"<",new Rectangle(area.Right-73,y+8,29,28),()=>{month=month.AddMonths(-1);selected=new DateTime(month.Year,month.Month,1);scroll=0;Invalidate();Sync();});
  Button(g,">",new Rectangle(area.Right-39,y+8,29,28),()=>{month=month.AddMonths(1);selected=new DateTime(month.Year,month.Month,1);scroll=0;Invalidate();Sync();});
  var first=new DateTime(month.Year,month.Month,1);var start=first.AddDays(-(int)first.DayOfWeek);var events=Events(start,start.AddDays(41));string[] days={"S","M","T","W","T","F","S"};
  for(int i=0;i<7;i++)Txt(g,days[i],small,dim,new Rectangle(left+i*cw,y+40,cw,19),true);
  for(int i=0;i<42;i++){DateTime d=start.AddDays(i);var r=new Rectangle(left+(i%7)*cw,y+61+(i/7)*ch,cw-2,ch-1);if(d==selected)Fill(g,r,accent,sharp?4:8);else if(d==DateTime.Today)Fill(g,r,line,8);Txt(g,d.Day.ToString(),small,d==selected?Color.FromArgb(24,30,28):d.Month==month.Month?fg:Mix(panel,dim,.55),new Rectangle(r.X,r.Y,r.Width,Math.Max(1,r.Height-5)),true);var ev=events.Where(a=>Occurs(a,d)).Take(3).ToList();for(int j=0;j<ev.Count;j++)using(var b=new SolidBrush(ev[j].Color))g.FillEllipse(b,r.X+r.Width/2-ev.Count*3+j*6,r.Bottom-5,4,4);DateTime date=d;Hit(r,()=>{selected=date;month=date;scroll=0;Invalidate();Sync();});}
  g.Restore(state);
 }
 // Standalone Month uses the existing per-widget, read-only event snapshot.
 // Event and overflow hits are registered before the enclosing day hit.
 void ChooseMonthDay(DateTime date){selected=month=date;scroll=0;Invalidate();Sync();}
 void DrawDetailedMonth(Graphics g,Rectangle area){
  var state=g.Save();g.SetClip(area);
  Fill(g,area,card,sharp?5:14);
  Txt(g,month.ToString("MMMM yyyy"),heading,fg,new Rectangle(area.X+10,area.Y+6,area.Width-106,33));
  Button(g,"<",new Rectangle(area.Right-73,area.Y+8,29,28),()=>ChooseMonthDay(new DateTime(month.Year,month.Month,1).AddMonths(-1)));
  Button(g,">",new Rectangle(area.Right-39,area.Y+8,29,28),()=>ChooseMonthDay(new DateTime(month.Year,month.Month,1).AddMonths(1)));
  var grid=new MonthGrid(area,month);var events=Events(grid.Start,grid.Start.AddDays(41));
  string[] names=System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.AbbreviatedDayNames;
  for(int i=0;i<7;i++){var cell=grid.Cell(i);Txt(g,grid.Detailed?names[i]:names[i].Substring(0,1),small,dim,new Rectangle(cell.X,area.Y+40,cell.Width,19),true);}
  for(int i=0;i<42;i++){
   DateTime date=grid.Start.AddDays(i);Rectangle cell=grid.Cell(i);
   var day=MonthGrid.ForDay(events,date);
   if(grid.Detailed){
    Color baseColor=date==selected?Mix(card,accent,.27):date==DateTime.Today?line:Mix(card,panel,.48);
    Fill(g,cell,baseColor,sharp?3:5);
    if(date==selected||date==DateTime.Today)using(var p=new Pen(accent))g.DrawRectangle(p,cell.X,cell.Y,cell.Width-1,cell.Height-1);
    Txt(g,date.Day.ToString(),small,date.Month==month.Month||date==selected?fg:Mix(baseColor,fg,.64),new Rectangle(cell.X+4,cell.Y+1,cell.Width/2-4,17));
    int slots=MonthGrid.Capacity(cell),visible=MonthGrid.VisibleCount(slots,day.Count);
    for(int j=0;j<visible;j++){
     var detail=day[j];var row=MonthGrid.Row(cell,j);
     Fill(g,row,Mix(baseColor,detail.Color,.20),sharp?2:4);
     Fill(g,new Rectangle(row.X+2,row.Y+2,3,row.Height-4),detail.Color,1);
     Txt(g,MonthGrid.RowLabel(detail,date),small,fg,new Rectangle(row.X+8,row.Y,row.Width-10,row.Height));
     Hit(row,()=>{ChooseMonthDay(date);Details(detail);});
    }
    if(visible<day.Count){
     var more=MonthGrid.Overflow(cell,day.Count);
     string label="+"+(day.Count-visible)+(slots>1?" more":"");
     Txt(g,label,small,dim,new Rectangle(more.X+2,more.Y,more.Width-4,more.Height),slots==1);
     Hit(more,()=>{ChooseMonthDay(date);DayAppointments(date,day);});
    }
   }else{
    if(date==selected)Fill(g,cell,accent,sharp?4:8);else if(date==DateTime.Today)Fill(g,cell,line,8);
    Txt(g,date.Day.ToString(),small,date==selected?Color.FromArgb(24,30,28):date.Month==month.Month?fg:Mix(panel,dim,.55),new Rectangle(cell.X,cell.Y,cell.Width,Math.Max(1,cell.Height-7)),true);
    int count=Math.Min(3,day.Count);
    for(int j=0;j<count;j++)using(var b=new SolidBrush(day[j].Color))g.FillEllipse(b,cell.X+cell.Width/2-count*3+j*6,cell.Bottom-6,4,4);
   }
   Hit(cell,()=>{ChooseMonthDay(date);if(day.Count>0)DayAppointments(date,day);});
  }
  g.Restore(state);
 }
 void DayAppointments(DateTime date,List<Entry> events){
  // A native scrollable list gives every event a reachable keyboard and
  // pointer target, even when the calendar can only display colored dots.
  Entry chosen=null;
  using(var dialog=new StyledDialog(this,date.ToString("ddd, MMM d, yyyy"),388,332)){
   dialog.AddLabel(events.Count+(events.Count==1?" appointment":" appointments"),16,47,356);
   var list=new ListBox{Bounds=new Rectangle(16,76,356,196),Font=normal,ForeColor=fg,BackColor=card,BorderStyle=BorderStyle.FixedSingle,IntegralHeight=false,HorizontalScrollbar=true,AccessibleName="Appointments for "+date.ToShortDateString()};
   foreach(var ev in events){
    string label=MonthGrid.TimeLabel(ev,date)+"  |  "+MonthGrid.Title(ev)+"  |  "+(ev.Calendar??"");
    label=label.Replace("\r"," ").Replace("\n"," ");
    list.Items.Add(label);
   }
   Action sizeList=()=>{int width=0;foreach(string label in list.Items)width=Math.Max(width,TextRenderer.MeasureText(label,list.Font).Width+12);list.HorizontalExtent=width;};
   list.FontChanged+=(a,b)=>sizeList();sizeList();
   var open=dialog.MakeButton("Open details",228,284,144,32,accent);open.Enabled=events.Count>0;
   Action show=()=>{if(list.SelectedIndex<0)return;chosen=events[list.SelectedIndex];dialog.DialogResult=DialogResult.OK;};
   open.Click+=(a,b)=>show();list.DoubleClick+=(a,b)=>show();dialog.AcceptButton=open;
   dialog.Controls.AddRange(new Control[]{list,open});if(events.Count>0)list.SelectedIndex=0;
   dialog.ShowDialog(this);
  }
  if(chosen!=null)Details(chosen);
 }
 void DrawAgenda(Graphics g,DateTime start,DateTime end,Rectangle area){
  int row=WidgetLayout.EventRow(density),dayHeight=WidgetLayout.DayRow(density),cardHeight=row-4;var events=Events(start,end);int total=0;for(var day=start.Date;day<=end.Date;day=day.AddDays(1))total+=dayHeight+events.Count(a=>Occurs(a,day))*row;scroll=Math.Max(0,Math.Min(scroll,Math.Max(0,total-area.Height)));
  var state=g.Save();g.SetClip(area);int y=area.Top-scroll;
  for(DateTime d=start.Date;d<=end.Date;d=d.AddDays(1)){
   Txt(g,d.ToString("dddd, MMM d"),small,dim,new Rectangle(area.X+4,y,area.Width-8,dayHeight));y+=dayHeight;
   foreach(var ev in events.Where(a=>Occurs(a,d))){
    var r=new Rectangle(area.X+1,y,area.Width-2,cardHeight);Fill(g,r,card,sharp?4:8);Fill(g,new Rectangle(area.X+7,y+5,4,cardHeight-10),ev.Color,2);
    int timeWidth=Math.Min(81,area.Width/3);int textWidth=Math.Max(1,area.Width-21-timeWidth-6);int titleHeight=density=="Compact"?16:20;
    Txt(g,ev.Title,density=="Compact"?small:normal,fg,new Rectangle(area.X+17,y+1,textWidth,titleHeight));
    Txt(g,ev.Calendar,small,dim,new Rectangle(area.X+17,y+1+titleHeight,textWidth,Math.Max(1,cardHeight-titleHeight-2)));
    Txt(g,ev.AllDay?"All day":ev.Start.Date<d?"Continues":ev.Start.ToString("h:mm tt"),small,fg,new Rectangle(area.Right-timeWidth-5,y,timeWidth,cardHeight),true);
    var clickable=WidgetLayout.ClipHit(r,area);if(clickable.Width>0&&clickable.Height>0){var detail=ev;Hit(clickable,()=>Details(detail));}y+=row;
   }
  }g.Restore(state);
 }
 protected override void OnMouseWheel(MouseEventArgs e){base.OnMouseWheel(e);scroll=Math.Max(0,scroll-e.Delta/120*70);Invalidate();}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;foreach(var hit in hits.ToArray()){if(hit.Key.Contains(DpiSupport.Logical(e.Location,widgetDpi))){hit.Value();return;}}if(!locked&&e.Y<DpiSupport.Scale(48,96,widgetDpi)){ReleaseCapture();SendMessage(Handle,0xA1,new IntPtr(2),IntPtr.Zero);}}
 protected override void WndProc(ref Message m){
 if(m.Msg==0x02e0&&ready&&m.LParam!=IntPtr.Zero){
  bool wasChanging=changingDisplay;changingDisplay=true;try{var suggested=DpiSupport.Suggested(m.LParam);MinimumSize=Size.Empty;widgetDpi=DpiSupport.Valid((int)((long)m.WParam&0xffff));if(WindowState==FormWindowState.Normal)Bounds=movingWidget?suggested:DpiSupport.Fit(suggested,Screen.FromRectangle(suggested).WorkingArea);UpdateWidgetDpi(widgetDpi);}finally{changingDisplay=wasChanging;}CaptureWidgetBounds();QueueSave();m.Result=IntPtr.Zero;return;
 }
 if(m.Msg==0x0231)movingWidget=true;
 base.WndProc(ref m);
 if(m.Msg==0x0232){movingWidget=false;if(ready&&WindowState==FormWindowState.Normal){Bounds=DpiSupport.Fit(Bounds,Screen.FromRectangle(Bounds).WorkingArea);CaptureWidgetBounds();QueueSave();}}
 if(m.Msg==0x84&&!locked&&m.Result==new IntPtr(1)){var p=PointToClient(new Point(unchecked((short)(long)m.LParam),unchecked((short)((long)m.LParam>>16))));int edge=DpiSupport.Scale(6,96,widgetDpi);int x=p.X<edge?-1:p.X>=ClientSize.Width-edge?1:0,y=p.Y<edge?-1:p.Y>=ClientSize.Height-edge?1:0;int hit=y<0?(x<0?13:x>0?14:12):y>0?(x<0?16:x>0?17:15):x<0?10:x>0?11:1;m.Result=new IntPtr(hit);}}
 protected override void OnFormClosed(FormClosedEventArgs e){botanicalClosing=true;StopDecoration();botanicalTimer.Dispose();desktopTimer.Stop();desktopTimer.Dispose();CaptureWidgetBounds();if(!removed)SavePrefs();saveTimer.Dispose();clock.Dispose();menu.Dispose();normal.Dispose();small.Dispose();heading.Dispose();big.Dispose();base.OnFormClosed(e);}
}

