using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Tempo {
 static readonly string subscriptionDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Tempo");
 static List<CalendarSubscription> subscriptions=new List<CalendarSubscription>();
 static readonly Dictionary<string,DateTime> subscriptionNext=new Dictionary<string,DateTime>();
 static readonly Dictionary<string,Tuple<DateTime,DateTime>> subscriptionRanges=new Dictionary<string,Tuple<DateTime,DateTime>>();
 static readonly Dictionary<string,string> subscriptionStatus=new Dictionary<string,string>();
 static readonly HashSet<string> subscriptionBusy=new HashSet<string>();
 static bool subscriptionsUnavailable;
 static readonly Color SubscriptionDefault=Color.FromArgb(155,180,125);
 void LoadSubscriptions(){
  try{subscriptions=SubscriptionStore.Read(subscriptionDir);foreach(var f in subscriptions)subscriptionStatus[f.Id]=f.Snapshot==null?"Not synced":"Cached | "+f.Snapshot.LastSync.ToString("MMM d, h:mm tt");}
  catch{subscriptionsUnavailable=true;}
 }
 bool SaveSubscriptions(){
  if(subscriptionsUnavailable){MessageBox.Show(this,"Subscription storage could not be read. Existing data was not changed.","Tempo");return false;}
  try{SubscriptionStore.Save(subscriptionDir,subscriptions);InvalidateWidgets();return true;}
  catch{MessageBox.Show(this,"Subscription settings could not be saved. Existing data was kept.","Tempo");return false;}
 }
 CalendarSubscription FindSubscription(string id){return subscriptions.FirstOrDefault(f=>f.Id==id);}
 List<CloudCalendar> AllCalendars(){
  return calendars.Concat(subscriptions.Select(f=>new CloudCalendar{Id=f.Id,Name=f.Name,Argb=SubscriptionDefault.ToArgb()})).ToList();
 }
 bool CalendarVisible(string id){var f=FindSubscription(id);return Profile.Visible(id,f!=null?!f.Hidden:cloudPrefs.Visible(id));}
 Color CalendarColor(string id,Color original){var f=FindSubscription(id);return f!=null?Color.FromArgb(f.Argb):cloudPrefs.ColorFor(id,original);}
 bool SetCalendarVisibility(string id,bool visible){
  bool prior;bool had=Profile.Visibility.TryGetValue(id,out prior);Profile.Visibility[id]=visible;
  if(WidgetContext.Current.Save()){Invalidate();return true;}
  if(had)Profile.Visibility[id]=prior;else Profile.Visibility.Remove(id);return false;
 }
 bool SetCalendarColor(string id,Color value){
  var f=FindSubscription(id);if(f==null){cloudPrefs.Colors[id]=value.ToArgb();SaveCloudPreferences();return true;}
  int old=f.Argb;f.Argb=value.ToArgb();if(SaveSubscriptions())return true;f.Argb=old;return false;
 }
 bool ResetCalendarColor(string id){if(FindSubscription(id)!=null)return SetCalendarColor(id,SubscriptionDefault);cloudPrefs.Colors.Remove(id);SaveCloudPreferences();return true;}
 string CalendarStatus(){
  if(subscriptionsUnavailable)return "Subscription storage unavailable";
  if(subscriptions.Count==0)return ICloud.Configured?syncStatus:"Sample data  |  iCloud not connected";
  int failures=subscriptions.Count(f=>GetSubscriptionStatus(f).StartsWith("Refresh failed")||GetSubscriptionStatus(f).StartsWith("Offline"));
  if(failures>0)return failures+" calendar link"+(failures==1?" needs attention":"s need attention");
  if(subscriptionBusy.Count>0)return "Refreshing calendar links...";
  return ICloud.Configured?syncStatus+" | "+subscriptions.Count+" links":subscriptions.Count+" calendar link"+(subscriptions.Count==1?"":"s");
 }
 string GetSubscriptionStatus(CalendarSubscription f){string value;return subscriptionStatus.TryGetValue(f.Id,out value)?value:"Not synced";}
 void SyncSubscriptions(bool force){
  if(subscriptionsUnavailable||WidgetContext.Current==null)return;
  var range=WidgetContext.Current.Horizon();var start=range.Item1;var end=range.Item2;
  foreach(var f in subscriptions.ToArray()){
   DateTime due;Tuple<DateTime,DateTime> lastRange;bool newRange=!subscriptionRanges.TryGetValue(f.Id,out lastRange)||!WidgetStore.Covers(lastRange.Item1,lastRange.Item2,range);
   if(force||newRange||!subscriptionNext.TryGetValue(f.Id,out due)||DateTime.Now>=due)RefreshSubscription(f,start,end);
  }
 }
 async void RefreshSubscription(CalendarSubscription feed,DateTime start,DateTime end){
  if(!subscriptions.Contains(feed)||!subscriptionBusy.Add(feed.Id))return;
  subscriptionRanges[feed.Id]=Tuple.Create(start,end);subscriptionStatus[feed.Id]="Refreshing...";InvalidateWidgets();
  string url=feed.Url;var copy=new CalendarSubscription{Id=feed.Id,Name=feed.Name,Argb=feed.Argb,Url=url};
  try{
   var result=await Task.Run(()=>SubscriptionCalendar.Parse(SubscriptionDownload.Fetch(url),copy,start,end));
   if(WidgetContext.Current==null||!subscriptions.Contains(feed)||feed.Url!=url)return;
   var old=feed.Snapshot;feed.Snapshot=result;
   try{SubscriptionStore.Save(subscriptionDir,subscriptions);subscriptionStatus[feed.Id]="Synced | "+result.LastSync.ToString("MMM d, h:mm tt");}
   catch{feed.Snapshot=old;subscriptionStatus[feed.Id]="Refresh failed | cache could not be saved";}
  }catch{
   if(WidgetContext.Current!=null&&subscriptions.Contains(feed))subscriptionStatus[feed.Id]=feed.Snapshot==null?"Refresh failed | check calendar link":"Offline | "+feed.Snapshot.LastSync.ToString("MMM d, h:mm tt");
  }finally{
   subscriptionBusy.Remove(feed.Id);if(WidgetContext.Current!=null&&subscriptions.Contains(feed)){subscriptionNext[feed.Id]=DateTime.Now.AddMinutes(5);InvalidateWidgets();}
  }
 }
 void RefreshSubscription(CalendarSubscription feed){
  var range=WidgetContext.Current.Horizon();RefreshSubscription(feed,range.Item1,range.Item2);
 }
 void AddSubscription(IWin32Window owner){
  if(subscriptions.Count>=SubscriptionStore.MaxFeeds){MessageBox.Show(owner,"Tempo supports up to eight subscriptions.","Tempo");return;}
  using(var dialog=new StyledDialog(this,"Add calendar link",388,300)){
   dialog.AddLabel("Calendar name",16,48,356);var name=dialog.Input(16,74,356,false);name.MaxLength=80;name.AccessibleName="Calendar name";
   dialog.AddLabel("Private ICS / webcal link",16,122,356);var url=dialog.Input(16,148,356,true);url.MaxLength=4096;url.AccessibleName="Calendar subscription link";
   dialog.AddLabel("Read-only • link stored encrypted",16,196,356);
   dialog.AddLabel("Only add links you are allowed to publish.",16,222,356);
   var add=dialog.MakeButton("Add calendar",218,248,154,36,accent);dialog.Controls.Add(add);dialog.AcceptButton=add;
   add.Click+=(a,b)=>{
    string title=name.Text.Trim(),link;
    if(title.Length==0){MessageBox.Show(dialog,"Enter a calendar name.","Tempo");return;}
    try{link=SubscriptionDownload.Normalize(url.Text).AbsoluteUri;}catch{MessageBox.Show(dialog,"Enter a valid public HTTPS or webcal calendar link.","Tempo");return;}
    if(subscriptions.Any(f=>f.Url==link)){MessageBox.Show(dialog,"That link is already subscribed.","Tempo");return;}
    var feed=new CalendarSubscription{Id="ics:"+Guid.NewGuid().ToString("N"),Name=title,Url=link,Argb=SubscriptionDefault.ToArgb()};
    subscriptions.Add(feed);if(!SaveSubscriptions()){subscriptions.Remove(feed);return;}url.Clear();dialog.DialogResult=DialogResult.OK;RefreshSubscription(feed);
   };dialog.ShowDialog(owner);
  }
 }
 void RenameSubscription(IWin32Window owner,CalendarSubscription feed){
  using(var dialog=new StyledDialog(this,"Rename calendar",388,172)){
   dialog.AddLabel("Calendar name",16,48,356);var name=dialog.Input(16,75,356,false);name.MaxLength=80;name.Text=feed.Name;name.AccessibleName="Calendar name";
   var save=dialog.MakeButton("Save",248,125,124,32,accent);dialog.Controls.Add(save);dialog.AcceptButton=save;
   save.Click+=(a,b)=>{string value=name.Text.Trim();if(value.Length==0)return;string old=feed.Name;feed.Name=value;if(SaveSubscriptions())dialog.DialogResult=DialogResult.OK;else feed.Name=old;};
   dialog.ShowDialog(owner);
  }
 }
 void ManageSubscriptions(){
  using(var dialog=new StyledDialog(this,"Calendar subscriptions",432,440)){
   dialog.AddLabel("Read-only links • refresh every 5 minutes",16,47,400);
   var add=dialog.MakeButton("Add calendar link",16,80,400,36,accent);dialog.Controls.Add(add);
   var list=new FlowLayoutPanel{Bounds=new Rectangle(16,128,400,262),FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,BackColor=panel};dialog.Controls.Add(list);
   var statusLabels=new Dictionary<string,Label>();
   Action rebuild=null;rebuild=()=>{
    foreach(Control control in list.Controls.Cast<Control>().ToArray())control.Dispose();list.Controls.Clear();statusLabels.Clear();
    if(subscriptionsUnavailable){var empty=new Label{Text="Subscription storage unavailable.\nExisting data has been preserved.",ForeColor=fg,BackColor=panel,AutoSize=true,Font=normal};dialog.ScaleNew(empty);list.Controls.Add(empty);return;}
    if(subscriptions.Count==0){var empty=new Label{Text="No subscriptions yet.",ForeColor=dim,BackColor=panel,AutoSize=true,Font=normal};dialog.ScaleNew(empty);list.Controls.Add(empty);return;}
    foreach(var feed in subscriptions){
     var row=new Panel{Width=376,Height=86,BackColor=card,Font=normal,Margin=new Padding(0,0,0,6)};
     var name=new Label{Text=feed.Name,Bounds=new Rectangle(10,6,350,22),AutoEllipsis=true,ForeColor=fg,BackColor=card};
     var state=new Label{Text=GetSubscriptionStatus(feed),Bounds=new Rectangle(10,30,350,20),AutoEllipsis=true,ForeColor=dim,BackColor=card};statusLabels[feed.Id]=state;
     var rename=dialog.MakeButton("Rename",10,54,108,26,line);var refresh=dialog.MakeButton("Refresh",128,54,108,26,line);var remove=dialog.MakeButton("Remove",246,54,120,26,line);rename.BackColor=refresh.BackColor=remove.BackColor=card;
     rename.Click+=(a,b)=>{RenameSubscription(dialog,feed);name.Text=feed.Name;};refresh.Click+=(a,b)=>{RefreshSubscription(feed);state.Text=GetSubscriptionStatus(feed);};
     remove.Click+=(a,b)=>{if(MessageBox.Show(dialog,"Remove this calendar link and its cached events?","Tempo",MessageBoxButtons.YesNo)==DialogResult.Yes){int i=subscriptions.IndexOf(feed);subscriptions.Remove(feed);if(SaveSubscriptions()){subscriptionNext.Remove(feed.Id);subscriptionRanges.Remove(feed.Id);subscriptionStatus.Remove(feed.Id);rebuild();}else subscriptions.Insert(i,feed);}};
     row.Controls.AddRange(new Control[]{name,state,rename,refresh,remove});dialog.ScaleNew(row);list.Controls.Add(row);
    }
   };
   // Rebuild only on explicit changes; timer updates status labels without disturbing keyboard focus.
   add.Enabled=!subscriptionsUnavailable;add.Click+=(a,b)=>{AddSubscription(dialog);rebuild();};
   using(var timer=new Timer{Interval=500}){timer.Tick+=(a,b)=>{if(statusLabels.Count!=subscriptions.Count){rebuild();return;}foreach(var feed in subscriptions){Label label;if(statusLabels.TryGetValue(feed.Id,out label))label.Text=GetSubscriptionStatus(feed);}};rebuild();timer.Start();dialog.ShowDialog(this);timer.Stop();}
  }
 }
}
