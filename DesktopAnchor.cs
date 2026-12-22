using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

// Keep Tempo's HWND top-level: Explorer can restart without destroying it or
// changing its DPI context. The desktop icon host is a z-order reference only.
internal static class DesktopPlacement {
 internal static readonly IntPtr Top=IntPtr.Zero;
 internal enum Action { None, Anchor, RestoreAndAnchor, RaiseFloating }
 internal static bool ReadMode(string value){return value!="floating";}
 internal static string WriteMode(bool desktop){return desktop?"desktop":"floating";}
 internal static Action Decide(bool desktop,bool hidden,bool modal,bool shellAvailable,bool desktopForeground,bool visible,bool minimized,bool widgetForeground,bool pending){
  if(hidden||modal)return Action.None;
  if(!desktop)return pending&&visible&&!minimized?Action.RaiseFloating:Action.None;
  if(!shellAvailable)return Action.None;
  if(!visible||minimized)return desktopForeground?Action.RestoreAndAnchor:Action.None;
  if(widgetForeground&&!pending)return Action.None;
  return Action.Anchor;
 }
 // HWND_TOP is used only when the desktop is at the top of the ordinary
 // (non-topmost) band; never inherit another window's topmost state.
 internal static IntPtr InsertAfter(IntPtr predecessor,bool predecessorTopmost){
  return predecessorTopmost?Top:predecessor;
 }
 internal static Rectangle RememberBounds(Rectangle previous,Rectangle current,bool normal){
  return normal&&current.Width>=320&&current.Height>=420?current:previous;
 }
}

internal sealed class DesktopAnchor {
 const uint GW_HWNDPREV=3,GA_ROOT=2;
 const int GWL_EXSTYLE=-20,WS_EX_TOPMOST=8;
 const uint PlaceFlags=0x0001|0x0002|0x0010|0x0200; // NOSIZE, NOMOVE, NOACTIVATE, NOOWNERZORDER
 const int SW_SHOWNOACTIVATE=4;
 [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hwnd,uint flags);
 [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd,uint cmd);
 [DllImport("user32.dll")] static extern bool IsWindow(IntPtr hwnd);
 [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr hwnd);
 [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr hwnd);
 [DllImport("user32.dll")] internal static extern bool IsWindowEnabled(IntPtr hwnd);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,StringBuilder name,int capacity);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string name);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint processId);
 [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetWindowLong(IntPtr hwnd,int index);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int width,int height,uint flags);
 [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd,int command);
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd,int attribute,out int value,int size);
 delegate bool EnumProc(IntPtr hwnd,IntPtr arg);
 [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc callback,IntPtr arg);
 IntPtr host;
 static string ClassOf(IntPtr hwnd){var name=new StringBuilder(128);return GetClassName(hwnd,name,name.Capacity)>0?name.ToString():"";}
 static uint ProcessOf(IntPtr hwnd){uint pid;GetWindowThreadProcessId(hwnd,out pid);return pid;}
 static bool IsDesktopHost(IntPtr hwnd,uint shellPid){
  if(hwnd==IntPtr.Zero||!IsWindow(hwnd)||!IsWindowVisible(hwnd)||IsIconic(hwnd)||ProcessOf(hwnd)!=shellPid)return false;
  string cls=ClassOf(hwnd);
  return (cls=="Progman"||cls=="WorkerW")&&FindWindowEx(hwnd,IntPtr.Zero,"SHELLDLL_DefView",null)!=IntPtr.Zero;
 }
 internal bool Discover(){
  IntPtr shell=GetShellWindow();
  if(shell==IntPtr.Zero||!IsWindow(shell)){host=IntPtr.Zero;return false;}
  uint pid=ProcessOf(shell);
  if(pid==0){host=IntPtr.Zero;return false;}
  if(IsDesktopHost(host,pid))return true;
  host=IntPtr.Zero;
  if(IsDesktopHost(shell,pid)){host=shell;return true;}
  EnumWindows(delegate(IntPtr hwnd,IntPtr unused){
   if(IsDesktopHost(hwnd,pid)){host=hwnd;return false;}return true;
  },IntPtr.Zero);
  return host!=IntPtr.Zero;
 }
 internal bool DesktopForeground(){
  if(host==IntPtr.Zero)return false;
  IntPtr fg=GetForegroundWindow();
  if(fg==IntPtr.Zero)return false;
  IntPtr root=GetAncestor(fg,GA_ROOT);
  IntPtr shell=GetShellWindow();
  return root==host||(shell!=IntPtr.Zero&&root==shell);
 }
 internal static bool WidgetForeground(IntPtr widget){return GetForegroundWindow()==widget;}
 internal static bool Cloaked(IntPtr widget){
  try{int value;return DwmGetWindowAttribute(widget,14,out value,4)==0&&value!=0;}catch{return false;}
 }
 internal bool Anchor(IntPtr widget,bool restore){
  if(!Discover()||Cloaked(widget))return false;
  if(restore){
   if(!DesktopForeground())return false;
   ShowWindow(widget,SW_SHOWNOACTIVATE);
   if(!IsWindowVisible(widget)||IsIconic(widget))return false;
  }
  // The immediately preceding top-level HWND is above the icon host.
  // The widget stays beneath ordinary windows and above the desktop itself.
  IntPtr previous=GetWindow(host,GW_HWNDPREV);
  if(previous==widget)return true;
  // Avoid rotating widgets already in the contiguous desktop widget band.
  if(WidgetContext.Current!=null){IntPtr peer=previous;while(peer!=IntPtr.Zero&&WidgetContext.Current.DesktopWindow(peer)){if(peer==widget)return true;peer=GetWindow(peer,GW_HWNDPREV);}}
  if(previous!=IntPtr.Zero&&!IsWindow(previous))return false;
  bool topmost=previous!=IntPtr.Zero&&(GetWindowLong(previous,GWL_EXSTYLE)&WS_EX_TOPMOST)!=0;
  return SetWindowPos(widget,DesktopPlacement.InsertAfter(previous,topmost),0,0,0,0,PlaceFlags);
 }
 internal static bool RaiseFloating(IntPtr widget){
  return SetWindowPos(widget,DesktopPlacement.Top,0,0,0,0,PlaceFlags);
 }
}

