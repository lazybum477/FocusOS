using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Globalization;

public partial class State {
 public const int ObjectiveBonus=10;
 public System.Collections.Generic.List<DateTime> ObjectiveRewards=new System.Collections.Generic.List<DateTime>();
 public System.Collections.Generic.List<DateTime> ClaimedRewards=new System.Collections.Generic.List<DateTime>();
 public bool AllChecked(){
  var n=NoteFor(Date);
  return n!=null&&n.Lines().Any()&&n.Lines().All(key=>n.Checked.Contains(key));
 }
 public bool AddObjective(string text){
  string goal=text.Trim();
  if(goal.Length==0)return false;
  var n=NoteFor(Date)??new DayNote();
  WriteNote(Date,(String.IsNullOrWhiteSpace(n.Goals)?"":n.Goals.TrimEnd()+"\n")+goal,n.Reflection);
  return true;
 }
 public void CloseObjectives(){
  if(AllChecked()&&!ObjectiveRewards.Contains(Date))ObjectiveRewards.Add(Date);
 }
 public DateTime[] AvailableRewards(){
  return ObjectiveRewards.Except(ClaimedRewards).Where(day=>day<Date).OrderBy(day=>day).ToArray();
 }
 public bool ClaimObjectives(){
  var pending=AvailableRewards();
  if(pending.Length==0)return false;
  ClaimedRewards.AddRange(pending);
  int bonus=ObjectiveBonus*pending.Length;Points+=bonus;
  Record("Daily objectives   +"+bonus+" pts   ·   "+String.Join(", ",pending.Select(day=>day.ToString("MMM d"))));
  return true;
 }
 public bool EveningEnabled=true;
 public int EveningMinute=21*60;
 public DateTime LastEvening;
 public bool NeedsReflection(DateTime day){
  var n=NoteFor(day);
  return EveningEnabled&&(n==null||String.IsNullOrWhiteSpace(n.Reflection));
 }
 public bool EveningDue(DateTime now){
  return now.Date==Date&&LastEvening!=Date&&now.TimeOfDay.TotalMinutes>=EveningMinute&&NeedsReflection(Date);
 }
}
partial class Focus {
 static void DrawObjectives(){
  var panel=Get<StackPanel>("Objectives");panel.Children.Clear();
  var note=s.NoteFor(s.Date);
  var lines=note==null?new string[0]:note.Lines().ToArray();
  Set("ObjectiveCount",lines.Length==0?"":note.Checked.Count+" / "+lines.Length+" done");
  var rewards=s.AvailableRewards();
  Get<Border>("RewardPanel").Visibility=rewards.Length>0?Visibility.Visible:Visibility.Collapsed;
  Set("RewardDay",rewards.Length==1?"All objectives completed on "+rewards[0].ToString("MMM d"):"All objectives completed on "+rewards.Length+" days");
  Get<Button>("ClaimObjectives").Content="Claim +"+(State.ObjectiveBonus*rewards.Length)+" pts";
  Set("BonusHint",s.AllChecked()?"✓ All done. Keep the list complete to claim 10 points tomorrow.":"Check off every objective by midnight to claim 10 points tomorrow.");
  foreach(var item in lines){
   string key=item;bool done=note.Checked.Contains(key);
   var label=Caption(key.Substring(key.IndexOf('|')+1),15,done?"#80CEB1":"#F1F4FC");
   if(done)label.TextDecorations=TextDecorations.Strikethrough;
   var box=new CheckBox{Content=label,IsChecked=done,Margin=new Thickness(0,5,0,4),VerticalContentAlignment=VerticalAlignment.Center,HorizontalContentAlignment=HorizontalAlignment.Stretch,Padding=new Thickness(7,0,0,0),Cursor=System.Windows.Input.Cursors.Hand};
   box.Click+=delegate{
    if(s.Update(DateTime.Now)){Save();Draw();return;}
    if(box.IsChecked==true)note.Checked.Add(key);else note.Checked.Remove(key);
    Save();DrawObjectives();
   };
   panel.Children.Add(box);
  }
 }
 static void SetupDaily(){
  var text=Get<TextBox>("NewObjective");
  Action add=delegate{
   if(s.Update(DateTime.Now)){Save();Draw();}
   if(!s.AddObjective(text.Text)){text.Focus();return;}
   Save();text.Clear();Draw();text.Focus();
  };
  Get<Button>("AddObjective").Click+=delegate{add();};
  text.KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;add();}};
  Get<Button>("ClaimObjectives").Click+=delegate{
   if(s.ClaimObjectives()){Save();Draw();Set("BonusHint","Points added to your earned balance. "+Get<TextBlock>("BonusHint").Text);}
  };
  Get<Button>("EditObjectives").Click+=delegate{NotesEditor(s.Date,w,delegate{});};
  var enabled=Get<CheckBox>("Evening");var clock=Get<TextBox>("EveningTime");
  Action sync=delegate{
   enabled.IsChecked=s.EveningEnabled;clock.Text=Time(s.EveningMinute);
   Set("EveningHint",s.EveningEnabled?"Daily at "+clock.Text+" local time unless you’ve already reflected. Keep FocusOS open or minimized.":"Evening reminders are off.");
  };
  sync();
  enabled.Click+=delegate{s.EveningEnabled=enabled.IsChecked==true;Save();sync();};
  Get<Button>("SetEvening").Click+=delegate{
   DateTime time;
   if(!DateTime.TryParseExact(clock.Text.Trim().ToUpperInvariant(),new[]{"H:mm","HH:mm","h:mm tt","h tt","h:mmtt","htt"},CultureInfo.InvariantCulture,DateTimeStyles.AllowWhiteSpaces,out time)){
    Set("EveningHint","Enter a local time like 21:00 or 9 PM.");return;
   }
   s.EveningMinute=time.Hour*60+time.Minute;Save();sync();
  };
 }
 static Border ReflectionCard(DateTime day){
  var panel=new StackPanel{Margin=new Thickness(16,12,16,14)};
  var card=new Border{Child=panel,Tag=day};
  var heading=new DockPanel();var close=CloseIcon(delegate{Dismiss(card);});DockPanel.SetDock(close,Dock.Right);
  heading.Children.Add(close);heading.Children.Add(Caption("FOCUSOS    •    EVENING REFLECTION",12,"#B6A9FF"));panel.Children.Add(heading);
  var title=Caption("How did your day go?",20,"#FFFFFF");title.FontWeight=FontWeights.SemiBold;panel.Children.Add(title);
  var note=s.NoteFor(day);int total=note==null?0:note.Lines().Count();
  var detail=Caption(total==0?"Take a moment to record what went well.":note.Checked.Count+" of "+total+" objectives completed today.");
  detail.Margin=new Thickness(0,6,0,14);panel.Children.Add(detail);
  panel.Children.Add(ControlButton("Write reflection",delegate{
   Dismiss(card);
   if(w.WindowState==WindowState.Minimized)w.WindowState=WindowState.Normal;
   w.Activate();NotesEditor(day,w,delegate{},false,true);
  },"#7058E8"));
  return card;
 }
 static void EveningCheck(DateTime now){
  if(!s.EveningDue(now)||!w.IsEnabled)return;
  ShowCard(ReflectionCard(now.Date));s.LastEvening=now.Date;Save();
 }
 static void DailyPreview(){s.ObjectiveRewards.Add(s.Date.AddDays(-1));
  s.WriteNote(s.Date,"Review chapter 4\nFinish the practice quiz\nOutline tomorrow’s essay","");
  var note=s.NoteFor(s.Date);note.Checked.Add(note.Lines().First());DrawObjectives();
  var popup=new Window();RenderPanel(Shell(popup,ReflectionCard(s.Date)),360,"evening-preview.png");
  Get<TabControl>("Pages").SelectedIndex=0;var root=(Grid)w.Content;
  root.UpdateLayout();RenderPanel(root,1050,"home-preview.png");
 }
 static void TestDaily(){
  var partialDay=new State();partialDay.AddObjective("One");partialDay.AddObjective("Two");
  partialDay.NoteFor(partialDay.Date).Checked.Add("1|One");
  partialDay.Update(partialDay.Date.AddDays(1));
  if(partialDay.ClaimObjectives()||partialDay.Points!=0)throw new Exception("Incomplete objectives");
  var rewards=new State();var day=rewards.Date;
  rewards.WriteNote(day,"Read","Good day");
  rewards.NoteFor(day).Checked.Add("1|Read");
  if(!rewards.AddObjective("Walk")||rewards.AllChecked()||rewards.NoteFor(day).Reflection!="Good day")throw new Exception("Quick add");
  rewards.NoteFor(day).Checked.Add("1|Walk");
  if(!rewards.AllChecked()||rewards.ClaimObjectives())throw new Exception("Too early");
  rewards.Update(day.AddDays(3));
  if(rewards.Points!=0||!rewards.ClaimObjectives()||rewards.Points!=10)throw new Exception("Reward rollover");
  using(var mem=new System.IO.MemoryStream()){xml.Serialize(mem,rewards);mem.Position=0;rewards=(State)xml.Deserialize(mem);}
  if(rewards.ClaimObjectives()||rewards.Points!=10)throw new Exception("Duplicate claim");
  var a=new State();var d=a.Date;
  a.WriteNote(d,"First\r\nSecond\n\nSecond","");
  var n=a.NoteFor(d);n.Checked.Add(n.Lines().Last());
  a.WriteNote(d,"Second\nFirst\nSecond","");
  if(a.NoteFor(d).Checked.Single()!="2|Second"||a.EveningDue(d.AddHours(20))||!a.EveningDue(d.AddHours(21)))throw new Exception("Daily notes");
  a.LastEvening=d;
  using(var mem=new System.IO.MemoryStream()){xml.Serialize(mem,a);mem.Position=0;a=(State)xml.Deserialize(mem);}
  if(a.EveningDue(d.AddHours(22))||a.NoteFor(d).Checked.Count!=1)throw new Exception("Persistence");
  a.Update(d.AddDays(1));if(a.NoteFor(a.Date)!=null||!a.EveningDue(a.Date.AddHours(22)))throw new Exception("Tomorrow");
  a.WriteNote(a.Date,"","A good day");if(a.EveningDue(a.Date.AddHours(22)))throw new Exception("Already reflected");
 }
}


