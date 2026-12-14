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
[assembly: AssemblyVersion("0.1.1.0")]
[assembly: AssemblyFileVersion("0.1.1.0")]
[assembly: AssemblyProduct("Tempo")]

static class Program {
 [STAThread] static void Main(){ bool first; using(var mutex=new System.Threading.Mutex(true,"Local\\Tempo-Desktop",out first)){if(!first)return; Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.Run(new Tempo());} }
}
class Entry { public DateTime Start; public string Title, Calendar; public Color Color; public Entry(DateTime t,string n,string c,Color color){Start=t;Title=n;Calendar=c;Color=color;} }
class Tempo : Form {
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int a,ref int v,int s);
 [DllImport("user32.dll")] static extern bool ReleaseCapture();
 [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int cx,int cy,uint flags);
 readonly string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Tempo","settings.txt");
 readonly Dictionary<string,string> prefs=new Dictionary<string,string>();
 readonly List<KeyValuePair<Rectangle,Action>> hits=new List<KeyValuePair<Rectangle,Action>>();
 readonly NotifyIcon tray; readonly Timer saveTimer=new Timer(), clock=new Timer();
 DateTime selected=DateTime.Today, month=DateTime.Today, lastDay=DateTime.Today;
 string view="Month + agenda", theme="System"; bool earth, glass=true, sharp, locked, ready; int scroll; double opacity=1;
 Color panel,fg,dim,card,line,accent; Font normal,small,heading,big; ContextMenuStrip menu; bool light;
 public Tempo(){
  Text="Tempo"; FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; StartPosition=FormStartPosition.Manual; MinimumSize=new Size(320,420); DoubleBuffered=true; SetStyle(ControlStyles.ResizeRedraw,true);
  LoadPrefs(); view=Get("view","Month + agenda"); theme=Get("theme","System"); earth=Get("earth","0")=="1"; glass=Get("glass","1")=="1"; sharp=Get("sharp","0")=="1"; locked=Get("locked","0")=="1"; opacity=Math.Max(.7,Math.Min(1,Num("opacity",100)/100.0));
  var area=Screen.PrimaryScreen.WorkingArea; Bounds=new Rectangle(Num("x",area.Right-380),Num("y",area.Top+30),Math.Max(320,Math.Min(1600,Num("w",360))),Math.Max(420,Math.Min(1600,Num("h",560)))); if(!Screen.AllScreens.Any(s=>Rectangle.Intersect(s.WorkingArea,Bounds).Width>=100 && Rectangle.Intersect(s.WorkingArea,Bounds).Height>=60)) Location=new Point(area.Left+30,area.Top+30);
  normal=MakeFont(10,FontStyle.Regular);small=MakeFont(8.5f,FontStyle.Regular);heading=MakeFont(12,FontStyle.Bold);big=MakeFont(23,FontStyle.Bold);
  ApplyTheme(); Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
  tray=new NotifyIcon{Icon=Icon,Text="Tempo 0.1.1 (preview)",Visible=true}; tray.DoubleClick+=(s,e)=>{Show();Activate();};
  BuildMenu(); saveTimer.Interval=400; saveTimer.Tick+=(s,e)=>{saveTimer.Stop();SavePrefs();}; clock.Interval=30000;clock.Tick+=(s,e)=>{if(lastDay!=DateTime.Today){lastDay=DateTime.Today;Invalidate();} if(theme=="System"&&light!=SystemLight()){ApplyTheme();Invalidate();}};clock.Start(); ready=true;
 }
 Font MakeFont(float size,FontStyle style){return new Font("Segoe UI Variable Text",size,style);}
 string Get(string key,string fallback){string v;return prefs.TryGetValue(key,out v)?v:fallback;}
 int Num(string key,int fallback){int v;return int.TryParse(Get(key,""),out v)?v:fallback;}
 void LoadPrefs(){try{foreach(var l in File.ReadAllLines(path)){int i=l.IndexOf('=');if(i>0)prefs[l.Substring(0,i)]=l.Substring(i+1);}}catch{}}
 void SavePrefs(){try{Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllLines(path,new[]{"x="+Left,"y="+Top,"w="+Width,"h="+Height,"view="+view,"theme="+theme,"earth="+(earth?1:0),"glass="+(glass?1:0),"sharp="+(sharp?1:0),"locked="+(locked?1:0),"opacity="+(int)Math.Round(opacity*100)});}catch(Exception ex){tray.ShowBalloonTip(3000,"Tempo","Settings could not be saved: "+ex.Message,ToolTipIcon.Warning);}}
 bool SystemLight(){try{using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))return k!=null&&Convert.ToInt32(k.GetValue("AppsUseLightTheme",0))==1;}catch{return false;}}
 Color Mix(Color a,Color b,double t){return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));}
 void ApplyTheme(){light=theme=="Light"||(theme=="System"&&SystemLight());panel=light?Color.FromArgb(243,243,245):Color.FromArgb(32,32,34);if(earth)panel=light?Color.FromArgb(241,239,229):Color.FromArgb(37,41,35);fg=light?Color.FromArgb(23,23,27):Color.FromArgb(244,244,247);dim=Mix(panel,fg,.66);card=Mix(panel,fg,.07);line=Mix(panel,fg,.13);accent=earth?Color.FromArgb(155,180,125):Color.FromArgb(76,194,255);BackColor=panel;Opacity=glass?Math.Min(opacity,.94):opacity;if(IsHandleCreated){int corner=sharp?3:2;int dark=light?0:1;try{DwmSetWindowAttribute(Handle,33,ref corner,4);DwmSetWindowAttribute(Handle,20,ref dark,4);}catch{}}}
 protected override void OnShown(EventArgs e){base.OnShown(e);ApplyTheme();SetWindowPos(Handle,new IntPtr(1),0,0,0,0,0x0013);}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x80;return p;}}
 protected override void OnMove(EventArgs e){base.OnMove(e);QueueSave();} protected override void OnResize(EventArgs e){base.OnResize(e);QueueSave();}
 void QueueSave(){if(!ready)return;saveTimer.Stop();saveTimer.Start();}
 void Change(){ApplyTheme();BuildMenu();QueueSave();Invalidate();}
 void BuildMenu(){var old=menu;menu=new ContextMenuStrip();menu.Items.Add("Show Tempo",null,(s,e)=>{Show();Activate();});var v=new ToolStripMenuItem("View");foreach(string item in new[]{"Month + agenda","Month","Agenda","Week"}){string value=item;v.DropDownItems.Add(new ToolStripMenuItem(value,null,(s,e)=>{view=value;scroll=0;Change();}){Checked=view==value});}menu.Items.Add(v);var t=new ToolStripMenuItem("Theme");foreach(string item in new[]{"System","Light","Dark"}){string value=item;t.DropDownItems.Add(new ToolStripMenuItem(value,null,(s,e)=>{theme=value;Change();}){Checked=theme==value});}menu.Items.Add(t);menu.Items.Add(new ToolStripMenuItem("Earth-tone palette",null,(s,e)=>{earth=!earth;Change();}){Checked=earth});menu.Items.Add(new ToolStripMenuItem("See-through (preview)",null,(s,e)=>{glass=!glass;Change();}){Checked=glass});menu.Items.Add(new ToolStripMenuItem("Sharper corners",null,(s,e)=>{sharp=!sharp;Change();}){Checked=sharp});menu.Items.Add(new ToolStripMenuItem("Lock position and size",null,(s,e)=>{locked=!locked;Change();}){Checked=locked});var o=new ToolStripMenuItem("Opacity");foreach(int n in new[]{70,80,90,100}){int value=n;o.DropDownItems.Add(new ToolStripMenuItem(value+"%",null,(s,e)=>{opacity=value/100.0;Change();}){Checked=Math.Abs(opacity-value/100.0)<.01});}menu.Items.Add(o);menu.Items.Add("Today",null,(s,e)=>Today());menu.Items.Add("Send behind windows",null,(s,e)=>SetWindowPos(Handle,new IntPtr(1),0,0,0,0,0x0013));menu.Items.Add("Hide widget",null,(s,e)=>Hide());menu.Items.Add(new ToolStripSeparator());menu.Items.Add(new ToolStripMenuItem("iCloud: not connected (sample data)"){Enabled=false});menu.Items.Add(new ToolStripMenuItem("Version 0.1.1 preview"){Enabled=false});menu.Items.Add("Exit",null,(s,e)=>Close());tray.ContextMenuStrip=menu;ContextMenuStrip=menu;if(old!=null){BeginInvokeIfReady(old);}}

 void ShowSettings(){using(var p=new SettingsPopup(this)){var a=Screen.FromControl(this).WorkingArea;var pt=PointToScreen(new Point(Width-p.Width,44));p.Location=new Point(Math.Max(a.Left,Math.Min(pt.X,a.Right-p.Width)),Math.Max(a.Top,Math.Min(pt.Y,a.Bottom-p.Height)));p.ShowDialog(this);}}
 class SettingsPopup:Form{
  readonly Tempo t; readonly List<KeyValuePair<Rectangle,Action>> actions=new List<KeyValuePair<Rectangle,Action>>(); int tab; Point hover=new Point(-1,-1);
  public SettingsPopup(Tempo owner){t=owner;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;ClientSize=new Size(328,460);DoubleBuffered=true;KeyPreview=true;BackColor=t.panel;TopMost=true;}
  protected override void OnShown(EventArgs e){base.OnShown(e);int corner=t.sharp?1:2;try{DwmSetWindowAttribute(Handle,33,ref corner,4);}catch{}}
  void Label(Graphics g,string text,int y){t.Txt(g,text,t.small,t.dim,new Rectangle(14,y,300,22));}
  void Pill(Graphics g,string text,Rectangle r,bool selected,Action a){t.Fill(g,r,selected?t.accent:r.Contains(hover)?t.line:t.card,r.Height/2);t.Txt(g,text,t.normal,selected?Color.FromArgb(22,26,24):t.fg,r,true);actions.Add(new KeyValuePair<Rectangle,Action>(r,a));}
  void Row(Graphics g,string title,int y,bool on,Action a){var r=new Rectangle(14,y,300,38);if(r.Contains(hover))t.Fill(g,r,t.card,10);t.Txt(g,title,t.normal,t.fg,new Rectangle(18,y,240,38));var sw=new Rectangle(270,y+9,40,20);t.Fill(g,sw,on?t.accent:t.line,10);using(var b=new SolidBrush(on?Color.FromArgb(22,26,24):t.dim))g.FillEllipse(b,on?sw.Right-16:sw.Left+4,sw.Top+4,12,12);actions.Add(new KeyValuePair<Rectangle,Action>(r,a));}
  void Options(Graphics g,string[] names,int y,string selected,Action<string> set){int w=300/names.Length;for(int i=0;i<names.Length;i++){string n=names[i];Pill(g,n,new Rectangle(14+i*w+2,y,w-4,34),selected==n,()=>{set(n);RefreshTheme();});}}
  void RefreshTheme(){t.Change();BackColor=t.panel;Invalidate();}
  protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(t.panel);g.SmoothingMode=SmoothingMode.AntiAlias;actions.Clear();t.Txt(g,"Settings",t.heading,t.fg,new Rectangle(14,8,250,32));Pill(g,"×",new Rectangle(280,9,34,30),false,()=>Close());Pill(g,"Appearance",new Rectangle(14,46,148,34),tab==0,()=>{tab=0;Invalidate();});Pill(g,"Widget",new Rectangle(166,46,148,34),tab==1,()=>{tab=1;Invalidate();});
   if(tab==0){Label(g,"Theme",90);Options(g,new[]{"System","Light","Dark"},114,t.theme,n=>t.theme=n);Label(g,"Palette",154);Options(g,new[]{"Classic","Earth"},178,t.earth?"Earth":"Classic",n=>t.earth=n=="Earth");Label(g,"Look",218);Options(g,new[]{"See-through","Solid"},242,t.glass?"See-through":"Solid",n=>t.glass=n=="See-through");Label(g,"Corners",282);Options(g,new[]{"Rounded","Sharper"},306,t.sharp?"Sharper":"Rounded",n=>t.sharp=n=="Sharper");Label(g,"Opacity",346);Options(g,new[]{"70%","80%","90%","100%"},370,((int)Math.Round(t.opacity*100))+"%",n=>t.opacity=int.Parse(n.TrimEnd('%'))/100.0);}
   else{Label(g,"Calendar view",90);Options(g,new[]{"Month + agenda","Month"},114,t.view,n=>{t.view=n;t.scroll=0;});Options(g,new[]{"Agenda","Week"},152,t.view,n=>{t.view=n;t.scroll=0;});Row(g,"Lock position and size",200,t.locked,()=>{t.locked=!t.locked;RefreshTheme();});Pill(g,"Send behind windows",new Rectangle(14,252,300,34),false,()=>{Close();SetWindowPos(t.Handle,new IntPtr(1),0,0,0,0,0x0013);});Pill(g,"Hide widget",new Rectangle(14,294,300,34),false,()=>{Close();t.Hide();});Pill(g,"Exit Tempo",new Rectangle(14,336,300,34),false,()=>{Close();t.BeginInvoke(new Action(()=>t.Close()));});}
   t.Txt(g,"Version 0.1.1  |  iCloud not connected",t.small,t.dim,new Rectangle(14,422,300,26),true);
  }
  protected override void OnMouseMove(MouseEventArgs e){hover=e.Location;Invalidate();base.OnMouseMove(e);}
  protected override void OnMouseLeave(EventArgs e){hover=new Point(-1,-1);Invalidate();base.OnMouseLeave(e);}
  protected override void OnMouseUp(MouseEventArgs e){if(e.Button==MouseButtons.Left){foreach(var a in actions){if(a.Key.Contains(e.Location)){a.Value();break;}}}base.OnMouseUp(e);}
  protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Escape)Close();base.OnKeyDown(e);}
 }

 void BeginInvokeIfReady(ContextMenuStrip old){if(IsHandleCreated)BeginInvoke(new Action(()=>old.Dispose()));else old.Dispose();}
 void Today(){selected=month=DateTime.Today;scroll=0;Invalidate();}
 List<Entry> Events(DateTime from,DateTime to){var list=new List<Entry>();for(var d=from.Date;d<=to.Date;d=d.AddDays(1)){if(d.DayOfWeek>=DayOfWeek.Monday&&d.DayOfWeek<=DayOfWeek.Thursday)list.Add(new Entry(d.AddHours(8.5),"Office","Work",earth?Color.FromArgb(193,155,87):accent));if(d.Day%3==0)list.Add(new Entry(d.AddHours(12),"Lunch","Personal",Color.FromArgb(183,123,96)));if(d.Day%2==0)list.Add(new Entry(d.AddHours(18.5),"Dinner","Home",Color.FromArgb(168,186,146)));}return list;}
 void Fill(Graphics g,Rectangle r,Color c,int radius){if(r.Width<=0||r.Height<=0)return;int d=Math.Max(1,Math.Min(radius*2,Math.Min(r.Width,r.Height)));using(var p=new GraphicsPath()){p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();using(var b=new SolidBrush(c))g.FillPath(b,p);}}
 void Txt(Graphics g,string text,Font f,Color c,Rectangle r,bool center=false){TextRenderer.DrawText(g,text,f,r,c,TextFormatFlags.PreserveGraphicsClipping|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|(center?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left));}
 void Hit(Rectangle r,Action a){hits.Add(new KeyValuePair<Rectangle,Action>(r,a));}
 void Button(Graphics g,string text,Rectangle r,Action a){Fill(g,r,card,sharp?4:9);Txt(g,text,normal,fg,r,true);Hit(r,a);}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;hits.Clear();int w=ClientSize.Width,h=ClientSize.Height;g.Clear(panel);Txt(g,"Tempo",heading,fg,new Rectangle(15,8,w-105,35));Button(g,"Today",new Rectangle(w-113,10,65,29),Today);Button(g,"...",new Rectangle(w-42,10,29,29),()=>ShowSettings());int y=51;
 if(view=="Month"||view=="Month + agenda"){
  int calH=view=="Month"?Math.Max(230,h-90):Math.Min(260,Math.Max(205,(h-110)/2));Fill(g,new Rectangle(12,y,w-24,calH),card,sharp?5:14);Txt(g,month.ToString("MMMM yyyy"),heading,fg,new Rectangle(22,y+6,w-130,33));Button(g,"<",new Rectangle(w-85,y+8,29,28),()=>{month=month.AddMonths(-1);selected=new DateTime(month.Year,month.Month,1);scroll=0;Invalidate();});Button(g,">",new Rectangle(w-51,y+8,29,28),()=>{month=month.AddMonths(1);selected=new DateTime(month.Year,month.Month,1);scroll=0;Invalidate();});int left=20,cw=(w-40)/7,ch=(calH-65)/6;var first=new DateTime(month.Year,month.Month,1);var start=first.AddDays(-(int)first.DayOfWeek);var events=Events(start,start.AddDays(41));string[] days={"S","M","T","W","T","F","S"};for(int i=0;i<7;i++)Txt(g,days[i],small,dim,new Rectangle(left+i*cw,y+40,cw,19),true);for(int i=0;i<42;i++){DateTime d=start.AddDays(i);var r=new Rectangle(left+(i%7)*cw,y+61+(i/7)*ch,cw-2,ch-1);if(d==selected)Fill(g,r,accent,sharp?4:8);else if(d==DateTime.Today)Fill(g,r,line,8);Txt(g,d.Day.ToString(),small,d==selected?Color.FromArgb(24,30,28):d.Month==month.Month?fg:Mix(panel,dim,.55),new Rectangle(r.X,r.Y,r.Width,Math.Max(12,r.Height-5)),true);var ev=events.Where(a=>a.Start.Date==d).Take(3).ToList();for(int j=0;j<ev.Count;j++)using(var b=new SolidBrush(ev[j].Color))g.FillEllipse(b,r.X+r.Width/2-ev.Count*3+j*6,r.Bottom-5,4,4);DateTime date=d;Hit(r,()=>{selected=date;month=date;scroll=0;Invalidate();});}y+=calH+12;
 }
 if(view=="Week"){DateTime start=selected.AddDays(-(int)selected.DayOfWeek);Txt(g,start.ToString("MMM d")+" - "+start.AddDays(6).ToString("MMM d"),heading,fg,new Rectangle(15,y,w-110,30));Button(g,"<",new Rectangle(w-85,y,29,28),()=>{selected=selected.AddDays(-7);scroll=0;Invalidate();});Button(g,">",new Rectangle(w-51,y,29,28),()=>{selected=selected.AddDays(7);scroll=0;Invalidate();});y+=37;DrawAgenda(g,start,start.AddDays(6),y,h-30);}
 else if(view!="Month"){if(view=="Agenda"){Txt(g,selected.ToString("ddd, MMM d"),big,fg,new Rectangle(14,y,w-110,42));Button(g,"<",new Rectangle(w-85,y+7,29,28),()=>{selected=selected.AddDays(-1);scroll=0;Invalidate();});Button(g,">",new Rectangle(w-51,y+7,29,28),()=>{selected=selected.AddDays(1);scroll=0;Invalidate();});y+=49;}else{Txt(g,"Upcoming",heading,fg,new Rectangle(15,y,w/2,24));Txt(g,selected.ToString("MMM d"),small,dim,new Rectangle(w/2,y,w/2-16,24));y+=28;}DrawAgenda(g,selected,selected.AddDays(6),y,h-30);}
 using(var b=new SolidBrush(panel))g.FillRectangle(b,0,h-29,w,29);using(var pen=new Pen(line))g.DrawLine(pen,12,h-28,w-12,h-28);Txt(g,"Sample data  |  iCloud not connected",small,dim,new Rectangle(15,h-26,w-30,23));}
 void DrawAgenda(Graphics g,DateTime start,DateTime end,int top,int bottom){if(bottom<=top)return;var events=Events(start,end);int total=7*23+events.Count*43;scroll=Math.Max(0,Math.Min(scroll,Math.Max(0,total-(bottom-top))));var state=g.Save();g.SetClip(new Rectangle(10,top,Width-20,bottom-top));int y=top-scroll;for(DateTime d=start.Date;d<=end.Date;d=d.AddDays(1)){Txt(g,d.ToString("dddd, MMM d"),small,dim,new Rectangle(16,y,Width-32,23));y+=23;foreach(var ev in events.Where(a=>a.Start.Date==d)){var r=new Rectangle(13,y,Width-26,39);Fill(g,r,card,sharp?4:8);Fill(g,new Rectangle(19,y+7,4,25),ev.Color,2);Txt(g,ev.Title,normal,fg,new Rectangle(29,y+2,Math.Max(30,Width-135),20));Txt(g,ev.Calendar,small,dim,new Rectangle(29,y+20,Width-130,16));Txt(g,ev.Start.ToString("h:mm tt"),small,fg,new Rectangle(Width-98,y,81,39),true);y+=43;}}g.Restore(state);}
 protected override void OnMouseWheel(MouseEventArgs e){base.OnMouseWheel(e);scroll=Math.Max(0,scroll-e.Delta/120*70);Invalidate();}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;foreach(var hit in hits){if(hit.Key.Contains(e.Location)){hit.Value();return;}}if(!locked&&e.Y<48){ReleaseCapture();SendMessage(Handle,0xA1,new IntPtr(2),IntPtr.Zero);}}
 protected override void WndProc(ref Message m){base.WndProc(ref m);if(m.Msg==0x84&&!locked&&m.Result==new IntPtr(1)){var p=PointToClient(new Point(unchecked((short)(long)m.LParam),unchecked((short)((long)m.LParam>>16))));int x=p.X<6?-1:p.X>=ClientSize.Width-6?1:0,y=p.Y<6?-1:p.Y>=ClientSize.Height-6?1:0;int hit=y<0?(x<0?13:x>0?14:12):y>0?(x<0?16:x>0?17:15):x<0?10:x>0?11:1;m.Result=new IntPtr(hit);}}
 protected override void OnFormClosed(FormClosedEventArgs e){SavePrefs();tray.Visible=false;tray.Dispose();saveTimer.Dispose();clock.Dispose();menu.Dispose();normal.Dispose();small.Dispose();heading.Dispose();big.Dispose();base.OnFormClosed(e);}
}
