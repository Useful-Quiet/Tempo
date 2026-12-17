using System;
using System.Drawing;

// Deterministic placement decisions only: interactive Explorer/Win+D is an
// installed-app acceptance gate, not something the hosted runner can prove.
static class DesktopRegression {
 static int count;
 static void Check(bool result,string name){if(!result)throw new Exception(name);count++;}
 static DesktopPlacement.Action Decide(bool desktop=true,bool hidden=false,bool modal=false,bool shell=true,bool desktopForeground=false,bool visible=true,bool minimized=false,bool widgetForeground=false,bool pending=false){
  return DesktopPlacement.Decide(desktop,hidden,modal,shell,desktopForeground,visible,minimized,widgetForeground,pending);
 }
 static void Main(){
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
  Console.WriteLine("Passed "+count+" desktop placement regression checks.");
 }
}
