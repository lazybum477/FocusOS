using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

public partial class State {
 public bool Developer;
 public bool Blocking {get{return Guard&&!Developer;}}
 public int OwnedSounds {get{return Sounds|(Developer?TestSounds:0);}}
 public DateTime ActiveUntil {get{return Developer?TestUntil:Until;}}
 [System.Xml.Serialization.XmlIgnore] public int TestSounds;
 [System.Xml.Serialization.XmlIgnore] public DateTime TestUntil;
 public bool Resize(Job j,DateTime day,int duration){
  if(j.At<0||j.Seconds>0||j.Minutes==duration||j.At+duration>1440)return false;
  return Edit(j,day,new Plan{Automatic=j.Automatic,Name=j.Name,At=j.At,Minutes=duration},false);
 }
}
partial class Focus {
 static void SetupDeveloper(){
  Get<Button>("ToggleDev").Click+=delegate{
   if(!s.Developer){
    if(!Verify())return;
    if(MessageBox.Show(w,"Pause app and web restrictions until you switch developer mode off, including after restart?","Enable developer mode",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
   }
   if((s.Sounds&playing)==0&&playing!=0){player.Stop();player.Dispose();player=null;playing=0;}
   s.Developer=!s.Developer;s.TestUntil=DateTime.MinValue;s.TestSounds=0;
   if(s.ActiveUntil>DateTime.UtcNow)running=false;
   s.Record(s.Developer?"Developer mode enabled":"Developer mode disabled");Save();Draw();
  };
  Get<Button>("ResetDev").Click+=delegate{
   if(playing!=0&&(s.Sounds&playing)==0){player.Stop();player.Dispose();player=null;playing=0;}
   s.TestUntil=DateTime.MinValue;s.TestSounds=0;Draw();
  };
 }
 static void DevStatus(){
  Get<Button>("ToggleDev").Content=s.Developer?"Turn off developer mode":"Enable developer mode";
  Get<Button>("ResetDev").Visibility=s.Developer?Visibility.Visible:Visibility.Collapsed;
  Set("DevBalance",s.Developer?"∞  Test points     ·     "+s.Points+" earned points":"Developer mode is off");
 }
 static Grid nowMarker;
 static void UpdateNow(DateTime time){
  if(!weekly||nowMarker==null)return;
  double y=time.TimeOfDay.TotalMinutes;
  nowMarker.Margin=new Thickness(0,y-4,0,0);
 }
 static void MakeMarker(Grid day){
  nowMarker=new Grid{Height=8,VerticalAlignment=VerticalAlignment.Top,IsHitTestVisible=false};
  var color=Ink("#FF5367");
  nowMarker.Children.Add(new Border{Height=2,Background=color});
  nowMarker.Children.Add(new Border{Width=8,Height=8,CornerRadius=new CornerRadius(4),HorizontalAlignment=HorizontalAlignment.Left,Background=color});
  day.Children.Add(nowMarker);UpdateNow(DateTime.Now);
 }
 static int ResizeMinutes(int at,double bottom){
  return Math.Min(1440-at,Math.Max(5,Math.Min(180,5*(int)Math.Round((bottom-at)/5))));
 }
 static void Handle(Border block,TextBlock text,Job job,DateTime date,Grid day){
  if(date<s.Date||job.Seconds!=0)return;
  var panel=new Grid();block.Child=null;panel.Children.Add(text);block.Child=panel;
  var grip=new Border{Height=7,Background=Brushes.Transparent,VerticalAlignment=VerticalAlignment.Bottom,Cursor=Cursors.SizeNS,ToolTip="Drag to change duration",AllowDrop=true};
  grip.Child=new Border{Background=Ink("#ACBDE2"),Height=2,Width=22,CornerRadius=new CornerRadius(1),IsHitTestVisible=false};
  panel.Children.Add(grip);
  int duration=job.Minutes;double start=0;bool changed=false;
  var tip=new ToolTip{PlacementTarget=block,Placement=PlacementMode.Right,Background=Ink("#282440"),Foreground=Brushes.White,Padding=new Thickness(10),IsHitTestVisible=false};
  grip.MouseLeftButtonDown+=(o,e)=>{
   e.Handled=true;start=e.GetPosition(day).Y;changed=false;grip.CaptureMouse();Panel.SetZIndex((Grid)block.Parent,5);
  };
  grip.MouseMove+=(o,e)=>{
   if(!grip.IsMouseCaptured)return;
   e.Handled=true;double y=e.GetPosition(day).Y;
   if(!changed&&Math.Abs(y-start)<3)return;
   changed=true;
   duration=ResizeMinutes(job.At,y);
   block.Height=Math.Max(20,duration-1);
   string range=Time(job.At)+" – "+Time(job.At+duration);
   text.Text=range+"\n"+job.Name;text.TextWrapping=TextWrapping.Wrap;
   tip.Content=range+"   ·   "+duration+" min";tip.IsOpen=true;
   var sc=Get<ScrollViewer>("Hours");double pos=e.GetPosition(sc).Y;
   if(pos<22)sc.ScrollToVerticalOffset(sc.VerticalOffset-6);
   if(pos>sc.ActualHeight-22)sc.ScrollToVerticalOffset(sc.VerticalOffset+6);
  };
  grip.LostMouseCapture+=delegate{tip.IsOpen=false;};
  grip.MouseLeftButtonUp+=(o,e)=>{
   e.Handled=true;if(!grip.IsMouseCaptured)return;
   grip.ReleaseMouseCapture();
   if(!changed){Planner(date,job);return;}
   if(s.Resize(job,date,duration))Save();
   Draw();
  };
 }
 static void TestTools(){
  if(!Selection(870,900).Equals(Tuple.Create(870,30))||!Selection(900,870).Equals(Tuple.Create(870,30))||
     !Selection(1410,1450).Equals(Tuple.Create(1410,30))||Selection(60,360).Item2!=180||
     !Selection(31,59).Equals(Tuple.Create(30,30)))throw new Exception("Week range");
  var state=new State{Guard=true,Developer=true,Points=12};
  if(state.Blocking||!state.Spend(10,30,DateTime.UtcNow)||state.Points!=12||state.Until!=DateTime.MinValue)throw new Exception("Test wallet");
  using(var stream=new System.IO.MemoryStream()){
   xml.Serialize(stream,state);stream.Position=0;state=(State)xml.Deserialize(stream);
  }
  if(!state.Developer||state.ActiveUntil!=DateTime.MinValue)throw new Exception("Developer persistence");
  state.Developer=false;if(!state.Blocking)throw new Exception("Restore");
  state.Schedule(new Plan{Name="Read",Start=state.Date,Repeat=1,At=870,Minutes=15});
  if(!state.Resize(state.Jobs[0],state.Date,ResizeMinutes(870,900))||state.Jobs[0].Minutes!=30||state.On(state.Date.AddDays(1))[0].Minutes!=15)throw new Exception("Resize");
 }
}


