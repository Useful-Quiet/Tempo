using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// All widget geometry is in 96-DPI logical pixels; screen bounds are physical pixels.
static class DpiSupport {
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr context);
 [DllImport("shcore.dll")] static extern int SetProcessDpiAwareness(int awareness);
 [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
 [DllImport("user32.dll")] static extern uint GetDpiForSystem();
 [DllImport("user32.dll")] static extern IntPtr MonitorFromRect(ref NativeRect rect,uint flags);
 [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr monitor,int kind,out uint x,out uint y);
 [StructLayout(LayoutKind.Sequential)] struct NativeRect {public int Left,Top,Right,Bottom;}
 static bool perMonitor;
 public static void Enable(){
  try{if(SetProcessDpiAwarenessContext(new IntPtr(-4))){perMonitor=true;return;}}catch{}
  try{if(SetProcessDpiAwareness(2)==0){perMonitor=true;return;}}catch{}
  try{SetProcessDPIAware();}catch{}
 }
 public static int Valid(int dpi){return dpi>=48&&dpi<=768?dpi:96;}
 public static int SystemDpi(){try{return Valid((int)GetDpiForSystem());}catch{using(var g=Graphics.FromHwnd(IntPtr.Zero))return Valid((int)g.DpiX);}}
 public static int WindowDpi(IntPtr hwnd){try{uint d=GetDpiForWindow(hwnd);if(d>0)return Valid((int)d);}catch{}return SystemDpi();}
 public static int MonitorDpi(Screen screen){
  if(perMonitor){try{var b=screen.Bounds;var r=new NativeRect{Left=b.Left,Top=b.Top,Right=b.Right,Bottom=b.Bottom};uint x,y;if(GetDpiForMonitor(MonitorFromRect(ref r,2),0,out x,out y)==0)return Valid((int)x);}catch{}}
  return SystemDpi();
 }
 public static int Scale(int value,int from,int to){return (int)Math.Round(value*(double)Valid(to)/Valid(from),MidpointRounding.AwayFromZero);}
 public static Rectangle ScaleRect(Rectangle r,int from,int to){return Rectangle.FromLTRB(Scale(r.Left,from,to),Scale(r.Top,from,to),Scale(r.Right,from,to),Scale(r.Bottom,from,to));}
 public static Point Logical(Point p,int dpi){return new Point((int)Math.Floor(p.X*96.0/Valid(dpi)),(int)Math.Floor(p.Y*96.0/Valid(dpi)));}
 public static Rectangle Suggested(IntPtr ptr){var r=(NativeRect)Marshal.PtrToStructure(ptr,typeof(NativeRect));return Rectangle.FromLTRB(r.Left,r.Top,r.Right,r.Bottom);}
 public static Rectangle Fit(Rectangle rect,Rectangle area){
  int w=Math.Max(1,Math.Min(rect.Width,area.Width)),h=Math.Max(1,Math.Min(rect.Height,area.Height));
  return new Rectangle(Math.Max(area.Left,Math.Min(rect.X,area.Right-w)),Math.Max(area.Top,Math.Min(rect.Y,area.Bottom-h)),w,h);
 }
 public static Rectangle Restore(Rectangle saved,Rectangle oldArea,Rectangle target,int oldDpi,int newDpi,bool sameMonitor){
  var w=Scale(saved.Width,oldDpi,newDpi);var h=Scale(saved.Height,oldDpi,newDpi);
  int x=sameMonitor?target.Left+Scale(saved.X-oldArea.Left,oldDpi,newDpi):saved.X;
  int y=sameMonitor?target.Top+Scale(saved.Y-oldArea.Top,oldDpi,newDpi):saved.Y;
  return Fit(new Rectangle(x,y,w,h),target);
 }
 public static int DialogDpi(Size logical,Rectangle area,int dpi){
  return Math.Max(48,Math.Min(Valid(dpi),Math.Min((int)(area.Width*96.0/logical.Width),(int)(area.Height*96.0/logical.Height))));
 }
}
