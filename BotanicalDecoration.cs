using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Globalization;
using System.Diagnostics;
using System.Windows.Forms;

// Pure, deterministic GDI+ scene. A single rooted stem follows the glass
// edge; only its offshoots and blades bend. All pixels inside the widget
// rectangle are excluded, including the rounded-corner cutouts.
internal static class BotanicalScene {
 internal static readonly Color DefaultTint=Color.FromArgb(117,135,100);
 internal static Color ReadTint(string value){
  int rgb;
  if(value!=null&&value.Length==7&&value[0]=='#'&&int.TryParse(value.Substring(1),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out rgb))
   return Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255);
  return DefaultTint;
 }
 internal static string WriteTint(Color c){return "#"+c.R.ToString("X2")+c.G.ToString("X2")+c.B.ToString("X2");}
 internal static Rectangle Frame(Size owner,int dpi){
  return new Rectangle(DpiSupport.Scale(85,96,dpi),DpiSupport.Scale(8,96,dpi),owner.Width,owner.Height);
 }
 internal static Size Canvas(Size owner,int dpi){
  var face=Frame(owner,dpi);
  return new Size(face.Right+DpiSupport.Scale(10,96,dpi),face.Bottom+DpiSupport.Scale(80,96,dpi));
 }
 internal static bool Supported(Size size){return size.Width>0&&size.Height>0&&size.Width<=4096&&size.Height<=4096&&(long)size.Width*size.Height<=4500000;}
 static Color Mix(Color a,Color b,float t){return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));}
 static GraphicsPath Round(RectangleF r,float radius){
  var p=new GraphicsPath();float d=Math.Min(radius*2,Math.Min(r.Width,r.Height));
  p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
 }
 static void Stroke(Graphics g,GraphicsPath p,Color color,float width){
  using(var pen=new Pen(color,width)){pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;g.DrawPath(pen,p);}
 }
 static PointF Pt(float x,float y){return new PointF(x,y);}
 static PointF Add(PointF p,float angle,float length){double a=angle*Math.PI/180;return Pt(p.X+(float)Math.Cos(a)*length,p.Y+(float)Math.Sin(a)*length);}
 static readonly Color[] Greens={Color.FromArgb(110,145,62),Color.FromArgb(77,112,57),Color.FromArgb(148,171,78),Color.FromArgb(181,190,96),Color.FromArgb(96,131,76),Color.FromArgb(67,101,61),Color.FromArgb(164,178,107)};
 static void Leaf(Graphics g,PointF stem,float angle,float length,float width,int variant){
  var state=g.Save();g.TranslateTransform(stem.X,stem.Y);g.RotateTransform(angle);
  float bend=(variant%3-1)*width*.17f;Color c=Greens[variant%Greens.Length];
  using(var p=new GraphicsPath()){
   p.AddBezier(0,0,length*.18f,-width*.76f,length*.68f,-width*.55f,length,bend);
   p.AddBezier(length,bend,length*.69f,width*.25f+bend,length*.33f,width*.86f,0,0);p.CloseFigure();
   using(var br=new LinearGradientBrush(new RectangleF(0,-width,length,width*2),Mix(c,Color.FromArgb(235,231,175),.30f),Mix(c,Color.FromArgb(30,52,36),.42f),76f)){g.FillPath(br,p);}
   Stroke(g,p,Color.FromArgb(95,Mix(c,Color.FromArgb(43,63,40),.4f)),.6f);
   // Split blade, a fine central vein, and softly tapered lateral veins.
   using(var fold=new GraphicsPath()){
    fold.AddBezier(0,0,length*.36f,-width*.14f,length*.72f,-width*.08f,length,bend);
    fold.AddBezier(length,bend,length*.69f,width*.25f+bend,length*.33f,width*.86f,0,0);fold.CloseFigure();
    using(var br=new SolidBrush(Color.FromArgb(34,23,48,31)))g.FillPath(br,fold);
   }
   using(var pen=new Pen(Color.FromArgb(130,Mix(c,Color.FromArgb(238,235,178),.48f)),.65f)){
    g.DrawBezier(pen,0,0,length*.36f,-width*.14f,length*.72f,-width*.08f,length,bend);
    for(int j=1;j<=3;j++){float x=length*(.18f+j*.16f);float reach=width*(.42f-j*.07f);
     g.DrawLine(pen,x,0,x+length*.13f,-reach);g.DrawLine(pen,x,0,x+length*.12f,reach);}
   }
  }
  g.Restore(state);
 }
 static void Branch(Graphics g,PointF root,float angle,float reach,float length,float width,int variant,double phase,bool moving){
  float sway=moving?(float)(Math.Sin(phase+variant*1.61)*5.5+Math.Sin(phase*.53+variant*.73)*2.2):0;
  PointF tip=Add(root,angle+sway,reach);PointF control=Add(root,angle+22,reach*.55f);
  using(var p=new GraphicsPath()){
   p.AddBezier(root,control,Add(tip,angle+145,reach*.24f),tip);
   Stroke(g,p,Color.FromArgb(84,105,45),1.45f);Stroke(g,p,Color.FromArgb(171,177,96),.62f);
  }
  Leaf(g,tip,angle+sway+((variant%3)-1)*14,length,width,variant);
  if(variant%4==1){
   PointF secondary=Add(root,angle-35+sway*.75f,reach*.65f);
   using(var p=new GraphicsPath()){p.AddBezier(root,Add(root,angle-15,reach*.24f),secondary,secondary);Stroke(g,p,Color.FromArgb(114,137,62),1);}
   Leaf(g,secondary,angle-51+sway, length*.63f,width*.74f,variant+2);
  }
 }
 static void Tendril(Graphics g,PointF root,bool bottom,int variant){
  using(var p=new GraphicsPath()){
   float x=root.X,y=root.Y;
   if(bottom)p.AddBezier(x,y,x+5,y-12,x+18,y-14,x+16,y-3);
   else p.AddBezier(x,y,x+10,y-5,x+13,y+7,x+3,y+7);
   Stroke(g,p,Color.FromArgb(91,100,48),1.6f);Stroke(g,p,Color.FromArgb(172,177,101),.7f);
  }
 }
 internal static void Render(Graphics g,Size owner,int dpi,Color tint,double phase,bool moving){
  Rectangle face=Frame(owner,dpi);g.CompositingMode=CompositingMode.SourceCopy;g.Clear(Color.Transparent);g.CompositingMode=CompositingMode.SourceOver;
  var state=g.Save();g.ExcludeClip(face);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
  float scale=DpiSupport.Valid(dpi)/96f;g.TranslateTransform(face.X,face.Y);g.ScaleTransform(scale,scale);
  float w=owner.Width/scale,h=owner.Height/scale;
  if(w<40||h<40){g.Restore(state);return;}
  // Opaque satin glass, not desktop blur. Contrast and highlights derive
  // from the selected tint; the calendar palette is never modified.
  RectangleF plate=new RectangleF(-25,9,w+24,h+17);
  using(var sh=Round(new RectangleF(-27,11,w+29,h+20),23))
   using(var b=new SolidBrush(Color.FromArgb(85,10,16,12)))g.FillPath(b,sh);
  using(var p=Round(plate,22)){
   using(var b=new LinearGradientBrush(plate,Mix(tint,Color.FromArgb(240,239,224),.30f),Mix(tint,Color.FromArgb(26,36,28),.30f),110f))g.FillPath(b,p);
   Stroke(g,p,Mix(tint,Color.FromArgb(237,240,221),.50f),1.15f);
  }
  using(var p=Round(new RectangleF(-22,12,w+18,h+10),19))Stroke(g,p,Color.FromArgb(105,240,244,226),.75f);
  using(var p=Round(new RectangleF(-6,3,w+6,h+8),14))Stroke(g,p,Color.FromArgb(90,24,31,25),3);
  // Irregular central stem with contact points on glass, rounded lower bend.
  var anchors=new System.Collections.Generic.List<PointF>();
  int n=Math.Max(4,(int)(h/49));
  for(int i=0;i<=n;i++){float f=i/(float)n;anchors.Add(Pt(-12+(float)Math.Sin(i*1.73)*3.2f,23+f*(h-37)));}
  anchors.Add(Pt(-10,h+8));anchors.Add(Pt(5,h+14));
  int m=Math.Max(3,(int)(w/47));
  for(int i=1;i<=m;i++){float f=i/(float)m;anchors.Add(Pt(5+f*(w-25),h+14+(float)Math.Sin(i*1.83)*3));}
  using(var p=new GraphicsPath()){
   p.AddCurve(anchors.ToArray(),.41f);Stroke(g,p,Color.FromArgb(88,30,42,21),5.2f);Stroke(g,p,Color.FromArgb(66,84,36),3.2f);Stroke(g,p,Color.FromArgb(153,168,77),1.4f);
  }
  for(int i=0;i<=n;i++){
   PointF a=anchors[i];int v=i*3+1;
   float angle=159+(i%4)*19;float reach=8+(i*7%19);float len=15+(i*13%21);
   if(i==0){angle=220;reach=12;len=23;}
   Branch(g,a,angle,reach,len,7+(i*5%9),v,phase,moving);
   if(i%3==1)Tendril(g,a,false,v);
   if(i%3==2)Branch(g,a,127,11,25,11,v+1,phase,moving);
  }
  Branch(g,Pt(-5,h+11),132,18,30,11,8,phase,moving);
  for(int i=0;i<=m;i++){
   PointF a=i==0?Pt(5,h+14):anchors[n+2+i];
   if(i==m){Branch(g,a,39,9,18,7,7,phase,moving);continue;}
   Branch(g,a,57+(i*31%58),9+(i*5%15),19+(i*11%19),8+(i*3%8),i*5+3,phase,moving);
   if(i%3==1)Tendril(g,a,true,i);
  }
  g.Restore(state);
  // Clear the complete untransformed face again as a hard alpha invariant.
  g.CompositingMode=CompositingMode.SourceCopy;
  g.SmoothingMode=SmoothingMode.None;
  g.PixelOffsetMode=PixelOffsetMode.None;
  using(var clear=new SolidBrush(Color.Transparent))g.FillRectangle(clear,face);
  g.CompositingMode=CompositingMode.SourceOver;
 }
}

