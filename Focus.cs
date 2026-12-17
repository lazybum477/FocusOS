using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Xml.Serialization;
using System.Threading;

public class Job { public bool Automatic; public DateTime SnoozeUntil; public int NotifiedAt=-1; public int At=-1;
 public string Name,PlanId;
 public int Minutes, Seconds, Paid;
 public bool Done {get{return Seconds>=Minutes*60;}}
}
public partial class State {
 public DateTime Date=DateTime.Today, Until, Change;
 public bool Recovery; public int Sounds; public int Points, Streak, Ice, Focus;
 public bool Qualified, Guard, PendingGuard;
 public string Apps="explorer, notepad, winword, excel, powerpnt, code, calculatorapp, onenote, msedge", PendingApps;
 public List<Job> Jobs=new List<Job>();
 public List<string> Log=new List<string>();
 public void Record(string msg){ Log.Insert(0,Date.ToString("MMM d")+"   "+msg); if(Log.Count>50)Log.RemoveAt(50); }
 public double Rate {get{return Streak>=60?2:Streak>=30?1.75:Streak>=14?1.5:Streak>=7?1.25:Streak>=3?1.1:1;}}
 public int Completed {get{return Jobs.Count(j=>j.Done);}}
 public void Finish(Job j){
  if(!Qualified && Focus>=3600 && Completed*4>=Jobs.Count*3){
   Qualified=true; MarkDay(); Streak++;
   if(Streak%7==0)Ice=Math.Min(2,Ice+1);
   int bonus=Streak==7?100:Streak==14?250:Streak==30?500:Streak==60?1000:Streak==100?2500:0;
   Points+=bonus; Record("Day "+Streak+" earned"+(bonus>0?"   +"+bonus+" milestone points":""));
  }
  j.Paid=(int)Math.Round(j.Minutes*Rate,MidpointRounding.AwayFromZero);
  Points+=j.Paid; Record(j.Name+"   +"+j.Paid+" pts");
 }
 public bool Update(DateTime now){
  bool dirty=false;
  MarkDay();while(Date<now.Date){CloseObjectives();
   if(!Qualified && Streak>0){
    if(Ice>0){Ice--; Frozen.Add(Date); Record("Freeze used");}else{Streak=0;Record("Streak ended");}
   }
   if(Jobs.Count>0)Past.Add(new PastDay{Day=Date,Items=Jobs});
   Date=Date.AddDays(1); Qualified=false;Focus=0;
   Jobs=Plans.Where(p=>p.Due(Date)).Select(p=>p.Create()).ToList();
   Plans.RemoveAll(p=>p.End<=Date||(p.Repeat==0&&p.Start<Date));dirty=true;
  }
  if(Change!=default(DateTime) && now.ToUniversalTime()>=Change){
   Guard=PendingGuard;Apps=PendingApps;Change=default(DateTime);dirty=true;
  }
  return dirty;
 }
 public bool Spend(int minutes,int price,DateTime utc){
  if(Developer){if(TestUntil>utc)return false;TestUntil=utc.AddMinutes(minutes);return true;}
  if(Points<price || Until>utc || !Guard)return false;
  Recovery=false;Points-=price; Until=utc.AddMinutes(minutes);Record(minutes+" min pass   −"+price+" pts");return true;
 }
}
partial class Focus {
 static State s;
 static Window w;
 static Job current;
 static bool running, idle, pass, exiting;
 static string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FocusOS");
 static string file=Path.Combine(folder,"progress.xml");
 static XmlSerializer xml=new XmlSerializer(typeof(State));
 static T Get<T>(string id) where T:FrameworkElement{return (T)w.FindName(id);}
 static void Set(string id,string value){Get<TextBlock>(id).Text=value;}
 static void Save(){
  try{
   using(var f=File.Create(file+".tmp"))xml.Serialize(f,s);
   if(File.Exists(file))File.Replace(file+".tmp",file,file+".bak");else File.Move(file+".tmp",file);
  }catch(Exception e){running=false;exiting=true;s.Guard=false;MessageBox.Show("Could not save progress. "+e.Message);Application.Current.Shutdown();}
 }
 static int self=Process.GetCurrentProcess().Id;
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr handle,out int pid);
 [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr handle,int mode);
 [StructLayout(LayoutKind.Sequential)]struct Input {public uint size,time;}
 [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref Input info);
 static string Foreground(out IntPtr h){
  h=GetForegroundWindow();int id;GetWindowThreadProcessId(h,out id);
  if(id==self||id==0)return "";
  try{using(var p=Process.GetProcessById(id))return p.ProcessName.ToLowerInvariant();}catch{return "";}
 }
 static bool Blocked(){
  IntPtr h;string name=Foreground(out h);
  if(name==""||" explorer shellexperiencehost startmenuexperiencehost searchhost textinputhost lockapp credentialuibroker consent taskmgr systemsettings control ".Contains(" "+name+" "))return false;
  if(s.Apps.Split(',').Any(a=>a.Trim().ToLowerInvariant()==name))return false;
  ShowWindowAsync(h,6);return true;
 }
 static void Rules(){
  var d=new Window{Owner=w,Title="Strict mode",Width=590,MaxHeight=SystemParameters.WorkArea.Height-30,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  var panel=new StackPanel{Margin=new Thickness(20)};d.Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  Action<string> para=t=>panel.Children.Add(new TextBlock{Text=t,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,12)});
  para("While FocusOS runs, strict mode minimizes other foreground apps outside a pass. Windows essentials stay available. Set up the extension in Permissions for each browser. Closing the main window minimizes it during strict mode. Use Settings for five minutes of emergency access.");
  var check=new CheckBox{Content="Enable app restrictions",IsChecked=s.Change==default(DateTime)?s.Guard:s.PendingGuard};panel.Children.Add(check);
  para("Search apps and check the ones you want to allow. Windows essentials always stay available.");
  var selected=AppPicker(panel,s.Change==default(DateTime)?s.Apps:s.PendingApps);
  para(s.Guard?"Changes take effect after 24 hours. Saving replaces any scheduled change.":"Enabling restrictions takes effect immediately.");
  if(s.Change!=default(DateTime))para("Scheduled for "+s.Change.ToLocalTime()+": "+(s.PendingGuard?s.PendingApps:"Turn off restrictions"));
  var save=new Button{Content=s.Guard?"Schedule changes":"Save settings",Padding=new Thickness(10)};panel.Children.Add(save);
  save.Click+=delegate{
   if(s.Guard){s.PendingGuard=check.IsChecked==true;s.PendingApps=selected();s.Change=DateTime.UtcNow.AddHours(24);}
   else{s.Guard=check.IsChecked==true;s.Apps=selected();}
   Save();Draw();d.Close();
  };
  StyledDialog(d);d.ShowDialog();
 }
 static string Time(int n){return (n/60).ToString("00")+":"+(n%60).ToString("00");}
 static void Refresh(){
  SecurityStatus();Set("Status",s.Developer?"DEVELOPER MODE   •   App and website restrictions paused":pass?!s.Developer&&s.Recovery?"EMERGENCY ACCESS   •   "+Time(Math.Max(0,(int)Math.Ceiling((s.ActiveUntil-DateTime.UtcNow).TotalSeconds))):"ENTERTAINMENT   •   Apps unlocked":s.Guard?"STUDY MODE   •   App restrictions active":"STUDY MODE   •   Review strict mode settings to enable app restrictions");
  Set("Label",pass?!s.Developer&&s.Recovery?"RECOVERY REMAINING":"PASS REMAINING":current==null?"FOCUS TIMER":(idle&&running?"IDLE • PAUSED   ":running?"FOCUS   ":"READY   ")+current.Name);
  Set("Clock",pass?Time(Math.Max(0,(int)Math.Ceiling((s.ActiveUntil-DateTime.UtcNow).TotalSeconds))):current==null?"00:00":Time(current.Minutes*60-current.Seconds));
  var start=Get<Button>("Start");start.IsEnabled=!pass&&current!=null;start.Content=running?"Pause":current!=null&&current.Seconds>0?"Resume focus":"Start focus";
  Set("Goal",s.Focus/60+" / 60 min   •   "+s.Completed+" / "+s.Jobs.Count+" tasks"+(s.Qualified?"   ✓ Earned":"   (75% needed)"));
  Get<ProgressBar>("Progress").Value=s.Qualified?100:50*Math.Min(1,s.Focus/3600.0)+50*Math.Min(1,s.Completed*4.0/(3*Math.Max(1,s.Jobs.Count)));
 }
 static void Draw(){
  pass=s.ActiveUntil>DateTime.UtcNow;
  if(current==null||current.Done||!s.Jobs.Contains(current)){running=false;current=s.Jobs.FirstOrDefault(j=>!j.Done);}
  DevStatus();Sounds();Set("Balance",s.Developer?"∞  Test points":"●  "+s.Points+" pts");
  Set("Streak",s.Streak+(s.Streak==1?" day":" days")+"   ·   "+s.Rate+"×");
  int next=new[]{3,7,14,30,60,100}.FirstOrDefault(n=>n>s.Streak);
  Set("Next",s.Ice+" / 2 freezes"+(next>0?"    •    Next milestone at "+next+" days":"    •    Maximum multiplier"));
  DrawObjectives();CalendarView();Set("History",String.Join("\n",s.Log));
  Set("Note","One base point per active minute, paid at task completion. Timer pauses after 5 minutes idle. Tasks reset at local midnight. "+(s.Developer?"Unlimited test points are active.":s.Guard?"Passes unlock all apps immediately.":"Enable restrictions before redeeming passes."));
  var rows=Get<StackPanel>("Rows");rows.Children.Clear();
  if(s.Jobs.Count==0)rows.Children.Add(new TextBlock{Text="Add a task above to start your first focus session.",Foreground=Brushes.LightSteelBlue,Margin=new Thickness(0,12,0,8)});
  foreach(var job in s.Jobs){
   Job j=job;
   var row=new DockPanel{Margin=new Thickness(0,4,0,4)};
   var b=new Button{Content=j.Done?"✓  +"+j.Paid+" pts":j==current?"Selected":"Select",Width=110,IsEnabled=!j.Done&&current!=j};
   b.Click+=delegate{running=false;current=j;Save();Draw();};
   DockPanel.SetDock(b,Dock.Right);row.Children.Add(b);
   row.Children.Add(new TextBlock{Text=Prefix(j.At)+j.Name+"    ·    "+j.Minutes+" min",TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center,Foreground=j.Done?Brushes.Aquamarine:Brushes.White});
   rows.Children.Add(row);
  }
  Refresh();
 }
 static void Offer(int min,int cost){
  var b=new Button{Content=min+" min    ·    "+cost+" pts",Margin=new Thickness(0,4,8,0)};
  Get<UniformGrid>("Shop").Children.Add(b);
  b.Click+=delegate{
   if(pass||(!s.Developer&&(!s.Guard||s.Points<cost))){MessageBox.Show(pass?"A pass is already active.":!s.Guard?"Enable app restrictions first.":"You need "+(cost-s.Points)+" more points.");return;}
   if(MessageBox.Show(s.Developer?"Test a "+min+" minute pass?":"Spend "+cost+" points to unlock apps for "+min+" minutes now?","Redeem pass",MessageBoxButton.YesNo)==MessageBoxResult.Yes&&s.Spend(min,cost,DateTime.UtcNow)){running=false;Save();Draw();}
  };
 }
 static void Tick(){
  if(s.Update(DateTime.Now)||pass!=(s.ActiveUntil>DateTime.UtcNow)){Save();Draw();}
  UpdateNow(DateTime.Now);bool blocked=s.Blocking&&!pass&&Blocked();
  var input=new Input{size=8};
  idle=blocked||!GetLastInputInfo(ref input)||unchecked((uint)Environment.TickCount-input.time)>=300000;
  if(running&&!idle&&!pass){
   current.Seconds++;s.Focus++;
   if(current.Done){s.Finish(current);Save();Draw();}
   else if(current.Seconds%10==0)Save();
  }
  Remind(DateTime.Now);EveningCheck(DateTime.Now);Refresh();
 }
 [STAThread]static void Main(string[] args){
  if(args.Contains("--test")){Test();if(args.Contains("--preview")){s=new State();s.Schedule(new Plan{Name="Study mathematics",At=540,Minutes=45,Repeat=4,Mask=21,Start=s.Date});var day=s.Date.AddDays((8-(int)s.Date.DayOfWeek)%7);Planner(day,s.On(day).First(),true);WeekPreview(day);ReminderPreview();s.WriteNote(day,"Review chapter 4 and finish the practice quiz.","The shorter sessions helped me stay focused.");NotesEditor(day,w,delegate{},true);DailyPreview();}return;}
  bool first;
  using(var mutex=new Mutex(true,"Local\\FocusOSStudy",out first)){
   if(!first){MessageBox.Show("FocusOS is already running.");return;}
   Directory.CreateDirectory(folder);
   try{if(File.Exists(file)){using(var f=File.OpenRead(file))s=(State)xml.Deserialize(f);}else s=new State();}
   catch(Exception e){MessageBox.Show("Cannot read "+file+" . Check the .bak copy. "+e.Message);return;}
   s.ImportTaskDefaults();s.Update(DateTime.Now);
   var app=new Application();
   w=(Window)System.Windows.Markup.XamlReader.Load(typeof(Focus).Assembly.GetManifestResourceStream("Main.xaml"));
   SetIcon();Setup();SetupReminders();SetupDaily();SetupDeveloper();Protect();Navigation();if(args.Contains("--startup"))w.WindowState=WindowState.Minimized;
   Get<Button>("Start").Click+=delegate{running=!running;if(running)current.SnoozeUntil=default(DateTime);Save();Refresh();};
   Get<Button>("Add").Click+=delegate{
    int m;var box=Get<TextBox>("TitleBox");
    if(box.Text.Trim()==""||!int.TryParse(Get<TextBox>("Minutes").Text,out m)||m<1||m>180){MessageBox.Show("Enter a task name and 1–180 minutes.");return;}
    s.Jobs.Add(new Job{Name=box.Text.Trim(),Minutes=m});box.Clear();Save();Draw();
   };
   Offer(10,30);Offer(30,80);Offer(60,150);
   Draw();var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
   timer.Tick+=delegate{Tick();};timer.Start();
   app.SessionEnding+=delegate{exiting=true;};w.Closing+=(sender,e)=>{if(s.Blocking&&!exiting){e.Cancel=true;w.WindowState=WindowState.Minimized;}else timer.Stop();Save();};app.Run(w);
  }
 }
 static void SetIcon(){
  using(var stream=typeof(Focus).Assembly.GetManifestResourceStream("FocusOS.png")){
   w.Icon=System.Windows.Media.Imaging.BitmapFrame.Create(stream,System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
  }
 }
 static void Test(){TestDaily();TestPersonalization();TestReminders();TestPlanner();TestTools();
  if(Normalize("https://School.Instructure.com/courses/123?test=1")!="school.instructure.com")throw new Exception();
  var salt=RandomKey();if(Digest("123456",salt)==Digest("654321",salt))throw new Exception();
  var a=new State{Streak=6,Focus=3600,Guard=true};
  var j=new Job{Name="Study",Minutes=60,Seconds=3600};a.Jobs.Add(j);a.Finish(j);
  if(a.Points!=175||a.Ice!=1||a.Streak!=7)throw new Exception();
  if(!a.Spend(30,80,DateTime.UtcNow)||a.Spend(30,80,DateTime.UtcNow)||a.Points!=95)throw new Exception();
  a.Update(a.Date.AddDays(2));if(a.Ice!=0||a.Streak!=7)throw new Exception();
  a.Update(a.Date.AddDays(1));if(a.Streak!=0||a.Points!=95)throw new Exception();
  using(var stream=new MemoryStream()){xml.Serialize(stream,a);stream.Position=0;if(((State)xml.Deserialize(stream)).Points!=95)throw new Exception();}
  var b=new State{Guard=true,Change=DateTime.UtcNow.AddHours(24),PendingGuard=false};
  b.Update(DateTime.Now.AddHours(23));if(!b.Guard)throw new Exception();
  b.Update(DateTime.Now.AddHours(25));if(b.Guard)throw new Exception();
  var c=new State{Focus=3600};
  c.Jobs.AddRange(new[]{j,j,new Job{Minutes=5},new Job{Minutes=5}});c.Finish(j);
  if(c.Qualified)throw new Exception();
  c.Jobs[2]=j;c.Finish(j);if(!c.Qualified||c.Streak!=1)throw new Exception();
  var window=(Window)System.Windows.Markup.XamlReader.Load(typeof(Focus).Assembly.GetManifestResourceStream("Main.xaml"));
  if(a.Earned.Count!=1||a.Frozen.Count!=1||Suggest("youtube").First()!="youtube.com"||Suggest("canvas").First()!="instructure.com")throw new Exception();
  w=window;SetIcon();s=a;Navigation();Offer(10,30);Draw();w.Measure(new Size(980,790));w.Arrange(new Rect(0,0,980,790));
  a.Filter=true;a.Guard=true;a.Until=DateTime.MinValue;Draw();
  if(!policy.StartsWith("on\n"))throw new Exception();
  a.Developer=true;Draw();if(policy!="off")throw new Exception("Developer web");a.Developer=false;a.Recovery=true;a.Until=DateTime.UtcNow.AddMinutes(5);Draw();if(policy!="off")throw new Exception();
  a.Recovery=false;Draw();if(policy!="off")throw new Exception();
  for(int i=0;i<6;i++){Get<TabControl>("Pages").SelectedIndex=i;w.UpdateLayout();}
  for(int i=1;i<=2;i++)using(var sound=Wave(i)){if(sound.Length!=44+24*44100)throw new Exception();new System.Media.SoundPlayer(sound).Load();}
 }
}



















