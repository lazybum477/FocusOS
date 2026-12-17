using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

public class DayNote {
 public List<string> Checked=new List<string>();
 public IEnumerable<string> Lines(){
  var seen=new Dictionary<string,int>();
  foreach(var line in Goals.Split('\n').Select(x=>x.Trim()).Where(x=>x.Length>0)){
   if(!seen.ContainsKey(line))seen[line]=0;
   yield return (++seen[line]).ToString()+"|"+line;
  }
 }
 public DateTime Date;
 public string Goals="",Reflection="";
 public string Summary(){return (String.IsNullOrWhiteSpace(Goals)?Reflection:Goals).Trim().Split('\n')[0].Trim();}
}
public partial class State {
 public List<DayNote> Notes=new List<DayNote>();
 public DayNote NoteFor(DateTime d){return Notes.Find(n=>n.Date==d.Date);}
 public void WriteNote(DateTime date,string goals,string reflection){
  var prior=NoteFor(date);Notes.RemoveAll(n=>n.Date==date.Date);
  if(!String.IsNullOrWhiteSpace(goals)||!String.IsNullOrWhiteSpace(reflection))
  {
   var entry=new DayNote{Date=date.Date,Goals=goals,Reflection=reflection};
   if(prior!=null)entry.Checked=entry.Lines().Intersect(prior.Checked).ToList();
   Notes.Add(entry);
  }
 }
}
partial class Focus {
 static void NotesEditor(DateTime date,Window owner,Action updated,bool preview=false,bool reflect=false){
  var dialog=new Window{Owner=preview?null:owner,Title="Daily notes",Width=520,MaxHeight=SystemParameters.WorkArea.Height-30,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,FontSize=15};
  var body=new StackPanel{Margin=new Thickness(24)};
  var root=Shell(dialog,new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  var header=new DockPanel();var close=CloseIcon(dialog.Close);DockPanel.SetDock(close,Dock.Right);header.Children.Add(close);
  var title=Caption("Daily notes",23,"#FFFFFF");title.FontWeight=FontWeights.SemiBold;title.MouseLeftButtonDown+=delegate{dialog.DragMove();};
  header.Children.Add(title);body.Children.Add(header);body.Children.Add(Caption(date.ToString("dddd, MMMM d, yyyy"),14,"#BEB2FF"));
  var n=s.NoteFor(date)??new DayNote();
  Func<string,string,TextBox> field=(heading,value)=>{
   var t=Caption(heading,15,"#F4F5FF");t.Margin=new Thickness(0,19,0,7);body.Children.Add(t);
   var box=new TextBox{Text=value,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Height=112,Padding=new Thickness(12)};
   body.Children.Add(box);return box;
  };
  var goals=field("Objectives  ·  one per line",n.Goals);var reflection=field("How the day went",n.Reflection);
  var bottom=new DockPanel{Margin=new Thickness(0,18,0,0)};
  var done=ControlButton("Done",dialog.Close,"#7058E8");DockPanel.SetDock(done,Dock.Right);bottom.Children.Add(done);
  var status=Caption("Notes save automatically on this device.",13);bottom.Children.Add(status);body.Children.Add(bottom);
  if(preview){RenderPanel(root,520,"notes-preview.png");return;}
  var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(600)};
  bool dirty=false;
  Action flush=delegate{
   timer.Stop();if(!dirty)return;
   s.WriteNote(date,goals.Text,reflection.Text);dirty=false;Save();status.Text="Saved on this device";CalendarView();DrawObjectives();updated();
  };
  timer.Tick+=delegate{flush();};
  TextChangedEventHandler change=delegate{dirty=true;status.Text="Saving…";timer.Stop();timer.Start();};
  goals.TextChanged+=change;reflection.TextChanged+=change;
  dialog.Closing+=delegate{flush();};
  dialog.PreviewKeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Escape)dialog.Close();};
  if(reflect)dialog.Loaded+=delegate{reflection.Focus();reflection.CaretIndex=reflection.Text.Length;};
  dialog.ShowDialog();
 }
 static void RenderPanel(FrameworkElement root,int width,string path){
  root.Measure(new Size(width,850));root.Arrange(new Rect(0,0,width,root.DesiredSize.Height));root.UpdateLayout();
  var image=new System.Windows.Media.Imaging.RenderTargetBitmap(width,(int)root.ActualHeight+1,96,96,PixelFormats.Pbgra32);
  image.Render(root);
  var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(image));
  using(var stream=System.IO.File.Create(path))encoder.Save(stream);
 }
 static void TestPersonalization(){
  var legacy=new State{AutoStart=true};
  legacy.Schedule(new Plan{Start=legacy.Date,At=480,Minutes=20,Repeat=1});
  legacy.ImportTaskDefaults();
  if(!legacy.Jobs.Single().Automatic||!legacy.On(legacy.Date.AddDays(1)).Single().Automatic)throw new Exception("Legacy defaults");
  legacy.Jobs.Single().Automatic=false;legacy.ImportTaskDefaults();
  if(legacy.Jobs.Single().Automatic)throw new Exception("Per-task exception");
  var a=new State();var d=a.Date;
  a.WriteNote(d,"Review algebra","Finished practice");a.WriteNote(d.AddDays(-1),"","Yesterday");
  a.Schedule(new Plan{Start=d,Minutes=30,At=630,Automatic=true,Repeat=1});
  a.Jobs[0].SnoozeUntil=DateTime.UtcNow.AddMinutes(5);
  using(var stream=new System.IO.MemoryStream()){xml.Serialize(stream,a);stream.Position=0;a=(State)xml.Deserialize(stream);}
  if(a.NoteFor(d).Summary()!="Review algebra"||a.Jobs[0].SnoozeUntil==default(DateTime)||!a.On(d.AddDays(1)).Single().Automatic)throw new Exception("Personalization");
  a.WriteNote(d,"","");a.Update(d.AddDays(1));
  if(a.Notes.Count!=1||a.Jobs[0].SnoozeUntil!=default(DateTime)||!a.Jobs[0].Automatic)throw new Exception("Daily reset");
 }
}


