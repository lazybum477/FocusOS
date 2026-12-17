using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Microsoft.Win32;

public partial class State {
 public List<DateTime> Earned=new List<DateTime>(), Frozen=new List<DateTime>();
 public void MarkDay(){if(Qualified&&!Earned.Contains(Date.Date))Earned.Add(Date.Date);}
}
partial class Focus {
 static DateTime month=DateTime.Today;
 static readonly string[] sites=("youtube.com youtu.be music.youtube.com youtube-nocookie.com instructure.com canvas.instructure.com canvaslms.com google.com docs.google.com drive.google.com classroom.google.com scholar.google.com mail.google.com accounts.google.com calendar.google.com meet.google.com microsoft.com login.microsoftonline.com office.com outlook.office.com teams.microsoft.com onedrive.live.com khanacademy.org wikipedia.org quizlet.com desmos.com wolframalpha.com coursera.org edx.org chatgpt.com github.com stackoverflow.com notion.so zoom.us canva.com duolingo.com spotify.com reddit.com discord.com twitch.tv netflix.com").Split(' ');
 static IEnumerable<string> Suggest(string query){
  var q=query.Trim().ToLowerInvariant();
  if(q=="canvas")yield return "instructure.com";
  foreach(var host in sites.Where(h=>h.Contains(q)).OrderByDescending(h=>h.StartsWith(q)).ThenBy(h=>h.Length))yield return host;
  if(System.Text.RegularExpressions.Regex.IsMatch(q,"^[a-z0-9][a-z0-9-]{1,61}$"))yield return q+".com";
 }
 static void Navigation(){
  Get<Button>("WeekMode").Click+=delegate{weekly=true;CalendarView();Get<ScrollViewer>("Hours").ScrollToVerticalOffset(420);};
  Get<Button>("MonthMode").Click+=delegate{weekly=false;CalendarView();};
  w.PreviewDragOver+=(o,e)=>{if(dragJob!=null)Ghost(e,dragJob.At);};
  Get<Button>("Prev").Click+=delegate{month=weekly?month.AddDays(-7):month.AddMonths(-1);CalendarView();};
  Get<Button>("NextMonth").Click+=delegate{month=weekly?month.AddDays(7):month.AddMonths(1);CalendarView();};
  Get<Button>("Today").Click+=delegate{month=DateTime.Today;CalendarView();};
  var search=Get<TextBox>("FindSite");var list=Get<TextBox>("Hosts");var options=Get<WrapPanel>("Suggestions");
  Action<string> add=host=>{
   try{list.Text=Normalize(list.Text+"\n"+host);search.Clear();list.ScrollToEnd();search.Focus();Set("SiteHint","Added to draft. Save website rules to apply.");}
   catch(FormatException){Set("SiteHint","Check the address or the list below.");}
  };
  Action refresh=delegate{
   options.Children.Clear();
   foreach(var entry in Suggest(search.Text).Distinct().Take(5)){
    var host=entry;
    var b=new Button{Content=host,Margin=new Thickness(0,6,6,0),Padding=new Thickness(10,6,10,6)};
    b.Click+=delegate{add(host);};options.Children.Add(b);
   }
  };
  search.TextChanged+=delegate{refresh();Set("SiteHint","Pick a suggestion or paste a full address.");};refresh();
  Action submit=delegate{
   string q=search.Text.Trim();
   if(q.Contains("."))add(q);
   else if(q.Length>0&&Suggest(q).Any())add(Suggest(q).First());
  };
  Get<Button>("AddSite").Click+=delegate{submit();};
  search.KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;submit();}};
 }
 static Func<string> AppPicker(StackPanel panel,string initial){
  var chosen=new HashSet<string>(initial.Split(',').Select(x=>x.Trim()).Where(x=>x!=""),StringComparer.OrdinalIgnoreCase);
  var apps=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  foreach(var name in chosen)apps[name]=name;
  Action<string,string> include=(path,label)=>{
   if(String.IsNullOrWhiteSpace(path))return;
   path=System.Text.RegularExpressions.Regex.Replace(path.Trim(),@",\s*-?\d+$","").Trim('"');
   if(!path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||!File.Exists(path))return;
   string name=Path.GetFileNameWithoutExtension(path);
   if(name.Contains(",")||name.StartsWith("unins",StringComparison.OrdinalIgnoreCase))return;
   apps[name]=String.IsNullOrWhiteSpace(label)?name:label+"  ·  "+name;
  };
  foreach(var proc in Process.GetProcesses())using(proc)try{
   if(proc.MainWindowHandle!=IntPtr.Zero&&proc.Id!=self)apps[proc.ProcessName]=proc.ProcessName+"  ·  open";
  }catch(Exception){}
  foreach(var root in new[]{Registry.CurrentUser,Registry.LocalMachine})
   foreach(var prefix in new[]{@"SOFTWARE\",@"SOFTWARE\WOW6432Node\"})
    foreach(var part in new[]{"App Paths","Uninstall"})
     try{using(var reg=root.OpenSubKey(prefix+@"Microsoft\Windows\CurrentVersion\"+part)){
      if(reg==null)continue;
      foreach(var sub in reg.GetSubKeyNames())try{using(var k=reg.OpenSubKey(sub)){
       if(part=="App Paths")include(k.GetValue("") as string,null);
       else include(k.GetValue("DisplayIcon") as string,k.GetValue("DisplayName") as string);
      }}catch(Exception){}
     }}catch(Exception){}
  var bar=new DockPanel();panel.Children.Add(bar);
  var browse=new Button{Content="Browse .exe…",Padding=new Thickness(10,5,10,5)};DockPanel.SetDock(browse,Dock.Right);bar.Children.Add(browse);
  var search=new TextBox{Padding=new Thickness(6)};bar.Children.Add(search);
  var rows=new StackPanel();panel.Children.Add(new ScrollViewer{Content=rows,Height=215,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  var total=new TextBlock{Margin=new Thickness(0,6,0,0)};panel.Children.Add(total);
  Action update=delegate{total.Text=chosen.Count+" allowed   ·   "+apps.Count+" detected or saved";};
  Action draw=delegate{
   rows.Children.Clear();
   foreach(var item in apps.Where(a=>a.Value.IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0).OrderByDescending(a=>chosen.Contains(a.Key)).ThenBy(a=>a.Value)){
    string key=item.Key;
    var cb=new CheckBox{IsChecked=chosen.Contains(key),Content=item.Value,ToolTip=key+".exe",Margin=new Thickness(4,5,4,5)};
    cb.Click+=delegate{if(cb.IsChecked==true)chosen.Add(key);else chosen.Remove(key);update();};
    rows.Children.Add(cb);
   }
   update();
  };
  browse.Click+=delegate{
   var dlg=new OpenFileDialog{Filter="Applications|*.exe"};
   if(dlg.ShowDialog()!=true)return;
   include(dlg.FileName,null);string key=Path.GetFileNameWithoutExtension(dlg.FileName);
   if(apps.ContainsKey(key))chosen.Add(key);search.Clear();draw();
  };
  search.TextChanged+=delegate{draw();};draw();
  return ()=>String.Join(", ",chosen.OrderBy(x=>x));
 }
}