// An owned native popup; no taskbar/activation/input, no Explorer parenting.
// Reusable premultiplied DIB surface; fail closed if composition is unavailable.
internal sealed class BotanicalLayer:NativeWindow,IDisposable {
 [StructLayout(LayoutKind.Sequential)] struct Pt{public int X,Y;public Pt(int x,int y){X=x;Y=y;}}
 [StructLayout(LayoutKind.Sequential)] struct Sz{public int X,Y;public Sz(int x,int y){X=x;Y=y;}}
 [StructLayout(LayoutKind.Sequential,Pack=1)] struct Blend{public byte Op,Flags,Alpha,Format;}
 [StructLayout(LayoutKind.Sequential)] struct BitmapInfo{public uint Size;public int Width,Height;public ushort Planes,BitCount;public uint Compression,ImageSize;public int XPels,YPels;public uint Used,Important,Colors;}
 [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
 [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc,ref BitmapInfo info,uint usage,out IntPtr bits,IntPtr section,uint offset);
 [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
 [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dst,ref Pt location,ref Sz size,IntPtr src,ref Pt origin,uint key,ref Blend blend,uint flags);
 [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd,int cmd);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
 IntPtr dc,dib,original;Bitmap surface;Size canvas;Rectangle previous;int previousDpi,previousColor;bool previousMotion,shown,disposed;
 internal BotanicalLayer(IntPtr owner){
  var p=new CreateParams();p.Caption="Tempo decoration";p.Parent=owner;p.Style=unchecked((int)0x80000000);p.ExStyle=0x80000|0x20|0x80|0x08000000;p.Width=1;p.Height=1;
  CreateHandle(p);
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}
  if(m.Msg==0x21){m.Result=new IntPtr(3);return;}
  base.WndProc(ref m);
 }
 void ReleaseSurface(){
  if(surface!=null){surface.Dispose();surface=null;}
  if(dc!=IntPtr.Zero&&original!=IntPtr.Zero&&original!=new IntPtr(-1))SelectObject(dc,original);
  if(dib!=IntPtr.Zero)DeleteObject(dib);
  if(dc!=IntPtr.Zero)DeleteDC(dc);
  dc=dib=original=IntPtr.Zero;canvas=Size.Empty;
 }
 void EnsureSurface(Size size){
  if(surface!=null&&canvas==size)return;
  ReleaseSurface();dc=CreateCompatibleDC(IntPtr.Zero);if(dc==IntPtr.Zero)throw new InvalidOperationException("Decoration DC");
  var info=new BitmapInfo{Size=40,Width=size.Width,Height=-size.Height,Planes=1,BitCount=32};IntPtr bits;
  dib=CreateDIBSection(dc,ref info,0,out bits,IntPtr.Zero,0);
  if(dib==IntPtr.Zero||bits==IntPtr.Zero)throw new InvalidOperationException("Decoration surface");
  original=SelectObject(dc,dib);if(original==IntPtr.Zero||original==new IntPtr(-1))throw new InvalidOperationException("Decoration selection");
  surface=new Bitmap(size.Width,size.Height,size.Width*4,PixelFormat.Format32bppPArgb,bits);canvas=size;
 }
 internal bool Draw(Rectangle bounds,int dpi,Color tint,double phase,bool moving){
  if(disposed||Handle==IntPtr.Zero)return false;
  Size size=BotanicalScene.Canvas(bounds.Size,dpi);
  if(!BotanicalScene.Supported(size)){Hide();return true;}
  Rectangle frame=BotanicalScene.Frame(bounds.Size,dpi);
  var loc=new Pt(bounds.X-frame.X,bounds.Y-frame.Y);
  bool redraw=!shown||surface==null||previous.Size!=bounds.Size||previousDpi!=dpi||previousColor!=tint.ToArgb()||previousMotion!=moving||moving;
  if(redraw){
   EnsureSurface(size);
   using(var g=Graphics.FromImage(surface)){BotanicalScene.Render(g,bounds.Size,dpi,tint,phase,moving);g.Flush();}
   var sz=new Sz(size.Width,size.Height);var origin=new Pt(0,0);var blend=new Blend{Alpha=255,Format=1};
   if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref loc,ref sz,dc,ref origin,0,ref blend,2))return false;
  }else if(previous.Location!=bounds.Location&&!SetWindowPos(Handle,IntPtr.Zero,loc.X,loc.Y,0,0,0x0001|0x0004|0x0010|0x0200))return false;
  if(!shown||!DesktopAnchor.IsWindowVisible(Handle)){ShowWindow(Handle,4);shown=true;}
  previous=bounds;previousDpi=dpi;previousColor=tint.ToArgb();previousMotion=moving;return true;
 }
 internal void Hide(){if(Handle!=IntPtr.Zero&&shown)ShowWindow(Handle,0);shown=false;}
 public void Dispose(){if(disposed)return;disposed=true;Hide();if(Handle!=IntPtr.Zero)DestroyHandle();ReleaseSurface();}
}

