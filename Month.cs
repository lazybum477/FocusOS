using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

public partial class State {
 public bool MoveTask(Job task,DateTime from,DateTime to,int at=-2){if(at==-2)at=task.At;
  if(from<Date||to<Date||(from==to&&task.At==at)||task.Seconds!=0)return false;
  if(from==Date?!Jobs.Contains(task):!Plans.Any(p=>p.Id==task.PlanId&&p.Due(from)))return false;
  Cancel(task,from,false);
  Schedule(new Plan{Automatic=task.Automatic,At=at,Name=task.Name,Minutes=task.Minutes,Start=to});
  return true;
 }
}
partial class Focus {
 static Brush Ink(string hex){return (Brush)new BrushConverter().ConvertFromString(hex);}
 static string Frequency(Plan p){
  if(p==null||p.Repeat==0)return "One time";
  if(p.Repeat==1)return "Daily";
  if(p.Repeat==2)return "Mon – Fri";
  if(p.Repeat==3)return "Every "+p.Start.DayOfWeek;
  return String.Join(", ",Enumerable.Range(0,7).Where(i=>(p.Mask&(1<<i))!=0).Select(i=>Week[i]));
 }
 static readonly string[] Week="Mon Tue Wed Thu Fri Sat Sun".Split(' ');
 static void CalendarView(){
  Get<StackPanel>("MonthPanel").Visibility=weekly?Visibility.Collapsed:Visibility.Visible;
  Get<StackPanel>("WeekPanel").Visibility=weekly?Visibility.Visible:Visibility.Collapsed;
  Get<Button>("MonthMode").Background=Ink(weekly?"#303747":"#7058E8");
  Get<Button>("WeekMode").Background=Ink(!weekly?"#303747":"#7058E8");
  Set("Tip",weekly?"Drag empty space to plan a task. Drag a task to move it or its bottom edge to resize.":"Click a date to plan, or select its pencil for objectives and reflections.");
  if(weekly){WeekView();return;}
  var grid=Get<UniformGrid>("Days");grid.Children.Clear();
  var first=new DateTime(month.Year,month.Month,1);
  Set("Month",first.ToString("MMMM yyyy"));
  int pad=((int)first.DayOfWeek+6)%7;
  int count=DateTime.DaysInMonth(first.Year,first.Month);
  int cells=((pad+count+6)/7)*7;
  int total=0;
  for(int i=0;i<cells;i++){
   var date=first.AddDays(i-pad);
   bool today=date==s.Date,inside=date.Month==first.Month;
   var jobs=s.On(date).OrderBy(j=>j.At).ToList();if(inside)total+=jobs.Count;
   var stack=new StackPanel{AllowDrop=true};
   var normal=Ink(today?"#292747":!inside?"#141822":i%7>=5?"#191E29":"#1D2330");
   var cell=new Border{Child=stack,Height=104,Margin=new Thickness(.5),Padding=new Thickness(4),Background=normal,Cursor=Cursors.Hand,Tag=date,AllowDrop=date>=s.Date};
   var top=new StackPanel{IsHitTestVisible=false,Orientation=Orientation.Horizontal,Margin=new Thickness(1,0,0,3)};
   top.Children.Add(new Border{CornerRadius=new CornerRadius(12),Background=today?Ink("#7357ED"):Brushes.Transparent,Width=24,Height=24,Child=new TextBlock{Text=date.Day.ToString(),FontWeight=FontWeights.SemiBold,FontSize=13,Foreground=inside||today?Brushes.White:Brushes.SlateGray,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}});
   if(s.Earned.Contains(date))top.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M8,0 C10,6 16,8 16,14 C16,24 0,24 0,14 Q0,10 5,6 L5,11 Q10,7 8,0 Z"),Fill=new LinearGradientBrush(Colors.Gold,Colors.OrangeRed,90),Margin=new Thickness(4,0,0,0),ToolTip="Streak earned"});
   else if(s.Frozen.Contains(date))top.Children.Add(new TextBlock{Text=" ❄",Foreground=Brushes.SkyBlue,ToolTip="Freeze used"});
   var note=s.NoteFor(date);
   var heading=new DockPanel();
   var pencil=ControlButton("✎",delegate{NotesEditor(date,w,delegate{});},"Transparent");
   pencil.ToolTip=note==null?"Add daily notes":note.Summary();pencil.Foreground=note==null?Brushes.LightSteelBlue:Ink("#F6C773");
   pencil.Visibility=Visibility.Hidden;pencil.Padding=new Thickness(3,0,3,0);pencil.Height=22;pencil.AllowDrop=true;
   DockPanel.SetDock(pencil,Dock.Right);heading.Children.Add(pencil);heading.Children.Add(top);
   stack.Children.Add(heading);
   if(note!=null&&jobs.Count<3){
    var line=new TextBlock{Text=note.Summary(),TextTrimming=TextTrimming.CharacterEllipsis,FontSize=12,Foreground=Ink("#F6C773"),ToolTip=note.Summary(),Height=20,AllowDrop=true};
    line.MouseLeftButtonUp+=(o,e)=>{e.Handled=true;NotesEditor(date,w,delegate{});};stack.Children.Add(line);
   }
   foreach(var j in jobs.Take(jobs.Count>3?2:3))stack.Children.Add(Chip(date,j));
   if(jobs.Count>3)stack.Children.Add(new TextBlock{Text=" +"+(jobs.Count-2)+" more",FontSize=12,Foreground=Brushes.LightSteelBlue});
   cell.MouseEnter+=delegate{pencil.Visibility=Visibility.Visible;cell.Background=Ink("#30384A");};
   cell.MouseLeave+=delegate{pencil.Visibility=Visibility.Hidden;cell.Background=normal;};
   cell.MouseLeftButtonUp+=(o,e)=>{e.Handled=true;Planner(date);};
   cell.DragOver+=(o,e)=>{
    e.Effects=dragJob!=null&&date!=dragFrom&&date>=s.Date?DragDropEffects.Move:DragDropEffects.None;
    cell.Background=e.Effects==DragDropEffects.Move?Ink("#48417D"):normal;e.Handled=true;
    var sc=Get<ScrollViewer>("Scroll");double y=e.GetPosition(sc).Y;
    if(y<45)sc.ScrollToVerticalOffset(sc.VerticalOffset-14);
    if(y>sc.ActualHeight-45)sc.ScrollToVerticalOffset(sc.VerticalOffset+14);
   };
   cell.DragLeave+=delegate{cell.Background=normal;};
   cell.Drop+=(o,e)=>{
    cell.Background=normal;e.Handled=true;e.Effects=DragDropEffects.None;
    if(dragJob!=null&&s.MoveTask(dragJob,dragFrom,date)){
     e.Effects=DragDropEffects.Move;month=date;Save();Draw();
    }
   };
   grid.Children.Add(cell);
  }
  Set("Total",total+" tasks    ·    "+s.Earned.Count(day=>day>=first&&day<first.AddMonths(1))+" streak days");
 }
 static Job dragJob;
 static DateTime dragFrom;
 static Border Chip(DateTime date,Job j){
  var p=s.Plans.Find(a=>a.Id==j.PlanId);
  bool recurring=p!=null&&p.Repeat>0;
  var text=new TextBlock{IsHitTestVisible=false,Text=(j.Done?"✓ ":"")+Prefix(j.At)+j.Name,TextTrimming=TextTrimming.CharacterEllipsis,FontSize=12,FontWeight=FontWeights.SemiBold,Foreground=Ink(j.Done?"#91E6C3":recurring?"#DAD2FF":"#B1DEFF")};
  var chip=new Border{AllowDrop=true,Child=text,Background=Ink(j.Done?"#204739":recurring?"#423871":"#224569"),CornerRadius=new CornerRadius(4),Padding=new Thickness(5,1,5,1),Height=20,Margin=new Thickness(0,0,0,2),ToolTip=Prefix(j.At)+j.Name+" · "+j.Minutes+" min\n"+Frequency(p)};
  Point start=new Point();bool down=false;
  chip.MouseLeftButtonDown+=(o,e)=>{start=e.GetPosition(w);grab=weekly&&j.At>=0?(int)e.GetPosition(chip).Y:0;down=true;chip.CaptureMouse();e.Handled=true;};
  chip.LostMouseCapture+=delegate{down=false;};
  chip.MouseMove+=(o,e)=>{
   if(!down||e.LeftButton!=MouseButtonState.Pressed||date<s.Date||j.Seconds>0||(e.GetPosition(w)-start).Length<6)return;
   down=false;chip.ReleaseMouseCapture();dragJob=j;dragFrom=date;
   try{DragDrop.DoDragDrop(chip,new DataObject("FocusOS.Task","move"),DragDropEffects.Move);}
   finally{dragJob=null;Get<Canvas>("Ghost").Children.Clear();}
  };
  chip.MouseLeftButtonUp+=(o,e)=>{e.Handled=true;if(!down)return;chip.ReleaseMouseCapture();Planner(date,j);};
  return chip;
 }
}







