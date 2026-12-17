using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Collections.Generic;

public partial class State {
 public bool Reminders=true,AutoStart,TaskDefaultsMigrated;
 public void ImportTaskDefaults(){
  if(TaskDefaultsMigrated)return;
  if(AutoStart){
   foreach(var j in Jobs)if(j.At>=0)j.Automatic=true;
   foreach(var p in Plans)if(p.At>=0)p.Automatic=true;
  }
  TaskDefaultsMigrated=true;
 }
 public bool DueNow(Job j,DateTime now){
  int minute=now.Hour*60+now.Minute;
  if(j.SnoozeUntil!=default(DateTime))return now.Date==Date&&!j.Done&&now.ToUniversalTime()>=j.SnoozeUntil;
  return now.Date==Date&&j.At>=0&&j.At!=j.NotifiedAt&&j.Seconds==0&&minute>=j.At&&minute<j.At+j.Minutes;
 }
 public bool CanAuto(Job j,DateTime now,bool busy){
  return j.Automatic&&j.SnoozeUntil==default(DateTime)&&!busy&&ActiveUntil<=now.ToUniversalTime()&&DueNow(j,now)&&now.Hour*60+now.Minute==j.At;
 }
}
partial class Focus {
 static Border Shell(Window d,UIElement child){
  d.WindowStyle=WindowStyle.None;d.ResizeMode=ResizeMode.NoResize;d.AllowsTransparency=true;
  d.Background=Brushes.Transparent;d.Foreground=Brushes.White;d.ShowInTaskbar=false;
  d.Resources.MergedDictionaries.Add(w.Resources);
  var box=new Border{Child=child,Background=Ink("#131720"),CornerRadius=new CornerRadius(18),BorderBrush=Ink("#41485B"),BorderThickness=new Thickness(1)};
  d.Content=box;return box;
 }
 static Button CloseIcon(Action action){
  var b=ControlButton("×",action,"#282F3E");b.FontSize=21;b.Width=34;b.Height=34;
  b.Padding=new Thickness(0);b.ToolTip="Close";System.Windows.Automation.AutomationProperties.SetName(b,"Close");return b;
 }
 static void StyledDialog(Window d){
  var child=(UIElement)d.Content;d.Content=null;
  var stack=new DockPanel();
  var head=new DockPanel{Margin=new Thickness(20,16,16,0)};
  var close=CloseIcon(d.Close);DockPanel.SetDock(close,Dock.Right);head.Children.Add(close);
  var title=Caption(d.Title,21,"#FFFFFF");title.FontWeight=FontWeights.SemiBold;
  title.MouseLeftButtonDown+=delegate{d.DragMove();};head.Children.Add(title);
  DockPanel.SetDock(head,Dock.Top);stack.Children.Add(head);stack.Children.Add(child);Shell(d,stack);
  d.PreviewKeyDown+=(o,e)=>{if(e.Key==Key.Escape)d.Close();};
 }
 static Window notices;
 static StackPanel cards;
 static void SetupReminders(){
  var enabled=Get<CheckBox>("Alerts");var auto=Get<CheckBox>("AutoStart");
  enabled.IsChecked=s.Reminders;auto.IsChecked=s.AutoStart;
  enabled.Click+=delegate{s.Reminders=enabled.IsChecked==true;if(!s.Reminders&&cards!=null)foreach(var card in cards.Children.OfType<Border>().Where(c=>c.Tag is Job).ToArray())Dismiss(card);Save();};
  auto.Click+=delegate{s.AutoStart=auto.IsChecked==true;Save();};
  w.Closed+=delegate{if(notices!=null)notices.Close();};
 }
 static void OpenTimer(Job j){
  if(!s.Jobs.Contains(j)||j.Done||s.ActiveUntil>DateTime.UtcNow)return;
  current=j;j.SnoozeUntil=default(DateTime);running=true;
  Get<TabControl>("Pages").SelectedIndex=0;Get<ScrollViewer>("Scroll").ScrollToTop();
  if(w.WindowState==WindowState.Minimized)w.WindowState=WindowState.Normal;
  w.Activate();Save();Draw();
 }
 static Border Notice(Job j,bool started,Action dismiss){
  int at=j.At;
  var panel=new StackPanel{Margin=new Thickness(16,10,16,10)};
  var header=new DockPanel();
  var x=CloseIcon(dismiss);DockPanel.SetDock(x,Dock.Right);header.Children.Add(x);
  var status=Caption(started?"FOCUSOS    •    TIMER STARTED":"FOCUSOS    •    TIME TO FOCUS",12,"#B6A9FF");
  status.FontWeight=FontWeights.Bold;header.Children.Add(status);panel.Children.Add(header);
  var name=Caption(j.Name,20,"#FFFFFF");name.FontWeight=FontWeights.SemiBold;panel.Children.Add(name);
  var sub=Caption(Time(at)+" – "+Time((at+j.Minutes)%1440)+"    ·    "+j.Minutes+" min");
  sub.Margin=new Thickness(0,4,0,12);panel.Children.Add(sub);
  Action go=delegate{
   if(!s.Jobs.Contains(j)||j.Done||j.At!=at){dismiss();return;}
   if(s.ActiveUntil>DateTime.UtcNow){sub.Text="Start focus when your pass ends.";return;}
   OpenTimer(j);dismiss();
  };
  var action=ControlButton(started?"View timer":"Start focus",go,"#7058E8");
  var actions=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
  var snooze=ControlButton("Snooze 5 min",delegate{
   if(s.Jobs.Contains(j)&&!j.Done&&j.At==at){
    if(current==j)running=false;
    j.SnoozeUntil=DateTime.UtcNow.AddMinutes(5);Save();Refresh();
   }
   dismiss();
  });
  snooze.Margin=new Thickness(0,0,6,0);actions.Children.Add(snooze);actions.Children.Add(action);panel.Children.Add(actions);
  var card=new Border{Child=panel,Tag=j,Cursor=Cursors.Hand,Background=Brushes.Transparent};
  card.MouseLeftButtonUp+=(o,e)=>{e.Handled=true;go();};
  return card;
 }
 static void ShowCard(Border card){
  if(notices==null){
   cards=new StackPanel();
   var area=SystemParameters.WorkArea;
   var popup=new Window{Title="FocusOS reminder",Topmost=true,ShowActivated=false,Width=Math.Min(360,area.Width-20),MaxHeight=area.Height-40,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.Manual};
   notices=popup;
   Shell(popup,new ScrollViewer{Content=cards,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
   popup.Left=area.Right-popup.Width-16;popup.Top=area.Bottom-200;
   popup.SizeChanged+=delegate{popup.Top=area.Bottom-popup.ActualHeight-16;};
   popup.Closed+=delegate{notices=null;cards=null;};
  }
  cards.Children.Add(card);
  if(!notices.IsVisible)notices.Show();
 }
 static void Notify(Job j,bool started){
  Border card=null;card=Notice(j,started,delegate{Dismiss(card);});
  card.DataContext=Tuple.Create(j.At,DateTime.UtcNow.AddMinutes(5));ShowCard(card);
 }
 static void Dismiss(Border b){
  if(cards==null)return;
  cards.Children.Remove(b);
  if(cards.Children.Count==0)notices.Close();
 }
 static void Remind(DateTime now){
  int minute=now.Hour*60+now.Minute;
  if(cards!=null)foreach(var card in cards.Children.OfType<Border>().ToArray()){
   if(card.Tag is DateTime){if((DateTime)card.Tag!=now.Date||!s.NeedsReflection(now.Date))Dismiss(card);continue;}
   var job=(Job)card.Tag;var shown=(Tuple<int,DateTime>)card.DataContext;
   if(!s.Jobs.Contains(job)||job.Done||job.At!=shown.Item1||(minute>=job.At+job.Minutes&&DateTime.UtcNow>=shown.Item2))Dismiss(card);
  }
  if(pass)return;
  bool dirty=false;
  foreach(var j in s.Jobs){
   if(!s.DueNow(j,now))continue;
   bool start=s.CanAuto(j,now,running||idle);
   bool snoozed=j.SnoozeUntil!=default(DateTime);
   if(!s.Reminders&&!start&&!snoozed&&!j.Automatic)continue;
   j.SnoozeUntil=default(DateTime);j.NotifiedAt=j.At;dirty=true;
   if(start){current=j;j.SnoozeUntil=default(DateTime);running=true;Draw();}
   if((s.Reminders||snoozed)&&(!running||current!=j||start))Notify(j,start);
  }
  if(dirty)Save();
 }
 static void ReminderPreview(){
  var j=new Job{Name="Study mathematics",At=870,Minutes=30};
  var popup=new Window();var root=Shell(popup,Notice(j,false,delegate{}));
  root.Measure(new Size(360,600));root.Arrange(new Rect(0,0,360,root.DesiredSize.Height));root.UpdateLayout();
  var image=new System.Windows.Media.Imaging.RenderTargetBitmap(360,(int)root.ActualHeight+1,96,96,PixelFormats.Pbgra32);
  image.Render(root);
  var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(image));
  using(var stream=System.IO.File.Create("reminder-preview.png"))encoder.Save(stream);
 }
 static void TestReminders(){
  var a=new State{AutoStart=true};var t=a.Date.AddHours(14).AddMinutes(30);
  var j=new Job{At=870,Minutes=30,Automatic=true};
  if(a.DueNow(j,t.AddSeconds(-1))||!a.CanAuto(j,t,false)||a.CanAuto(j,t,true)||a.CanAuto(j,t.AddMinutes(1),false)||a.DueNow(j,t.AddMinutes(30)))throw new Exception("Reminder timing");
  j.NotifiedAt=j.At;if(a.DueNow(j,t))throw new Exception("Duplicate reminder");
  j.At=875;if(!a.DueNow(j,t.AddMinutes(5)))throw new Exception("Rescheduled");
  j.Automatic=false;if(a.CanAuto(j,t.AddMinutes(5),false))throw new Exception("Manual task");
  j.Automatic=true;j.Seconds=10;j.SnoozeUntil=t.ToUniversalTime().AddMinutes(5);
  if(a.DueNow(j,t.AddSeconds(299))||!a.DueNow(j,t.AddMinutes(5))||a.CanAuto(j,t.AddMinutes(5),false))throw new Exception("Snooze");
  j.SnoozeUntil=default(DateTime);j.Seconds=0;
  a.Until=t.ToUniversalTime().AddHours(1);if(a.CanAuto(j,t.AddMinutes(5),false))throw new Exception("Pass");
 }
}





