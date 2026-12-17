using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Input;

partial class Focus {
 static TextBlock Caption(string text,int size=14,string color="#B5BED1"){
  return new TextBlock{Text=text,FontSize=size,Foreground=Ink(color),TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
 }
 static Button ControlButton(string label,Action click,string color="#303747"){
  var b=new Button{Content=label,Background=Ink(color),Padding=new Thickness(12,9,12,9),Cursor=Cursors.Hand,FontSize=14};
  b.Click+=delegate{click();};return b;
 }
 static void Planner(DateTime date,Job selected=null,bool preview=false,int initial=-1,int initialMinutes=25){
  var dialog=new Window{Owner=preview?null:w,Title="FocusOS   /   Calendar",Width=590,SizeToContent=SizeToContent.Height,MaxHeight=SystemParameters.WorkArea.Height-32,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=w.Background,Foreground=Brushes.White,FontSize=15,ResizeMode=ResizeMode.NoResize};

  var body=new StackPanel{Margin=new Thickness(24)};
  var scroll=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};var shell=Shell(dialog,scroll);
  dialog.PreviewKeyDown+=(o,e)=>{if(e.Key==Key.Escape)dialog.Close();};
  Action<Job> show=null;
  show=job=>{
   body.Children.Clear();
   bool edit=job!=null,locked=date<s.Date||(edit&&job.Done);
   Plan old=edit?s.Plans.Find(p=>p.Id==job.PlanId):null;
   bool series=old!=null&&old.Repeat!=0;
   var head=new DockPanel();
   var close=CloseIcon(dialog.Close);
   DockPanel.SetDock(close,Dock.Right);head.Children.Add(close);
   if(!edit){var notes=ControlButton("✎  Daily notes",delegate{NotesEditor(date,dialog,delegate{});});notes.Margin=new Thickness(0,0,8,0);DockPanel.SetDock(notes,Dock.Right);head.Children.Add(notes);}
   if(edit){var back=ControlButton("‹  Day view",delegate{show(null);},"#202633");back.Margin=new Thickness(0,0,10,0);DockPanel.SetDock(back,Dock.Right);head.Children.Add(back);}
   var title=Caption(date.ToString("dddd, MMMM d"),24,"#FAFAFF");title.FontWeight=FontWeights.SemiBold;
   title.MouseLeftButtonDown+=delegate{dialog.DragMove();};head.Children.Add(title);body.Children.Add(head);
   var items=s.On(date).OrderBy(j=>j.At).ToList();
   var summary=Caption(date.Year+"    ·    "+items.Count+(items.Count==1?" task":" tasks")+"    ·    "+items.Sum(j=>j.Minutes)+" min planned");
   summary.Margin=new Thickness(0,3,0,18);body.Children.Add(summary);
   var card=new Border{CornerRadius=new CornerRadius(16),Background=Ink("#1C212C"),Padding=new Thickness(18)};
   var form=new StackPanel();card.Child=form;
   if(edit&&locked){
    form.Children.Add(Caption(job.Name,20,"#FFFFFF"));
    form.Children.Add(Caption(Prefix(job.At)+job.Minutes+" min    ·    "+(job.Done?"Completed    +"+job.Paid+" pts":Time(job.Seconds)+" focused")));
    body.Children.Add(card);
   }
   if(!locked){
    body.Children.Add(card);
    var heading=Caption(edit?"Edit task":"New task",18,"#FFFFFF");heading.FontWeight=FontWeights.SemiBold;
    form.Children.Add(heading);
    var input=new TextBox{Text=edit?job.Name:"",MaxLength=90};
    var minutes=new TextBox{Text=edit?job.Minutes.ToString():initialMinutes.ToString(),MaxLength=3};
    if(!edit&&initial>=0)input.Loaded+=delegate{input.Focus();};
    var fields=new DockPanel{Margin=new Thickness(0,14,0,0)};
    Func<string,TextBox,StackPanel> field=(name,box)=>{
     var panel=new StackPanel();panel.Children.Add(Caption(name,13));box.Margin=new Thickness(0,5,0,0);panel.Children.Add(box);return panel;
    };
    var duration=field("Minutes",minutes);duration.Width=86;duration.Margin=new Thickness(12,0,0,0);DockPanel.SetDock(duration,Dock.Right);fields.Children.Add(duration);
    fields.Children.Add(field("Task name",input));form.Children.Add(fields);
    bool following=false;
    DateTime target=date;
    var clock=new TextBox{Text=Prefix(edit?job.At:initial).Trim(),ToolTip="HH:mm or 9:30 AM. Leave blank for Anytime."};
    var timing=new DockPanel{Margin=new Thickness(0,12,0,0)};
    var timeField=field("Start time (optional)",clock);timeField.Width=172;timeField.Margin=new Thickness(12,0,0,0);
    DockPanel.SetDock(timeField,Dock.Right);timing.Children.Add(timeField);
    var dateField=new StackPanel();dateField.Children.Add(Caption("Date",13));
    var popup=new Popup{StaysOpen=false,Placement=PlacementMode.Bottom};
    var calendar=new Calendar{DisplayDateStart=s.Date,DisplayDate=date,SelectedDate=date,Foreground=Brushes.Black};
    popup.Child=calendar;
    var dateButton=ControlButton(date.ToString("ddd, MMM d, yyyy")+"    ▾",delegate{popup.IsOpen=true;});
    dateButton.Margin=new Thickness(0,5,0,0);dateButton.Height=38;popup.PlacementTarget=dateButton;
    dateField.Children.Add(dateButton);timing.Children.Add(dateField);form.Children.Add(timing);
    var automatic=new CheckBox{Content="Start focus automatically at this time",IsChecked=edit?job.Automatic:s.AutoStart,Foreground=Brushes.White,Margin=new Thickness(0,12,0,0),IsEnabled=clock.Text.Trim()!=""};
    clock.TextChanged+=delegate{automatic.IsEnabled=clock.Text.Trim()!="";};
    form.Children.Add(automatic);
    int mask=series?old.Repeat==1?127:old.Repeat==2?31:old.Repeat==3?1<<(((int)date.DayOfWeek+6)%7):old.Mask:0;
    var scope=new UniformGrid{Columns=2,Margin=new Thickness(0,6,0,0)};
    var repeat=new StackPanel();
    var presets=new UniformGrid{Columns=4,Margin=new Thickness(0,6,0,6)};
    var days=new UniformGrid{Columns=7};
    var hint=Caption("",13,"#BFB2FF");hint.Margin=new Thickness(0,10,0,0);
    Action<string> label=text=>{var t=Caption(text,13);t.Margin=new Thickness(0,15,0,0);form.Children.Add(t);};
    if(series){label("Apply changes to");form.Children.Add(scope);}
    var repeatLabel=Caption("Repeat on",13);repeatLabel.Margin=new Thickness(0,15,0,0);
    repeat.Children.Add(repeatLabel);repeat.Children.Add(presets);repeat.Children.Add(days);form.Children.Add(repeat);form.Children.Add(hint);
    Action refresh=null;
    Action<UniformGrid,string,bool,Action> choice=(row,text,on,action)=>{
     var b=ControlButton(text,action,on?"#7058E8":"#2B3242");b.Margin=new Thickness(0,0,4,0);b.Padding=new Thickness(3,8,3,8);row.Children.Add(b);
    };
    refresh=delegate{
     scope.Children.Clear();presets.Children.Clear();days.Children.Clear();
     choice(scope,"Only this task",!following,delegate{following=false;refresh();});
     choice(scope,"This and future tasks",following,delegate{following=true;refresh();});
     repeat.Visibility=series&&!following?Visibility.Collapsed:Visibility.Visible;
     int[] values={0,127,31,96};string[] names={"Once","Daily","Weekdays","Weekends"};
     for(int i=0;i<4;i++){int val=values[i];choice(presets,names[i],mask==val,delegate{mask=val;refresh();});}
     for(int i=0;i<7;i++){int bit=1<<i;choice(days,Week[i],(mask&bit)!=0,delegate{mask^=bit;refresh();});}
     dateButton.IsEnabled=!following&&(!edit||job.Seconds==0);
     if(following)target=date;
     dateButton.Content=target.ToString("ddd, MMM d, yyyy")+"    ▾";
     var first=target;
     while(mask!=0&&(mask&(1<<(((int)first.DayOfWeek+6)%7)))==0)first=first.AddDays(1);
     hint.Text=series&&!following?"Other dates keep their current schedule.":mask==0?series?"This task stays on this date. Later repeats will stop.":"One time on "+target.ToString("MMM d"):"Weekly starting "+first.ToString("ddd, MMM d")+"   ·   "+Frequency(new Plan{Repeat=4,Mask=mask});
    };
    calendar.SelectedDatesChanged+=delegate{
     if(calendar.SelectedDate.HasValue){target=calendar.SelectedDate.Value;popup.IsOpen=false;refresh();}
    };refresh();
    var error=Caption("",13,"#FFA798");form.Children.Add(error);
    var footer=new DockPanel{Margin=new Thickness(0,18,0,0)};
    var save=ControlButton(edit?"Save changes":"Add task",delegate{
     int m;
     if(date<s.Date||input.Text.Trim()==""||!int.TryParse(minutes.Text,out m)||m<1||m>180){error.Text="Use a current or future date, a task name and 1–180 minutes.";return;}
     int at=-1;DateTime parsed;
     if(clock.Text.Trim()!=""){
      if(!DateTime.TryParseExact(clock.Text.Trim().ToUpperInvariant(),new[]{"H:mm","HH:mm","h:mm tt","h tt","h:mmtt","htt"},System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.AllowWhiteSpaces,out parsed)){error.Text="Enter a time like 09:30 or 2 PM, or leave it blank.";return;}
      at=parsed.Hour*60+parsed.Minute;
     }
     if(target<s.Date){error.Text="Choose today or later.";return;}
     var plan=new Plan{Automatic=automatic.IsChecked==true&&at>=0,At=at,Name=input.Text.Trim(),Start=target,Minutes=m,Repeat=mask==0?0:4,Mask=mask};
     if(edit){
      if(target!=date){
       if(series)plan.Repeat=0;
       if(job.Seconds!=0||date<s.Date){error.Text="Only unstarted tasks can move.";return;}
       s.Cancel(job,date,false);s.Schedule(plan);
      }else if(!s.Edit(job,date,plan,following)){error.Text="Keep today selected and set the duration above elapsed focus time. Completed tasks are locked.";return;}
     }else s.Schedule(plan);
     if(target!=date){month=target;Save();Draw();dialog.Close();return;} Save();Draw();show(null);
    },"#7058E8");
    save.IsDefault=true;DockPanel.SetDock(save,Dock.Right);footer.Children.Add(save);
    if(edit&&job.Seconds==0){
     var remove=ControlButton("Remove…",delegate{
      if(MessageBox.Show(dialog,following?"Remove this and all later repeats?":"Remove this occurrence?","Confirm",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
      s.Cancel(job,date,following);Save();Draw();show(null);
     },"#492E3A");
     remove.HorizontalAlignment=HorizontalAlignment.Left;footer.Children.Add(remove);
    }else footer.Children.Add(Caption(edit?Time(job.Seconds)+" focused":""));
    form.Children.Add(footer);
   }
   if(!edit){
    var title2=Caption("Day schedule",16,"#F4F6FF");title2.Margin=new Thickness(0,18,0,8);body.Children.Add(title2);
    if(items.Count==0)body.Children.Add(Caption(locked?"No tasks recorded.":"Nothing planned yet."));
    foreach(var entry in items){
     Job j=entry;var p=s.Plans.Find(x=>x.Id==j.PlanId);
     var line=new DockPanel{Margin=new Thickness(12,10,12,10)};
     var b=ControlButton(locked||j.Done?"View":"Edit",delegate{show(j);});DockPanel.SetDock(b,Dock.Right);line.Children.Add(b);
     var info=new StackPanel();info.Children.Add(Caption((j.Done?"✓  ":"")+j.Name,15,"#FFFFFF"));
     info.Children.Add(Caption(Prefix(j.At)+j.Minutes+" min    ·    "+Frequency(p)+(j.Automatic&&j.At>=0?"    ·    Auto-start":""),13));line.Children.Add(info);
     body.Children.Add(new Border{CornerRadius=new CornerRadius(10),Background=Ink("#1C212C"),Child=line,Margin=new Thickness(0,0,0,6)});
    }
   }
   scroll.ScrollToTop();
  };
  show(selected);
  if(preview){
   var root=shell;
   Action<DependencyObject> find=null;
   find=o=>{
    var b=o as Button;
    if(b!=null&&Equals(b.Content,"This and future tasks")){b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));return;}
    foreach(var child in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>().ToArray())find(child);
   };
   find(body);
   root.Measure(new Size(574,800));root.Arrange(new Rect(0,0,574,root.DesiredSize.Height));root.UpdateLayout();
   var image=new System.Windows.Media.Imaging.RenderTargetBitmap(574,(int)root.ActualHeight+1,96,96,PixelFormats.Pbgra32);
   root.UpdateLayout();image.Render(root);
   var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(image));
   using(var stream=System.IO.File.Create("editor-preview.png"))encoder.Save(stream);
   return;
  }
  dialog.ShowDialog();
 }
}