partial class Tempo {
 readonly DesktopAnchor desktopAnchor=new DesktopAnchor();
 readonly Timer desktopTimer=new Timer();
 bool desktopMode=true,widgetHidden,desktopApplyPending;
 string desktopStatus="Desktop mode";
 Rectangle lastWidgetBounds;
 protected override bool ShowWithoutActivation{get{return desktopMode;}}
 void InitDesktopMode(){
  desktopMode=DesktopPlacement.ReadMode(Get("placement","desktop"));
  lastWidgetBounds=Bounds;
 }
 void StartDesktopPlacement(){
  desktopTimer.Interval=1000;
  desktopTimer.Tick+=(s,e)=>{RecoverDisplay();UpdateDesktopPlacement();SyncDecoration();};
  desktopApplyPending=desktopMode;
  UpdateDesktopPlacement();
  desktopTimer.Start();
 }
 void CaptureWidgetBounds(){
  if(ready&&!changingDisplay&&(movingWidget||displaySignature==DisplaySignature())&&WindowState==FormWindowState.Normal&&!widgetHidden){lastWidgetBounds=DesktopPlacement.RememberBounds(lastWidgetBounds,Bounds,true);RememberDisplay(Screen.FromRectangle(lastWidgetBounds));}
 }
 void SetDesktopMode(bool value){
  if(desktopMode==value)return;
  desktopMode=value;desktopApplyPending=true;
  desktopStatus=value?"Waiting for desktop":"Floating mode";
  BuildMenu();QueueSave();UpdateDesktopPlacement();Invalidate();
 }
 internal void HideWidget(){CaptureWidgetBounds();widgetHidden=true;Profile.Hidden=true;Hide();SavePrefs();}
 internal void RestoreHidden(){widgetHidden=true;Hide();}
 internal void RevealWidget(){
  widgetHidden=false;Profile.Hidden=false;SavePrefs();
  if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
  Show();Activate();
  // Tray reveal is intentional; let the user interact before re-anchoring.
  desktopApplyPending=false;
 }
 void UpdateDesktopPlacement(){
  if(!ready||IsDisposed||Disposing||!IsHandleCreated||widgetHidden)return;
  IntPtr hwnd=Handle;
  bool modal=!DesktopAnchor.IsWindowEnabled(hwnd)||(menu!=null&&menu.Visible)||DesktopAnchor.Cloaked(hwnd);
  bool shell=desktopMode&&!modal&&desktopAnchor.Discover();
  var action=DesktopPlacement.Decide(desktopMode,widgetHidden,modal,shell,shell&&desktopAnchor.DesktopForeground(),
   DesktopAnchor.IsWindowVisible(hwnd),DesktopAnchor.IsIconic(hwnd),DesktopAnchor.WidgetForeground(hwnd),desktopApplyPending);
  if(modal)return;
  if(!desktopMode){
   desktopStatus="Floating mode";
   if(action==DesktopPlacement.Action.RaiseFloating&&DesktopAnchor.RaiseFloating(hwnd))desktopApplyPending=false;
   return;
  }
  if(!shell){desktopStatus="Desktop unavailable | floating";return;}
  if(action==DesktopPlacement.Action.Anchor||action==DesktopPlacement.Action.RestoreAndAnchor){
   if(desktopAnchor.Anchor(hwnd,action==DesktopPlacement.Action.RestoreAndAnchor)){
    desktopStatus="Desktop mode active";desktopApplyPending=false;
   }else desktopStatus="Desktop unavailable | floating";
  }
 }
}
