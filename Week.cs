using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Collections.Generic;
partial class Focus {
 static void WeekPreview(DateTime first){
  month=first;weekly=true;
  s.Schedule(new Plan{Start=first,Name="Reading",Minutes=30,Repeat=1});
  s.Schedule(new Plan{Start=first.AddDays(1),Name="Biology",Minutes=60,At=600});
  s.Schedule(new Plan{Start=first.AddDays(3),Name="Write essay",Minutes=90,At=510});
  s.Update(first);Get<TabControl>("Pages").SelectedIndex=2;Draw();UpdateNow(first.AddHours(10).AddMinutes(20));if(nowMarker==null||nowMarker.Margin.Top!=616)throw new Exception("Time marker");
  var root=(Grid)w.Content;
  root.Measure(new Size(1100,820));root.Arrange(new Rect(0,0,1100,820));root.UpdateLayout();
  Get<ScrollViewer>("Hours").ScrollToVerticalOffset(420);root.UpdateLayout();
  var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(1100,820,96,96,PixelFormats.Pbgra32);
  root.Background=w.Background;root.UpdateLayout();bmp.Render(root);
  var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
  using(var file=System.IO.File.Create("week-preview.png"))png.Save(file);
 }
 static bool weekly;
 static int grab;
 static string Prefix(int at){return at<0?"":Time(at)+"  ";}
 static int Slot(double y){return Math.Max(0,Math.Min(1425,15*(int)Math.Round(y/15)));}
 static void Ghost(DragEventArgs e,int at){
  var layer=Get<Canvas>("Ghost");var point=e.GetPosition(layer);
  if(layer.Children.Count==0){
   var label=Caption("",14,"#FFFFFF");label.FontWeight=FontWeights.SemiBold;
   layer.Children.Add(new Border{Background=Ink("#7256DC"),CornerRadius=new CornerRadius(8),Padding=new Thickness(12,8,12,8),Width=180,Opacity=.94,Child=label});
  }
  var box=(Border)layer.Children[0];
  ((TextBlock)box.Child).Text=dragJob.Name+"\n"+(at<0?"Anytime":Time(at))+"   ·   "+dragJob.Minutes+" min";
  Canvas.SetLeft(box,Math.Max(0,Math.Min(layer.ActualWidth-182,point.X+14)));
  Canvas.SetTop(box,Math.Max(0,Math.Min(layer.ActualHeight-box.ActualHeight,point.Y+12)));
 }
 static int Boundary(double y){
  return Math.Max(0,Math.Min(1440,5*(int)Math.Round(y/5,MidpointRounding.AwayFromZero)));
 }
 static Tuple<int,int> Selection(double origin,double cursor){
  int anchor=Boundary(origin);
  int end=Math.Max(anchor-180,Math.Min(anchor+180,Boundary(cursor)));
  if(end==anchor)end=anchor==1440||(cursor<origin&&anchor>0)?anchor-5:anchor+5;
  return Tuple.Create(Math.Min(anchor,end),Math.Abs(end-anchor));
 }
 static void SelectRange(Panel area,DateTime date){
  double origin=0;
  bool selecting=false;
  var label=Caption("",12,"#FFFFFF");
  var highlight=new Border{Child=label,IsHitTestVisible=false,VerticalAlignment=VerticalAlignment.Top,
   Background=Ink("#BB7256DC"),BorderBrush=Ink("#C6B8FF"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(5),Padding=new Thickness(4,1,4,1),ClipToBounds=true};
  var tip=new ToolTip{PlacementTarget=area,Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint,
   Background=Ink("#282440"),Foreground=Brushes.White,IsHitTestVisible=false};
  Action clear=delegate{
   selecting=false;tip.IsOpen=false;area.Children.Remove(highlight);
   if(area.IsMouseCaptured)area.ReleaseMouseCapture();
  };
  area.MouseLeftButtonDown+=(o,e)=>{
   if(e.OriginalSource!=area||date<s.Date)return;
   origin=e.GetPosition(area).Y;
   selecting=area.CaptureMouse();
   if(selecting){area.Focusable=true;area.Focus();e.Handled=true;}
  };
  area.PreviewKeyDown+=(o,e)=>{if(selecting&&e.Key==Key.Escape){e.Handled=true;clear();}};
  area.LostMouseCapture+=delegate{if(selecting)clear();};
  area.MouseMove+=(o,e)=>{
   if(!selecting||!area.IsMouseCaptured)return;
   if(e.LeftButton!=MouseButtonState.Pressed){clear();return;}
   double y=e.GetPosition(area).Y;
   if(Math.Abs(y-origin)<4){area.Children.Remove(highlight);tip.IsOpen=false;return;}
   var range=Selection(origin,y);
   if(highlight.Parent==null)area.Children.Add(highlight);
   highlight.Margin=new Thickness(1,range.Item1,1,0);highlight.Height=range.Item2;
   string times=Time(range.Item1)+" – "+Time(range.Item1+range.Item2);
   label.Text=range.Item2>=19?times:"";
   tip.Content=times+"   ·   "+range.Item2+" min";tip.IsOpen=true;
   var scroll=Get<ScrollViewer>("Hours");double pos=e.GetPosition(scroll).Y;
   if(pos<22)scroll.ScrollToVerticalOffset(scroll.VerticalOffset-6);
   if(pos>scroll.ActualHeight-22)scroll.ScrollToVerticalOffset(scroll.VerticalOffset+6);
  };
  area.MouseLeftButtonUp+=(o,e)=>{
   if(!selecting)return;
   double y=e.GetPosition(area).Y;e.Handled=true;clear();
   if(date<s.Date)return;
   if(Math.Abs(y-origin)<4){Planner(date,null,false,Slot(origin));return;}
   var range=Selection(origin,y);
   Planner(date,null,false,range.Item1,range.Item2);
  };
 }
 static void DropZone(Panel area,DateTime date,bool timed){
  area.Background=Ink(date==s.Date?"#24283E":"#171D29");
  area.AllowDrop=true;
  Func<DragEventArgs,int> target=e=>timed?Slot(e.GetPosition(area).Y-grab):-1;
  if(timed&&date>=s.Date)SelectRange(area,date);
  else area.MouseLeftButtonUp+=(o,e)=>{e.Handled=true;Planner(date);};
  area.DragOver+=(o,e)=>{
   e.Handled=true;e.Effects=DragDropEffects.None;if(dragJob==null)return;
   int at=target(e);Ghost(e,at);
   if(date>=s.Date&&(date!=dragFrom||at!=dragJob.At)){
    e.Effects=DragDropEffects.Move;area.Background=Ink("#37335C");
   }
   if(timed){
    var sc=Get<ScrollViewer>("Hours");var y=e.GetPosition(sc).Y;
    if(y<28)sc.ScrollToVerticalOffset(sc.VerticalOffset-8);
    if(y>sc.ActualHeight-28)sc.ScrollToVerticalOffset(sc.VerticalOffset+8);
   }
  };
  area.DragLeave+=delegate{area.Background=Ink(date==s.Date?"#24283E":"#171D29");};
  area.Drop+=(o,e)=>{
   area.Background=Ink(date==s.Date?"#24283E":"#171D29");e.Handled=true;e.Effects=DragDropEffects.None;
   if(dragJob!=null&&s.MoveTask(dragJob,dragFrom,date,target(e))){
    e.Effects=DragDropEffects.Move;month=date;Save();Draw();
   }
  };
 }
 static void WeekView(){nowMarker=null;
  var first=month.AddDays(-(((int)month.DayOfWeek+6)%7));
  Set("Month",first.ToString("MMM d")+" – "+first.AddDays(6).ToString("MMM d, yyyy"));
  var head=Get<Grid>("WeekHead");var line=Get<Grid>("Timeline");
  foreach(var grid in new[]{line,head}){
   grid.Children.Clear();grid.ColumnDefinitions.Clear();
   grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(60)});
   for(int i=0;i<7;i++)grid.ColumnDefinitions.Add(new ColumnDefinition());
  }
  var times=new Canvas();line.Children.Add(times);
  for(int h=0;h<24;h++){var t=Caption(Time(h*60),12);Canvas.SetTop(t,h*60+1);times.Children.Add(t);}
  var anytime=Caption("Anytime",12);anytime.VerticalAlignment=VerticalAlignment.Bottom;anytime.Margin=new Thickness(0,0,0,7);head.Children.Add(anytime);
  int total=0;
  for(int i=0;i<7;i++){
   var date=first.AddDays(i);var jobs=s.On(date).OrderBy(j=>j.At).ToList();total+=jobs.Count;
   var top=new DockPanel{Margin=new Thickness(1,0,1,2)};Grid.SetColumn(top,i+1);head.Children.Add(top);
   var b=ControlButton(Week[i]+" "+date.Day,delegate{Planner(date);},date==s.Date?"#7058E8":"#2B3344");
   b.Padding=new Thickness(1,6,1,6);DockPanel.SetDock(b,Dock.Top);top.Children.Add(b);
   var untimed=new StackPanel{MinHeight=28};DropZone(untimed,date,false);top.Children.Add(untimed);
   foreach(var j in jobs.Where(x=>x.At<0))untimed.Children.Add(Chip(date,j));
   var day=new Grid{Margin=new Thickness(1,0,1,0),ClipToBounds=true};
   Grid.SetColumn(day,i+1);line.Children.Add(day);DropZone(day,date,true);
   for(int h=0;h<48;h++)day.Children.Add(new Border{Height=1,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,h*30,0,0),Background=Ink(h%2==0?"#394256":"#242B3B"),IsHitTestVisible=false});
   var timed=jobs.Where(x=>x.At>=0).ToList();
   for(int k=0;k<timed.Count;){
    int last=k,end=timed[k].At+1;
    var lanes=new List<int>();var assigned=new List<int>();
    while(last<timed.Count&&timed[last].At<end){
     var x=timed[last++];int lane=lanes.FindIndex(n=>n<=x.At);
     if(lane<0){lane=lanes.Count;lanes.Add(0);}
     lanes[lane]=x.At+Math.Max(20,x.Minutes);end=Math.Max(end,lanes[lane]);assigned.Add(lane);
    }
    var group=new Grid{AllowDrop=true};
    foreach(int n in lanes)group.ColumnDefinitions.Add(new ColumnDefinition());
    day.Children.Add(group);
    for(int pos=k;pos<last;pos++){
     var j=timed[pos];var block=Chip(date,j);Grid.SetColumn(block,assigned[pos-k]);
     block.Height=Math.Max(20,j.Minutes-1);block.VerticalAlignment=VerticalAlignment.Top;
     block.Margin=new Thickness(1,j.At,1,0);
     var text=(TextBlock)block.Child;
     if(j.Minutes>=38){text.Text=Time(j.At)+" – "+Time((j.At+j.Minutes)%1440)+"\n"+j.Name;text.TextWrapping=TextWrapping.Wrap;}
     group.Children.Add(block);Handle(block,text,j,date,day);
    }
    k=last;
   }
   if(date==s.Date)MakeMarker(day);
  }
  Set("Total",total+" tasks this week");
 }
}





