using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Separate native backdrop, following Cubby's acrylic fallback architecture.
// Foreground remains at full opacity; only the background is keyed out.
sealed class AcrylicSurface : IDisposable {
 [StructLayout(LayoutKind.Sequential)] struct Policy {public int State,Flags,Gradient,Animation;}
 [StructLayout(LayoutKind.Sequential)] struct Data {public int Attribute;public IntPtr Pointer;public IntPtr Size;}
 [DllImport("user32.dll")] static extern int SetWindowCompositionAttribute(IntPtr h,ref Data d);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int a,ref int v,int s);
 public static readonly Color Key=Color.FromArgb(1,2,3);
 readonly Form host; Backdrop backdrop;
 public bool Active {get{return backdrop!=null&&!backdrop.IsDisposed;}}
 sealed class Backdrop:Form {
  public Backdrop(){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;BackColor=Color.Black;}
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000|0x80|0x20;return p;}}
  protected override void WndProc(ref Message m){if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}base.WndProc(ref m);}
 }
 public AcrylicSurface(Form f){host=f;host.LocationChanged+=Align;host.SizeChanged+=Align;host.VisibleChanged+=Align;host.Activated+=Align;host.FormClosed+=(s,e)=>Dispose();}
 public bool Apply(bool enabled,Color tint,double strength,bool sharp,bool light){
  if(!enabled||!host.IsHandleCreated){DisposeBackdrop();return false;}
  try{
   if(!SystemInformation.IsMenuAnimationEnabled&&SystemInformation.HighContrast){DisposeBackdrop();return false;}
   if(!Active){backdrop=new Backdrop();backdrop.Bounds=host.Bounds;backdrop.TopMost=host.TopMost;}
   int a=(int)Math.Round(255*Math.Max(.35,Math.Min(.88,strength*.76)));
   var policy=new Policy{State=4,Flags=2,Gradient=unchecked((int)((uint)a<<24|(uint)tint.B<<16|(uint)tint.G<<8|tint.R))};
   int size=Marshal.SizeOf(typeof(Policy));IntPtr ptr=Marshal.AllocHGlobal(size);bool ok;
   try{Marshal.StructureToPtr(policy,ptr,false);var data=new Data{Attribute=19,Pointer=ptr,Size=new IntPtr(size)};ok=SetWindowCompositionAttribute(backdrop.Handle,ref data)!=0;}finally{Marshal.FreeHGlobal(ptr);}
   if(!ok){DisposeBackdrop();return false;}
   int corner=sharp?1:2,dark=light?0:1;DwmSetWindowAttribute(backdrop.Handle,33,ref corner,4);DwmSetWindowAttribute(backdrop.Handle,20,ref dark,4);
   host.Opacity=1;host.TransparencyKey=Key;Align(null,EventArgs.Empty);return true;
  }catch{DisposeBackdrop();return false;}
 }
 void Align(object sender,EventArgs e){if(!Active||host.IsDisposed)return;try{if(!host.Visible){backdrop.Hide();return;}if(!backdrop.Visible)backdrop.Show();SetWindowPos(backdrop.Handle,host.Handle,host.Left,host.Top,host.Width,host.Height,0x0010|0x0200);}catch{}}
 void DisposeBackdrop(){if(!host.IsDisposed)host.TransparencyKey=Color.Empty;if(backdrop!=null){backdrop.Dispose();backdrop=null;}}
 public void Dispose(){DisposeBackdrop();}
}
