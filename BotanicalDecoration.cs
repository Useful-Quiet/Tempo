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
// Curated native botanical composition based on the approved Rooted Canopy.
internal static class BotanicalScene {
 internal static readonly Color DefaultTint=Color.FromArgb(117,135,100);
 internal static Color ReadTint(string value){
  int rgb;
  if(value!=null&&value.Length==7&&value[0]=='#'&&int.TryParse(value.Substring(1),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out rgb))
   return Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255);
  return DefaultTint;
 }
 internal static string WriteTint(Color c){return "#"+c.R.ToString("X2")+c.G.ToString("X2")+c.B.ToString("X2");}
 // This is overlay extent only: the owner client rectangle is never resized.
 internal static Rectangle Frame(Size owner,int dpi){
  return new Rectangle(DpiSupport.Scale(145,96,dpi),DpiSupport.Scale(38,96,dpi),owner.Width,owner.Height);
 }
 internal static Size Canvas(Size owner,int dpi){
  Rectangle face=Frame(owner,dpi);
  return new Size(face.Right+DpiSupport.Scale(43,96,dpi),face.Bottom+DpiSupport.Scale(116,96,dpi));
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
 static readonly Color[] Greens={
  Color.FromArgb(55,91,22),Color.FromArgb(35,69,20),Color.FromArgb(74,105,24),
  Color.FromArgb(48,84,18),Color.FromArgb(91,119,31),Color.FromArgb(31,62,20),
  Color.FromArgb(63,96,25),Color.FromArgb(43,78,27),Color.FromArgb(81,108,27)
 };
 // Pothos variegation is marbled along the blade, not freestanding spots.
 // Each ribbon tapers along the length, and follows a curved leaf-local
 // path from shoulder toward tip. Muted olive underpainting and narrower
 // golden grain create feathered transitions instead of hard round blotches.
 static void MarbleRibbon(Graphics g,float L,float B,float start,float end,float y0,float y1,float y2,float width,Color light,Color shade,int variant){
  float span=end-start,mid=start+span*.47f,jag=((variant%5)-2)*width*.10f;
  using(var p=new GraphicsPath()){
   p.AddBezier(L*start,B*y0,L*(start+span*.12f),B*(y0-width*.58f),L*(start+span*.24f),B*(y1-width*1.06f),L*mid,B*(y1-width*.73f+jag));
   p.AddBezier(L*mid,B*(y1-width*.73f+jag),L*(mid+span*.16f),B*(y1-width*.38f),L*(end-span*.18f),B*(y2-width*.16f),L*end,B*y2);
   p.AddBezier(L*end,B*y2,L*(end-span*.22f),B*(y2+width*.40f),L*(mid+span*.14f),B*(y1+width*.46f),L*mid,B*(y1+width*.81f-jag));
   p.AddBezier(L*mid,B*(y1+width*.81f-jag),L*(start+span*.24f),B*(y1+width*.59f),L*(start+span*.11f),B*(y0+width*.39f),L*start,B*y0);
   p.CloseFigure();
   using(var brush=new LinearGradientBrush(new RectangleF(0,-B*1.15f,L,B*2.3f),light,shade,32f+variant%5*12f))g.FillPath(brush,p);
  }
 }
 static void Variegation(Graphics g,float L,float B,int variant,Color green){
  float side=variant%2==0?1f:-1f;
  float strength=variant%3==1?.59f:variant%3==0?.91f:1.02f;
  Color gold=Mix(Color.FromArgb(217,201,71),Color.FromArgb(164,173,47),variant%3*.29f);
  Color olive=Mix(green,gold,.58f),warm=Mix(gold,green,.11f),shaded=Mix(gold,green,.33f);
  float start=variant%3==1?.13f:variant%2==0?-.05f:.035f;
  float end=variant%3==1?.91f:1.02f;
  // The primary irregular streak is continuous with the shoulder and
  // tapers into the tip. Its muted halo gives it a natural marbled edge.
  float y0=side*(.20f+variant%4*.13f),y1=side*(.29f+variant%4*.13f),y2=side*(.035f+variant%3*.08f);
  MarbleRibbon(g,L,B,start,end,y0,y1,y2,.39f*strength,olive,Mix(olive,green,.16f),variant);
  MarbleRibbon(g,L,B,start+.03f,end-.04f,y0,y1+side*.025f,y2,.24f*strength,warm,shaded,variant+1);
  // A second, winding streak on the other side varies in length, width and
  // trajectory. Both extend lengthwise rather than forming isolated spots.
  float s2=.06f+variant%4*.055f,e2=.79f+variant%5*.035f;
  float y20=-side*(.56f-variant%3*.1f),y21=-side*(.40f+variant%3*.095f),y22=-side*.07f;
  MarbleRibbon(g,L,B,s2,e2,y20,y21,y22,.28f*strength,olive,Mix(olive,green,.22f),variant+2);
  if(variant%3!=1)MarbleRibbon(g,L,B,s2+.02f,e2-.025f,y20,y21-side*.035f,y22,.16f*strength,Mix(warm,olive,.13f),shaded,variant+3);
  // Fine interleaved veins of color break up the broad ribbons; avoid dots,
  // same-width stripes or repeated circular islands.
  MarbleRibbon(g,L,B,.17f+variant%3*.04f,.88f,side*.69f,side*.60f,side*.21f,.075f*strength,variant%3==1?olive:Mix(warm,olive,.24f),olive,variant+4);
  MarbleRibbon(g,L,B,.10f+variant%5*.025f,.90f,-side*.22f,-side*.13f,-side*.035f,.075f*strength,Mix(olive,gold,.25f),Mix(olive,green,.16f),variant+5);
  MarbleRibbon(g,L,B,start+.10f,end-.10f,y0+side*.045f,y1+side*.025f,y2,.055f*strength,Mix(green,olive,.24f),Mix(green,olive,.42f),variant+6);
 }
 // Broad ovate and soft heart-shaped silhouettes: the approved design uses
 // large blades with distinct shoulders rather than thin lanceolate leaves.
 internal static void Leaf(Graphics g,PointF stem,float angle,float length,float breadth,int variant){
  var state=g.Save();g.TranslateTransform(stem.X,stem.Y);g.RotateTransform(angle);
  float L=length,B=breadth*.5f, bend=((variant%5)-2)*B*.13f;
  float shoulder=variant%3==0?-.12f:-.045f;
  Color c=Greens[variant%Greens.Length];
  using(var p=new GraphicsPath()){
   p.AddBezier(0,0,L*shoulder,-B*.55f,L*.13f,-B*1.10f,L*.33f,-B*.94f);
   p.AddBezier(L*.33f,-B*.94f,L*.63f,-B*.94f,L*.86f,-B*.31f,L,bend);
   p.AddBezier(L,bend,L*.79f,B*.29f+bend,L*.62f,B*1.02f,L*.32f,B*.87f);
   p.AddBezier(L*.32f,B*.87f,L*.085f,B*1.02f,L*shoulder,B*.45f,0,0);
   p.CloseFigure();
   // Gentle contact shadow, shaded blade and an asymmetrically lit fold.
   var shadow=g.Save();g.TranslateTransform(1.5f,2.1f);
   using(var b=new SolidBrush(Color.FromArgb(48,14,25,13)))g.FillPath(b,p);
   g.Restore(shadow);
   using(var br=new LinearGradientBrush(new RectangleF(-L*.16f,-B*1.1f,L*1.22f,B*2.25f),
    Mix(c,Color.FromArgb(160,181,74),.31f),Mix(c,Color.FromArgb(18,38,12),.33f),38f+variant%4*10f)){
    var blend=new ColorBlend(3);
    blend.Colors=new[]{Mix(c,Color.FromArgb(170,186,78),.30f),c,Mix(c,Color.FromArgb(17,37,14),.30f)};
    blend.Positions=new[]{0f,.48f,1f};br.InterpolationColors=blend;g.FillPath(br,p);
   }
   var clipped=g.Save();g.SetClip(p,CombineMode.Intersect);
   Variegation(g,L,B,variant,c);
   using(var fold=new GraphicsPath()){
    fold.AddBezier(0,0,L*.30f,-B*.13f,L*.71f,B*.08f,L,bend);
    fold.AddBezier(L,bend,L*.79f,B*.29f+bend,L*.62f,B*1.02f,L*.32f,B*.87f);
    fold.AddBezier(L*.32f,B*.87f,L*.085f,B*1.02f,L*shoulder,B*.45f,0,0);fold.CloseFigure();
    using(var brush=new LinearGradientBrush(new RectangleF(0,-B,L,B*2.1f),Color.FromArgb(8,15,34,12),Color.FromArgb(56,15,34,12),90f))g.FillPath(brush,fold);
   }
   using(var vein=new Pen(Color.FromArgb(119,Mix(c,Color.FromArgb(166,180,86),.46f)),.88f)){
    vein.StartCap=LineCap.Round;vein.EndCap=LineCap.Round;
    g.DrawBezier(vein,0,0,L*.28f,-B*.09f,L*.71f,B*.08f,L,bend);
   }
   using(var vein=new Pen(Color.FromArgb(62,Mix(c,Color.FromArgb(154,171,73),.48f)),.56f)){
    for(int j=0;j<3;j++){
     float x=L*(.19f+j*.18f),r=B*(.71f-j*.15f);
     g.DrawBezier(vein,x,0,x+L*.10f,-r*.2f,x+L*.12f,-r*.72f,x+L*.18f,-r);
     g.DrawBezier(vein,x,0,x+L*.09f,r*.20f,x+L*.12f,r*.62f,x+L*.19f,r);
    }
   }
   g.Restore(clipped);
   // Deliberately no bright outline around the blade.
   Stroke(g,p,Color.FromArgb(65,23,47,13),.45f);
  }
  g.Restore(state);
 }
 static float Sway(int variant,double phase,bool moving){
  return moving?(float)(Math.Sin(phase+variant*1.63)*4.3+Math.Sin(phase*.57+variant*.81)*1.8):0;
 }
 // An attached twig, with a separately articulated petiole and a leaf.
 // Adjacent branches share nodes, producing natural overlapping clusters.
 static PointF Twig(Graphics g,PointF from,float angle,float reach,float scale,int v,double phase,bool moving){
  float sway=Sway(v,phase,moving)*.52f;PointF tip=Add(from,angle+sway,reach*scale);
  using(var p=new GraphicsPath()){
   p.AddBezier(from,Add(from,angle+27,reach*scale*.39f),Add(tip,angle+161,reach*scale*.30f),tip);
   Stroke(g,p,Color.FromArgb(45,68,18),1.8f*scale);Stroke(g,p,Color.FromArgb(109,133,38),.87f*scale);
  }
  return tip;
 }
 static void Blade(Graphics g,PointF root,float twigAngle,float reach,float bladeAngle,float length,float breadth,float scale,int v,double phase,bool moving){
  PointF petiole=Twig(g,root,twigAngle,reach,scale,v,phase,moving);
  Leaf(g,petiole,bladeAngle+Sway(v,phase,moving),length*scale,breadth*scale,v);
 }
 static void Tendril(Graphics g,PointF root,bool bottom,int v){
  float x=root.X,y=root.Y;float d=v%2==0?1:-1;
  using(var p=new GraphicsPath()){
   if(bottom){
    p.AddBezier(x,y,x+7*d,y-11,x+19*d,y-13,x+20*d,y-6);
    p.AddBezier(x+20*d,y-6,x+20*d,y-1,x+13*d,y-1,x+14*d,y-5);
   }else{
    p.AddBezier(x,y,x+9,y-9*d,x+14,y-2*d,x+9,y+5*d);
    p.AddBezier(x+9,y+5*d,x+5,y+8*d,x+3,y+3*d,x+7,y+2*d);
   }
   Stroke(g,p,Color.FromArgb(46,69,19),1.75f);Stroke(g,p,Color.FromArgb(125,143,48),.78f);
  }
 }
 static void Glass(Graphics g,float w,float h,Color tint){
  // Dense smoky satin glass. The user-selected tint informs the hue, not
  // the calendar palette. One soft edge highlight, no nested linework.
  RectangleF plate=new RectangleF(-22,8,w+22,h+12);
  Color dark=Mix(tint,Color.FromArgb(23,30,24),.60f);
  Color mid=Mix(tint,Color.FromArgb(33,42,31),.42f);
  using(var shadow=Round(new RectangleF(-24,10,w+25,h+15),21))
   using(var b=new SolidBrush(Color.FromArgb(96,12,19,13)))g.FillPath(b,shadow);
  using(var edge=Round(plate,20)){
   using(var b=new LinearGradientBrush(plate,Mix(tint,Color.FromArgb(208,219,195),.22f),dark,135f)){
    var gradient=new ColorBlend(4);
    gradient.Colors=new[]{Mix(tint,Color.FromArgb(222,228,203),.28f),Mix(tint,mid,.48f),mid,dark};
    gradient.Positions=new[]{0f,.10f,.58f,1f};b.InterpolationColors=gradient;
    g.FillPath(b,edge);
   }
   Stroke(g,edge,Color.FromArgb(138,Mix(tint,Color.FromArgb(210,223,193),.36f)),.8f);
  }
  // Broad inner satin face covers most of the bevel in a single filled shape.
  RectangleF inset=new RectangleF(-18,10,w+18,h+7);
  using(var p=Round(inset,18))
   using(var b=new LinearGradientBrush(inset,Mix(mid,tint,.12f),dark,110f))g.FillPath(b,p);
  using(var contact=Round(new RectangleF(-4,2,w+3,h+5),14))
   using(var b=new SolidBrush(Color.FromArgb(57,16,24,18)))g.FillPath(b,contact);
 }
 static float Clamp(float n,float min,float max){return Math.Max(min,Math.Min(max,n));}
 static void LeftCanopy(Graphics g,PointF[] a,float s,double phase,bool motion){
  // A designed sequence of asymmetric nodes, not regularly repeated sprigs.
  PointF t=Twig(g,a[0],230,24,s,4,phase,motion);
  Blade(g,t,250,15,323,16,10,s,4,phase,motion);
  Blade(g,t,169,15,176,24,13,s,7,phase,motion);
  Blade(g,a[0],208,11,215,33,22,s,2,phase,motion);
  Blade(g,t,54,7,68,27,23,s,6,phase,motion);

  Blade(g,a[1],181,16,174,38,27,s,1,phase,motion);
  Blade(g,a[1],146,9,125,39,32,s,0,phase,motion);
  Blade(g,a[1],119,16,91,34,27,s,2,phase,motion);

  t=Twig(g,a[3],188,26,s,8,phase,motion);
  Blade(g,t,206,8,195,33,21,s,2,phase,motion);
  Blade(g,t,133,10,141,29,23,s,7,phase,motion);
  Blade(g,a[3],155,22,123,39,29,s,1,phase,motion);
  Blade(g,a[3],164,11,147,42,33,s,3,phase,motion);

  Blade(g,a[4],160,12,177,43,33,s,0,phase,motion);
  Blade(g,a[4],130,15,111,30,23,s,1,phase,motion);

  t=Twig(g,a[5],204,45,s,6,phase,motion);
  Blade(g,t,207,10,198,29,19,s,4,phase,motion);
  Blade(g,t,151,14,140,35,26,s,6,phase,motion);
  Blade(g,t,111,14,102,19,13,s,2,phase,motion);
  Blade(g,a[5],166,20,157,41,34,s,3,phase,motion);
  Blade(g,a[5],137,9,114,36,28,s,4,phase,motion);
  Blade(g,a[5],206,13,225,27,21,s,7,phase,motion);

  Blade(g,a[6],168,12,168,42,34,s,2,phase,motion);
  Blade(g,a[6],147,6,124,34,28,s,8,phase,motion);

  t=Twig(g,a[7],179,24,s,1,phase,motion);
  Blade(g,t,208,6,190,32,21,s,6,phase,motion);
  Blade(g,t,129,8,129,36,27,s,7,phase,motion);
  Blade(g,a[7],151,10,123,37,29,s,0,phase,motion);

  Blade(g,a[8],197,12,188,40,28,s,5,phase,motion);
  Blade(g,a[8],151,20,132,40,32,s,2,phase,motion);
  t=Twig(g,a[9],141,23,s,5,phase,motion);
  Blade(g,t,164,7,153,30,22,s,3,phase,motion);
  Blade(g,t,92,11,83,29,20,s,4,phase,motion);
  Blade(g,a[9],199,10,179,34,24,s,1,phase,motion);
 }
 static void BottomCanopy(Graphics g,PointF[] b,float s,double phase,bool motion){
  PointF t=Twig(g,b[0],119,16,s,5,phase,motion);
  Blade(g,t,128,7,118,41,32,s,0,phase,motion);
  Blade(g,b[1],101,13,89,35,28,s,2,phase,motion);
  Blade(g,b[1],47,12,44,42,33,s,3,phase,motion);
  Blade(g,b[1],136,22,144,29,23,s,1,phase,motion);

  t=Twig(g,b[2],106,22,s,6,phase,motion);
  Blade(g,t,115,9,121,38,27,s,7,phase,motion);
  Blade(g,b[2],143,10,148,35,25,s,8,phase,motion);
  Blade(g,b[3],90,10,91,45,35,s,2,phase,motion);
  Blade(g,b[3],45,19,37,31,22,s,4,phase,motion);

  Blade(g,b[4],119,13,128,41,31,s,5,phase,motion);
  Blade(g,b[4],77,22,68,35,26,s,6,phase,motion);
  Blade(g,b[5],101,14,93,39,28,s,0,phase,motion);
  Blade(g,b[5],34,13,28,38,29,s,1,phase,motion);
  Blade(g,b[5],137,8,150,31,24,s,3,phase,motion);

  t=Twig(g,b[6],46,14,s,2,phase,motion);
  Blade(g,t,25,10,17,22,15,s,4,phase,motion);
  Blade(g,b[6],103,17,108,28,19,s,2,phase,motion);
 }
 internal static void Render(Graphics g,Size owner,int dpi,Color tint,double phase,bool moving){
  Rectangle face=Frame(owner,dpi);g.CompositingMode=CompositingMode.SourceCopy;g.Clear(Color.Transparent);g.CompositingMode=CompositingMode.SourceOver;
  var state=g.Save();g.ExcludeClip(face);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
  float scale=DpiSupport.Valid(dpi)/96f;g.TranslateTransform(face.X,face.Y);g.ScaleTransform(scale,scale);
  float w=owner.Width/scale,h=owner.Height/scale;
  if(w<40||h<40){g.Restore(state);return;}
  Glass(g,w,h,tint);

  // Deliberately shaped stem with varying depth against the glass plane.
  // Geometry tracks owner dimensions; blade scale stays within a bounded
  // range so a large calendar does not produce an oversized illustration.
  float ls=Clamp(h/480f,.86f,1.11f),bs=Clamp(w/360f,.86f,1.15f);
  var a=new[]{Pt(-10,23),Pt(-13,h*.129f),Pt(-10,h*.218f),Pt(-15,h*.319f),Pt(-9,h*.427f),
   Pt(-13,h*.525f),Pt(-16,h*.653f),Pt(-9,h*.759f),Pt(-14,h*.875f),Pt(-13,h-16)};
  var b=new[]{Pt(12,h+12),Pt(w*.18f,h+14),Pt(w*.33f,h+10),Pt(w*.48f,h+13),
   Pt(w*.64f,h+9),Pt(w*.79f,h+13),Pt(w-14,h+10)};
  var anchors=new System.Collections.Generic.List<PointF>(a);
  anchors.Add(Pt(-12,h+1));anchors.Add(Pt(-4,h+11));anchors.AddRange(b);
  using(var p=new GraphicsPath()){
   p.AddCurve(anchors.ToArray(),.39f);
   var shade=g.Save();g.TranslateTransform(1.7f,1.4f);Stroke(g,p,Color.FromArgb(105,20,32,16),5.1f);g.Restore(shade);
   Stroke(g,p,Color.FromArgb(44,69,17),3.25f);Stroke(g,p,Color.FromArgb(105,133,39),1.65f);
  }
  Tendril(g,a[2],false,0);Tendril(g,a[4],false,1);Tendril(g,a[6],false,2);Tendril(g,a[8],false,3);
  Tendril(g,b[0],true,0);Tendril(g,b[2],true,0);Tendril(g,b[4],true,0);Tendril(g,b[6],true,1);
  LeftCanopy(g,a,ls,phase,moving);
  BottomCanopy(g,b,bs,phase,moving);
  g.Restore(state);
  // Hard alpha invariant, independent of paths, shadows or animation.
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
