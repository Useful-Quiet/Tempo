using System;
using System.Drawing;
using System.IO;
using System.Collections.Generic;
using System.Linq;

// Deterministic placement decisions only: interactive Explorer/Win+D is an
// installed-app acceptance gate, not something the hosted runner can prove.
static class DesktopRegression {
 static int count;
 static void Check(bool result,string name){if(!result)throw new Exception(name);count++;}
 static DesktopPlacement.Action Decide(bool desktop=true,bool hidden=false,bool modal=false,bool shell=true,bool desktopForeground=false,bool visible=true,bool minimized=false,bool widgetForeground=false,bool pending=false){
  return DesktopPlacement.Decide(desktop,hidden,modal,shell,desktopForeground,visible,minimized,widgetForeground,pending);
 }
 static void BotanicalChecks(){
  Check(BotanicalScene.ReadTint(null)==BotanicalScene.DefaultTint,"legacy glass tint default");
  Check(BotanicalScene.ReadTint("#notrgb")==BotanicalScene.DefaultTint,"invalid tint fallback");
  var rust=Color.FromArgb(172,107,76);
  Check(BotanicalScene.ReadTint(BotanicalScene.WriteTint(rust)).ToArgb()==rust.ToArgb(),"independent tint round trip");
  Check(!BotanicalScene.Supported(new Size(4096,4096)),"bounded surface allocation");
  foreach(int dpi in new[]{96,144}){
   Size owner=new Size(DpiSupport.Scale(360,96,dpi),DpiSupport.Scale(420,96,dpi));
   Size canvas=BotanicalScene.Canvas(owner,dpi);Rectangle face=BotanicalScene.Frame(owner,dpi);
   Check(canvas.Width>owner.Width&&canvas.Height>owner.Height&&face.X>0,"exterior frame at DPI "+dpi);
   using(var a=new Bitmap(canvas.Width,canvas.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
   using(var b=new Bitmap(canvas.Width,canvas.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
   using(var c=new Bitmap(canvas.Width,canvas.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb)){
    using(var g=Graphics.FromImage(a))BotanicalScene.Render(g,owner,dpi,BotanicalScene.DefaultTint,0,false);
    using(var g=Graphics.FromImage(b))BotanicalScene.Render(g,owner,dpi,BotanicalScene.DefaultTint,2.5,false);
    using(var g=Graphics.FromImage(c))BotanicalScene.Render(g,owner,dpi,rust,2.5,true);
    bool clear=true,stable=true,different=false,opaque=false;
    int leftFoliage=0,bottomFoliage=0,darkGreen=0,golden=0,pale=0;
    int leftLimit=face.Left-DpiSupport.Scale(39,96,dpi),bottomLimit=face.Bottom+DpiSupport.Scale(32,96,dpi);
    for(int y=0;y<canvas.Height;y++)for(int x=0;x<canvas.Width;x++){
     Color p=a.GetPixel(x,y),q=b.GetPixel(x,y),r=c.GetPixel(x,y);
     if(face.Contains(x,y)){if(p.A!=0||q.A!=0||r.A!=0)clear=false;}
     else {if(p.ToArgb()!=q.ToArgb())stable=false;if(p.ToArgb()!=r.ToArgb())different=true;if(p.A==255)opaque=true;if(p.A>=220&&x<leftLimit&&y>=face.Top&&y<face.Bottom)leftFoliage++;if(p.A>=220&&y>bottomLimit&&x>=face.Left&&x<face.Right)bottomFoliage++;
       if(p.A>=245&&((x<leftLimit&&y>=face.Top&&y<face.Bottom)||(y>bottomLimit&&x>=face.Left&&x<face.Right))){
        if(p.G>=p.R+9&&p.G>=p.B+16&&p.G<=145)darkGreen++;
        if(p.R>=p.G-8&&p.R>=115&&p.G>=95&&p.G>=p.B+38)golden++;
        if(p.R>160&&p.G>175&&p.B>100)pale++;
       }
      }
    }
    Check(clear,"calendar alpha fully clear at DPI "+dpi);
    Check(stable,"reduced motion deterministic at DPI "+dpi);
    Check(different&&opaque,"opaque tint visibly different at DPI "+dpi);
    int coverage=DpiSupport.Scale(16,96,dpi)*DpiSupport.Scale(16,96,dpi);
    Check(leftFoliage>=coverage,"broad foliage extends beyond left glass at DPI "+dpi);
    Check(bottomFoliage>=coverage,"broad foliage extends below glass at DPI "+dpi);
     int total=leftFoliage+bottomFoliage;
     Check(darkGreen>total*.42f,"rich dark green predominates in foliage at DPI "+dpi);
     Check(golden>total*.035f&&golden<total*.38f,"restrained warm golden variegation at DPI "+dpi);
     Check(pale<total*.025f,"avoid washed-out pale foliage at DPI "+dpi);
     using(var g=Graphics.FromImage(c))BotanicalScene.Render(g,owner,dpi,rust,0,false);
     bool sameLeaves=true,glassChanged=false;
     for(int y=0;y<canvas.Height;y++)for(int x=0;x<canvas.Width;x++){
      if((x<leftLimit&&y>=face.Top&&y<face.Bottom)||(y>bottomLimit&&x>=face.Left&&x<face.Right)){
       if(a.GetPixel(x,y).ToArgb()!=c.GetPixel(x,y).ToArgb())sameLeaves=false;
      }else if(!face.Contains(x,y)&&a.GetPixel(x,y).ToArgb()!=c.GetPixel(x,y).ToArgb())glassChanged=true;
     }
     Check(sameLeaves&&glassChanged,"glass tint independent of exterior foliage at DPI "+dpi);
    using(var g=Graphics.FromImage(c))BotanicalScene.Render(g,owner,dpi,BotanicalScene.DefaultTint,2.5,true);
    bool motion=false;for(int y=0;y<canvas.Height&&!motion;y+=2)for(int x=0;x<canvas.Width&&!motion;x+=2)if(!face.Contains(x,y)&&a.GetPixel(x,y).ToArgb()!=c.GetPixel(x,y).ToArgb())motion=true;
    Check(motion,"free leaves move independently at DPI "+dpi);
   }
  }
 }
 // Render individual blades at diagnostic scale. Along-blade gold must
 // have longitudinal connectivity instead of isolated, round color spots.
 static void VariegationChecks(){
  int longStreaks=0;
  for(int variant=0;variant<9;variant++){
   using(var blade=new Bitmap(140,100,System.Drawing.Imaging.PixelFormat.Format32bppPArgb)){
    using(var g=Graphics.FromImage(blade)){
     g.Clear(Color.Transparent);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
     BotanicalScene.Leaf(g,new PointF(15,50),0,110,70,variant);
    }
    bool[,] gold=new bool[blade.Width,blade.Height],visited=new bool[blade.Width,blade.Height];
    int totalGold=0,longGold=0,maxSpan=0;
    for(int y=0;y<blade.Height;y++)for(int x=0;x<blade.Width;x++){
     Color p=blade.GetPixel(x,y);
     gold[x,y]=p.A>=245&&p.R>=p.G-8&&p.R>=115&&p.G>=95&&p.G>=p.B+38;
     if(gold[x,y])totalGold++;
    }
    for(int y=0;y<blade.Height;y++)for(int x=0;x<blade.Width;x++){
     if(!gold[x,y]||visited[x,y])continue;
     var queue=new Queue<Point>();queue.Enqueue(new Point(x,y));visited[x,y]=true;
     int xmin=x,xmax=x,ymin=y,ymax=y,count=0;
     while(queue.Count>0){
      Point p=queue.Dequeue();count++;xmin=Math.Min(xmin,p.X);xmax=Math.Max(xmax,p.X);ymin=Math.Min(ymin,p.Y);ymax=Math.Max(ymax,p.Y);
      for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){
       int nx=p.X+dx,ny=p.Y+dy;
       if(nx<0||ny<0||nx>=blade.Width||ny>=blade.Height||visited[nx,ny]||!gold[nx,ny])continue;
       visited[nx,ny]=true;queue.Enqueue(new Point(nx,ny));
      }
     }
     int span=xmax-xmin+1,height=ymax-ymin+1;
     maxSpan=Math.Max(maxSpan,span);
     if(span>=38&&span>=height*2)longGold+=count;
    }
    Check(totalGold>15,"gold visible on blade variant "+variant);
    if(maxSpan>=38&&longGold>=totalGold*.45f)longStreaks++;
   }
  }
  Check(longStreaks>=7,"most leaf variants have contiguous elongated marbling, not isolated blotches");
 }
 // CI-only diagnostic image of the actual GDI+ scene, with a synthetic
 // calendar silhouette for scale. Never uses installed calendar data.
 static void BotanicalVisualEvidence(){
  if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")return;
  Size owner=new Size(360,480),canvas=BotanicalScene.Canvas(owner,96);
  Rectangle face=BotanicalScene.Frame(owner,96);
  using(var art=new Bitmap(canvas.Width,canvas.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
  using(var proof=new Bitmap(canvas.Width,canvas.Height,System.Drawing.Imaging.PixelFormat.Format24bppRgb))
  using(var ms=new MemoryStream()){
   using(var g=Graphics.FromImage(art))BotanicalScene.Render(g,owner,96,BotanicalScene.DefaultTint,0,false);
   using(var g=Graphics.FromImage(proof)){
    g.Clear(Color.FromArgb(29,32,29));g.DrawImageUnscaled(art,0,0);
    g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    using(var p=new System.Drawing.Drawing2D.GraphicsPath()){
     int d=26;
     p.AddArc(face.Left,face.Top,d,d,180,90);p.AddArc(face.Right-d,face.Top,d,d,270,90);
     p.AddArc(face.Right-d,face.Bottom-d,d,d,0,90);p.AddArc(face.Left,face.Bottom-d,d,d,90,90);p.CloseFigure();
     using(var brush=new SolidBrush(Color.FromArgb(34,38,32)))g.FillPath(brush,p);
     using(var pen=new Pen(Color.FromArgb(58,64,54)))g.DrawPath(pen,p);
    }
    using(var fg=new SolidBrush(Color.FromArgb(235,237,230)))
    using(var panel=new SolidBrush(Color.FromArgb(47,52,44)))
    using(var muted=new SolidBrush(Color.FromArgb(162,173,154)))
    using(var accent=new SolidBrush(Color.FromArgb(152,175,112)))
    using(var title=new Font("Segoe UI",15,FontStyle.Bold))
    using(var label=new Font("Segoe UI",10,FontStyle.Bold))
    using(var small=new Font("Segoe UI",9)){
     g.DrawString("Tempo",title,fg,face.X+14,face.Y+9);
     g.FillRectangle(panel,face.X+12,face.Y+49,face.Width-24,219);
     g.DrawString("December 2026",label,fg,face.X+23,face.Y+60);
     for(int i=0;i<7;i++)g.DrawString("SMTWTFS".Substring(i,1),small,muted,face.X+29+i*46,face.Y+97);
     for(int i=0;i<31;i++){int x=face.X+26+((i+2)%7)*46,y=face.Y+123+((i+2)/7)*26;
      g.DrawString((i+1).ToString(),small,fg,x,y);if(i%3==0)g.FillEllipse(accent,x+7,y+19,3,3);}
     g.DrawString("Upcoming",label,fg,face.X+14,face.Y+281);
     for(int i=0;i<3;i++){int y=face.Y+306+i*45;g.FillRectangle(panel,face.X+12,y,face.Width-24,39);g.FillRectangle(accent,face.X+17,y+6,3,27);g.DrawString(new[]{"Coffee","Dinner","Office"}[i],small,fg,face.X+25,y+6);}
     g.DrawString("Synthetic visual test",small,muted,face.X+14,face.Bottom-24);
    }
   }
   proof.Save(ms,System.Drawing.Imaging.ImageFormat.Jpeg);
   string encoded=Convert.ToBase64String(ms.ToArray());
   // Small, bounded text chunks; no change to promotion package or artifacts.
   for(int i=0;i<encoded.Length;i+=1800)Console.WriteLine("BOTANICAL_PREVIEW "+encoded.Substring(i,Math.Min(1800,encoded.Length-i)));
  }
 }
 static void Main(){
  BotanicalChecks();
  VariegationChecks();
  BotanicalVisualEvidence();
  Check(DesktopPlacement.ReadMode(null),"legacy default desktop");
  Check(DesktopPlacement.ReadMode("desktop"),"desktop preference");
  Check(!DesktopPlacement.ReadMode("floating"),"floating preference");
  Check(DesktopPlacement.WriteMode(true)=="desktop"&&DesktopPlacement.WriteMode(false)=="floating","mode persistence");
  Check(Decide()==DesktopPlacement.Action.Anchor,"anchor visible widget");
  Check(Decide(hidden:true,desktopForeground:true,visible:false)==DesktopPlacement.Action.None,"respect intentional hide");
  Check(Decide(hidden:true,desktop:false,pending:true)==DesktopPlacement.Action.None,"hide overrides floating request");
  Check(Decide(modal:true,pending:true)==DesktopPlacement.Action.None,"respect modal/interaction");
  Check(Decide(shell:false)==DesktopPlacement.Action.None,"shell unavailable leaves window independent");
  Check(Decide(shell:false,desktopForeground:true,minimized:true)==DesktopPlacement.Action.None,"no restore without verified shell");
  Check(Decide(shell:true,desktopForeground:true,visible:false)==DesktopPlacement.Action.RestoreAndAnchor,"restore on desktop after shell hide");
  Check(Decide(desktopForeground:true,minimized:true)==DesktopPlacement.Action.RestoreAndAnchor,"restore on desktop after minimize");
  Check(Decide(desktopForeground:false,minimized:true)==DesktopPlacement.Action.None,"no restore over another app");
  Check(Decide(desktopForeground:false,visible:false)==DesktopPlacement.Action.None,"no unsolicited reveal");
  Check(Decide(widgetForeground:true)==DesktopPlacement.Action.None,"active widget interaction");
  Check(Decide(widgetForeground:true,pending:true)==DesktopPlacement.Action.Anchor,"explicit desktop mode request");
  Check(Decide(desktop:false)==DesktopPlacement.Action.None,"floating mode not anchored");
  Check(Decide(desktop:false,pending:true)==DesktopPlacement.Action.RaiseFloating,"explicit floating mode request");
  Check(Decide(desktop:false,pending:true,minimized:true)==DesktopPlacement.Action.None,"floating request does not restore minimized widget");
  Check(Decide(desktop:false,pending:true,visible:false)==DesktopPlacement.Action.None,"floating request does not reveal hidden widget");
  Check(DesktopPlacement.InsertAfter(new IntPtr(42),false)==new IntPtr(42),"ordinary predecessor");
  Check(DesktopPlacement.InsertAfter(new IntPtr(42),true)==IntPtr.Zero,"do not inherit topmost band");
  Check(DesktopPlacement.InsertAfter(IntPtr.Zero,false)==IntPtr.Zero,"desktop at top of normal band");
  var old=new Rectangle(-200,30,360,560);var changed=new Rectangle(18,22,400,600);
  Check(DesktopPlacement.RememberBounds(old,changed,true)==changed,"normal move stored");
  Check(DesktopPlacement.RememberBounds(old,new Rectangle(-32000,-32000,160,30),false)==old,"minimized bounds not stored");
  Check(DesktopPlacement.RememberBounds(old,new Rectangle(0,0,20,30),true)==old,"invalid size rejected");
  Check(DesktopPlacement.RememberBounds(old,new Rectangle(-340,12,360,560),true).X==-340,"negative monitor coordinates retained");
  Check(DpiSupport.Scale(360,96,144)==540,"150 percent widget size");
  Check(DpiSupport.Scale(560,96,192)==1120,"200 percent widget size");
  Check(DpiSupport.Scale(540,144,96)==360,"round-trip width");
  Check(DpiSupport.Scale(6,96,120)==8,"scaled resize edge");
  Check(DpiSupport.Valid(0)==96&&DpiSupport.Valid(-1)==96,"invalid saved dpi");
  Check(DpiSupport.Logical(new Point(150,300),144)==new Point(100,200),"scaled click mapping");
  Check(DpiSupport.Logical(new Point(14,14),144)==new Point(9,9),"click before logical boundary");
  Check(DpiSupport.ScaleRect(new Rectangle(12,20,40,32),96,144)==new Rectangle(18,30,60,48),"scaled rectangle");
  var leftArea=new Rectangle(-1920,0,1920,1040);var primaryArea=new Rectangle(0,0,1920,1040);
  Check(DpiSupport.Fit(new Rectangle(-1800,20,360,560),leftArea)==new Rectangle(-1800,20,360,560),"valid negative position preserved");
  Check(DpiSupport.Fit(new Rectangle(-300,850,360,560),primaryArea)==new Rectangle(0,480,360,560),"offscreen recovery");
  Check(DpiSupport.Fit(new Rectangle(1800,900,360,560),primaryArea)==new Rectangle(1560,480,360,560),"taskbar work-area clamp");
  Check(DpiSupport.Fit(new Rectangle(0,0,2500,2000),primaryArea)==primaryArea,"oversize recovery");
  Check(DpiSupport.Restore(new Rectangle(-1800,30,360,560),leftArea,new Rectangle(-2560,-100,2560,1440),96,144,true)==new Rectangle(-2380,-55,540,840),"monitor-relative position and logical size");
  Check(DpiSupport.Restore(new Rectangle(-1800,30,540,840),leftArea,primaryArea,144,96,false)==new Rectangle(0,30,360,560),"disconnected monitor fallback");
  Check(DpiSupport.Restore(new Rectangle(1800,700,360,560),primaryArea,new Rectangle(0,0,1280,720),96,96,true)==new Rectangle(920,160,360,560),"resolution reduction");
  Check(DpiSupport.DialogDpi(new Size(388,660),new Rectangle(0,0,1920,1040),192)==151,"tall dialog fits work area");
  Check(DpiSupport.DialogDpi(new Size(388,660),new Rectangle(0,0,3840,2120),192)==192,"full dpi when room available");
  WidgetChecks();
  LayoutChecks();
  MonthChecks();
  VersionChecks();
  Console.WriteLine("Passed "+count+" desktop placement, DPI and widget regression checks.");
 }
 static void LayoutChecks(){
  Check(WidgetLayout.Arrangement(null)=="Stacked"&&WidgetLayout.Arrangement("invalid")=="Stacked","legacy arrangement defaults");
  Check(WidgetLayout.Density(null)=="Standard"&&WidgetLayout.Density("invalid")=="Standard","legacy density defaults");
  Check(WidgetLayout.EventRow("Compact")<WidgetLayout.EventRow("Standard")&&WidgetLayout.DayRow("Compact")<WidgetLayout.DayRow("Standard"),"compact spacing");
  var legacy=WidgetLayout.Calculate("Month + agenda","Stacked",360,560);
  Check(legacy.Month==new Rectangle(12,51,336,225)&&legacy.Agenda.Top==288,"preserve normal stacked geometry");
  var wide=WidgetLayout.Calculate("Month + agenda","Side-by-side",800,560);
  Check(wide.Month.Top==wide.Agenda.Top&&wide.Month.Right+12==wide.Agenda.Left,"side by side gutter");
  Check(WidgetLayout.Calculate("Month + agenda","Side-by-side",639,560).Agenda.Top>51,"narrow fallback");
  Check(WidgetLayout.Calculate("Month + agenda","Automatic",800,560).Agenda.Top==51,"wide automatic");
  Check(WidgetLayout.Calculate("Month + agenda","Automatic",800,950).Agenda.Top>51,"portrait automatic");
  Check(WidgetLayout.Calculate("Month + agenda","Stacked",800,560).Agenda.Top>51,"explicit stack remains stacked");
  Check(WidgetLayout.Calculate("Month","Side-by-side",800,560).Agenda.IsEmpty,"month only");
  Check(WidgetLayout.Calculate("Agenda","Side-by-side",800,560).Month.IsEmpty&&WidgetLayout.Calculate("Week","Automatic",800,560).Month.IsEmpty,"agenda and week only");
  foreach(int w in new[]{200,320,360,639,640,800,1600})foreach(int h in new[]{150,300,420,560,950})foreach(string mode in new[]{"Stacked","Side-by-side","Automatic"}){
   var l=WidgetLayout.Calculate("Month + agenda",mode,w,h);
   var body=new Rectangle(12,51,w-24,h-81);
   if(!body.Contains(l.Month)||!body.Contains(l.Agenda)||l.Month.IntersectsWith(l.Agenda))throw new Exception("layout overlap or outside viewport");
  }
  Check(true,"105 responsive combinations bounded and non-overlapping");
  int logical=DpiSupport.Scale(1200,144,96);
  Check(WidgetLayout.Calculate("Month + agenda","Automatic",logical,DpiSupport.Scale(840,144,96)).Month==wide.Month,"mixed DPI uses logical bounds");
  var viewport=new Rectangle(400,100,300,160);
  Check(WidgetLayout.ClipHit(new Rectangle(401,85,298,39),viewport)==new Rectangle(401,100,298,24),"partially visible row clipped");
  Check(WidgetLayout.ClipHit(new Rectangle(20,100,300,39),viewport).IsEmpty,"no hit outside agenda pane");
 }

 static void VersionChecks(){
  string version=typeof(Tempo).Assembly.GetName().Version.ToString(3);
  Check(AppVersion.Number==version,"display version is compiled assembly version");
  Check(AppVersion.SettingsLabel=="Version "+version,"settings version label");
  Check(AppVersion.MenuLabel=="Version "+version+" preview","context menu version label");
  Check(AppVersion.TrayLabel=="Tempo "+version+" (preview)","tray version label");
 }
 static void MonthChecks(){
  var january=new DateTime(2027,1,15);
  var grid=new MonthGrid(new Rectangle(12,51,736,470),january);
  Check(grid.Start==new DateTime(2026,12,27),"month has preceding dates");
  Check(grid.Start.AddDays(41)==new DateTime(2027,2,6),"six-week month includes following dates");
  Check(new MonthGrid(new Rectangle(12,51,736,470),new DateTime(2028,2,1)).Start==new DateTime(2028,1,30),"leap month starts correctly");
  Check(grid.Detailed,"wide month shows appointments");
  Check(!new MonthGrid(new Rectangle(12,51,336,470),january).Detailed,"narrow month uses dots");
  Check(!new MonthGrid(new Rectangle(12,51,736,230),january).Detailed,"short month uses dots");
  var one=new MonthGrid(new Rectangle(12,51,576,330),january);
  Check(one.Detailed&&MonthGrid.Capacity(one.Cell(0))==1,"wide short widget supports one event row");
  Check(MonthGrid.VisibleCount(1,4)==1,"one-row day keeps first appointment");
  var header=MonthGrid.Overflow(one.Cell(0),4);
  Check(!header.IsEmpty&&!header.IntersectsWith(MonthGrid.Row(one.Cell(0),0)),"one-row overflow occupies date header");
  Check(MonthGrid.VisibleCount(2,2)==2&&MonthGrid.VisibleCount(3,5)==2&&MonthGrid.VisibleCount(0,5)==0,"row capacity and overflow reservation");
  Check(MonthGrid.Overflow(grid.Cell(0),0).IsEmpty,"empty day has no overflow target");
  foreach(int w in new[]{180,296,336,576,736,1200})foreach(int h in new[]{125,230,330,470,900}){
   var area=new Rectangle(12,51,w,h);var layout=new MonthGrid(area,january);
   for(int i=0;i<42;i++){
    var cell=layout.Cell(i);
    if(!area.Contains(cell)||cell.Width<=0||cell.Height<=0)throw new Exception("bounded month cell");
    for(int j=0;j<i;j++)if(cell.IntersectsWith(layout.Cell(j)))throw new Exception("month cells overlap");
    if(layout.Detailed){
     int capacity=MonthGrid.Capacity(cell);if(capacity<1)throw new Exception("detailed mode without usable row");
     var last=Rectangle.Empty;
     for(int j=0;j<capacity;j++){var row=MonthGrid.Row(cell,j);if(!cell.Contains(row)||row.Height<16||last.IntersectsWith(row))throw new Exception("event row geometry");last=row;}
     var overflow=MonthGrid.Overflow(cell,capacity+3);
     if(!cell.Contains(overflow)||overflow.IsEmpty)throw new Exception("bounded overflow hit");
     for(int j=0;j<MonthGrid.VisibleCount(capacity,capacity+3);j++)if(overflow.IntersectsWith(MonthGrid.Row(cell,j)))throw new Exception("overflow overlaps visible appointment hit");
    }
   }
  }
  Check(true,"30 grid sizes and 1260 cells: bounded geometry and distinct hits");
  var logical=WidgetLayout.Calculate("Month","Stacked",800,560).Month;
  var scaled=WidgetLayout.Calculate("Month","Stacked",DpiSupport.Scale(1200,144,96),DpiSupport.Scale(840,144,96)).Month;
  Check(new MonthGrid(logical,january).Cell(8)==new MonthGrid(scaled,january).Cell(8),"month grid DPI-independent");
  var d=new DateTime(2027,1,9);
  var allDay=new Entry(d.AddDays(-1),"Leave","Personal",Color.DarkSeaGreen){AllDay=true,End=d.AddDays(1),CalendarId="personal"};
  var timed=new Entry(d.AddHours(9),"Meeting","Work",Color.Goldenrod){End=d.AddHours(10),CalendarId="work"};
  var overnight=new Entry(d.AddDays(-1).AddHours(22),"Overnight","Work",Color.Goldenrod){End=d.AddHours(2),CalendarId="work"};
  var midnight=new Entry(d.AddDays(-1).AddHours(23),"Ends at midnight","Work",Color.Goldenrod){End=d,CalendarId="work"};
  var instant=new Entry(d.AddHours(14),"Reminder","Personal",Color.Salmon){CalendarId="personal"};
  var nextDay=new Entry(d.AddDays(1),"Tomorrow","Personal",Color.Salmon);
  var entries=new[]{nextDay,instant,midnight,timed,overnight,allDay};
  var day=MonthGrid.ForDay(entries,d);
  Check(day.SequenceEqual(new[]{allDay,overnight,timed,instant}),"all-day first, chronological, excludes midnight end and next day");
  Check(!MonthGrid.Occurs(allDay,d.AddDays(1))&&MonthGrid.Occurs(allDay,d.AddDays(-1)),"all-day exclusive end");
  Check(MonthGrid.Occurs(overnight,d.AddDays(-1))&&MonthGrid.Occurs(overnight,d),"overnight appears on both affected dates");
  Check(MonthGrid.TimeLabel(allDay,d)=="All day"&&MonthGrid.TimeLabel(overnight,d)=="Continues","day list labels");
  Check(MonthGrid.RowLabel(timed,d).Contains(timed.Title)&&MonthGrid.RowLabel(overnight,d).EndsWith(overnight.Title),"cell labels contain appointment title");
  Check(day[2].Color==Color.Goldenrod&&day[2]==timed,"color and source entry preserved for details");
  var profile=WidgetStore.Create("Synthetic");
  profile.Visibility["work"]=false;
  var visible=MonthGrid.ForDay(entries.Where(e=>profile.Visible(e.CalendarId,true)),d);
  Check(visible.SequenceEqual(new[]{allDay,instant}),"filtered snapshot retains only visible calendars");
 }
 static void WidgetChecks(){
  string dir=Path.Combine(Path.GetTempPath(),"Tempo-Widgets-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  try{
   string legacy=Path.Combine(dir,"settings.txt");
   File.WriteAllLines(legacy,new[]{"x=-1200","w=420","theme=Dark","placement=floating","view=Week"});
   var list=WidgetStore.Read(dir);
   Check(list.Count==1&&list[0].Settings["x"]=="-1200"&&list[0].Settings["view"]=="Week","legacy settings import");
   var first=list[0];var second=WidgetStore.Create("Work");
   Check(first.Id!=second.Id&&first.Settings!=second.Settings&&first.Visibility!=second.Visibility,"distinct widget identities and data");
   first.Visibility["synthetic:work"]=false;second.Visibility["synthetic:work"]=true;
   Check(!first.Visible("synthetic:work",true)&&second.Visible("synthetic:work",false),"independent calendar selection");
   Check(!second.Visible("legacy-hidden",false)&&second.Visible("legacy-visible",true),"legacy visibility fallback");
   first.Hidden=true; first.Settings["arrangement"]="Side-by-side";first.Settings["density"]="Compact";second.Settings["arrangement"]="Automatic";second.Settings["density"]="Standard";second.Settings["theme"]="Light";second.Settings["x"]="100";
   list.Add(second);WidgetStore.Save(dir,list);
   var bytes=File.ReadAllBytes(Path.Combine(dir,"widgets.dat"));
   Check(!System.Text.Encoding.UTF8.GetString(bytes).Contains("synthetic:work"),"widget identifiers not plaintext");
   var loaded=WidgetStore.Read(dir);
   Check(loaded.Count==2&&loaded[0].Id==first.Id&&loaded[1].Id==second.Id,"stable IDs across restart");
   Check(loaded[0].Hidden&&!loaded[1].Hidden&&loaded[0].Settings["theme"]=="Dark"&&loaded[1].Settings["theme"]=="Light","independent hidden state and theme");
   Check(!loaded[0].Visible("synthetic:work",true)&&loaded[1].Visible("synthetic:work",false),"independent filter persistence");
   Check(loaded[0].Settings["arrangement"]=="Side-by-side"&&loaded[1].Settings["arrangement"]=="Automatic"&&loaded[0].Settings["density"]=="Compact"&&loaded[1].Settings["density"]=="Standard","independent layout preferences persist");
   loaded.RemoveAt(0);WidgetStore.Save(dir,loaded);
   Check(WidgetStore.Read(dir).Count==1&&WidgetStore.Read(dir)[0].Id==second.Id,"remove only selected widget");
   loaded.Clear();WidgetStore.Save(dir,loaded);Check(WidgetStore.Read(dir).Count==0,"empty collection persists without remigration");
   Check(File.ReadAllLines(legacy)[0]=="x=-1200","legacy file preserved");
   var range=WidgetStore.Horizon(new[]{new DateTime(2026,1,23),new DateTime(2026,3,1)});
   Check(range.Item1==new DateTime(2025,12,1)&&range.Item2==new DateTime(2026,6,1),"combined widget calendar horizon");
   Check(WidgetStore.Covers(range.Item1,range.Item2,WidgetStore.Horizon(new[]{new DateTime(2026,2,1)})),"reuse covering shared request");
   Check(!WidgetStore.Covers(range.Item1,range.Item2,WidgetStore.Horizon(new[]{new DateTime(2026,8,1)})),"new horizon needs refresh");
   string path=Path.Combine(dir,"widgets.dat");File.WriteAllText(path,"bad");
   bool rejected=false;try{WidgetStore.Read(dir);}catch{rejected=true;}Check(rejected&&File.ReadAllText(path)=="bad","corrupt widget storage fails closed");
   var dupe=new List<WidgetProfile>{first,first};rejected=false;try{WidgetStore.Validate(dupe);}catch{rejected=true;}Check(rejected,"duplicate identity rejected");
  }finally{Directory.Delete(dir,true);}
 }
}