partial class Tempo {
 BotanicalLayer botanical;
 readonly Timer botanicalTimer=new Timer();
 readonly Stopwatch botanicalTime=Stopwatch.StartNew();
 bool botanicalTickReady,botanicalFailed,botanicalClosing,botanicalSyncing;
 bool BotanicalEnabled{get{return prefs!=null&&Get("botanical","0")=="1";}}
 Color BotanicalTint{get{return BotanicalScene.ReadTint(Get("botanicalTint",""));}}
 internal bool OwnsDecoration(IntPtr hwnd){return botanical!=null&&botanical.Handle==hwnd;}
 void StopDecoration(){botanicalTimer.Stop();if(botanical!=null){botanical.Dispose();botanical=null;}}
 void SyncDecoration(){
  if(!ready||botanicalClosing||botanicalSyncing||IsDisposed||Disposing)return;
  if(!BotanicalEnabled||botanicalFailed||SystemInformation.HighContrast){StopDecoration();return;}
  if(!IsHandleCreated||!Visible||widgetHidden||WindowState!=FormWindowState.Normal||!DesktopAnchor.IsWindowVisible(Handle)||DesktopAnchor.IsIconic(Handle)||DesktopAnchor.Cloaked(Handle)){
   StopDecoration();return;
  }
  bool motion=animations&&SystemInformation.IsMenuAnimationEnabled;
  botanicalSyncing=true;
  try{
   if(botanical==null)botanical=new BotanicalLayer(Handle);
   if(!botanical.Draw(Bounds,widgetDpi,BotanicalTint,botanicalTime.Elapsed.TotalSeconds*.63,motion))throw new InvalidOperationException("Decoration composition");
   if(!botanicalTickReady){botanicalTimer.Interval=100;botanicalTimer.Tick+=(s,e)=>SyncDecoration();botanicalTickReady=true;}
   if(motion&&BotanicalScene.Supported(BotanicalScene.Canvas(Bounds.Size,widgetDpi)))botanicalTimer.Start();else botanicalTimer.Stop();
  }catch{botanicalFailed=true;StopDecoration();}finally{botanicalSyncing=false;}
 }
 protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);if(ready)SyncDecoration();}
 protected override void OnHandleDestroyed(EventArgs e){if(botanicalTimer!=null&&!botanicalClosing)StopDecoration();base.OnHandleDestroyed(e);}
 // Explicit controls, independent of shared calendar colors and theme.
 void DecorationSettings(){
  using(var dialog=new StyledDialog(this,"Exterior decoration",356,235)){
   dialog.AddLabel("Rooted Canopy",16,53,220);
   var toggle=dialog.MakeToggle(BotanicalEnabled,286,54);toggle.AccessibleName="Enable Rooted Canopy";
   dialog.AddLabel("Frosted glass color",16,99,210);
   var sw=dialog.MakeButton("",224,93,48,32,BotanicalTint);sw.AccessibleName="Choose frosted glass color";
   var reset=dialog.MakeButton("Reset",278,93,62,32,card);
   dialog.AddLabel("Uses the widget's Animations setting.",16,145,324);
   var done=dialog.MakeButton("Done",224,182,116,34,accent);
   toggle.Click+=(a,b)=>{prefs["botanical"]=BotanicalEnabled?"0":"1";toggle.Checked=BotanicalEnabled;botanicalFailed=false;SyncDecoration();SavePrefs();};
   sw.Click+=(a,b)=>{Color selected;if(PickColor(dialog,BotanicalTint,out selected,"Frosted glass color")){prefs["botanicalTint"]=BotanicalScene.WriteTint(selected);sw.Tint=selected;sw.Invalidate();botanicalFailed=false;SyncDecoration();SavePrefs();}};
   reset.Click+=(a,b)=>{prefs["botanicalTint"]=BotanicalScene.WriteTint(BotanicalScene.DefaultTint);sw.Tint=BotanicalTint;sw.Invalidate();botanicalFailed=false;SyncDecoration();SavePrefs();};
   done.Click+=(a,b)=>dialog.Close();
   dialog.Controls.AddRange(new Control[]{toggle,sw,reset,done});dialog.ShowDialog(this);
  }
 }
}
