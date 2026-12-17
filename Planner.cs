using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

public class Plan { public bool Automatic;
 public string Id=Guid.NewGuid().ToString(),Name;
 public int Minutes,Repeat,Mask,At=-1;
 public DateTime Start,End=DateTime.MaxValue;
 public List<DateTime> Skip=new List<DateTime>();
 public bool Due(DateTime d){
  if(d<Start||d>=End||Skip.Contains(d))return false;
  switch(Repeat){
   case 1:return true;
   case 2:return d.DayOfWeek!=DayOfWeek.Saturday&&d.DayOfWeek!=DayOfWeek.Sunday;
   case 4:return (Mask&(1<<(((int)d.DayOfWeek+6)%7)))!=0;
   case 3:return d.DayOfWeek==Start.DayOfWeek;
   default:return d==Start;
  }
 }
 public Job Create(){return new Job{Automatic=Automatic,At=At,Name=Name,Minutes=Minutes,PlanId=Id};}
}
public class PastDay {
 public DateTime Day;
 public List<Job> Items;
}
public partial class State {
 public List<Plan> Plans=new List<Plan>();
 public List<PastDay> Past=new List<PastDay>();
 public List<Job> On(DateTime d){
  if(d==Date)return Jobs;
  if(d>Date)return Plans.Where(p=>p.Due(d)).Select(p=>p.Create()).ToList();
  var saved=Past.Find(x=>x.Day==d);
  return saved==null?new List<Job>():saved.Items;
 }
 public void Schedule(Plan p){
  Plans.Add(p);if(p.Due(Date))Jobs.Add(p.Create());
 }
 public bool Edit(Job j,DateTime day,Plan next,bool following){
  if(day<Date||j.Done||next.Minutes<1||next.Minutes>180||next.Minutes*60<=j.Seconds||String.IsNullOrWhiteSpace(next.Name))return false;
  Plan old=Plans.Find(p=>p.Id==j.PlanId);
  if(day==Date?!Jobs.Contains(j):old==null||!old.Due(day))return false;
  next.Start=day;
  if(old!=null&&old.Repeat!=0){
   if(!following)next.Repeat=0;
   else{
    next.End=old.End;
    next.Skip=old.Skip.Where(d=>d>day).ToList();
   }
  }
  if(next.Repeat==4&&next.Mask==0)return false;
  if(!next.Due(day)&&j.Seconds>0)return false;
  if(old!=null){
   if(following||old.Repeat==0)old.End=day;
   else old.Skip.Add(day);
  }
  Plans.Add(next);
  if(day==Date){
   if(!next.Due(day))Jobs.Remove(j);
   else{if(j.At!=next.At){j.NotifiedAt=-1;j.SnoozeUntil=default(DateTime);}j.Automatic=next.Automatic;j.At=next.At;j.Name=next.Name;j.Minutes=next.Minutes;j.PlanId=next.Id;}
  }
  return true;
 }
 public void Cancel(Job j,DateTime d,bool series){
  if(d<Date)return;
  var p=Plans.Find(x=>x.Id==j.PlanId);
  bool keep=d==Date&&j.Seconds>0;
  if(p!=null){
   if(series)p.End=keep?d.AddDays(1):d;
   else if(!keep)p.Skip.Add(d);
  }
  if(!keep&&d==Date)Jobs.Remove(j);
 }
}
partial class Focus {
 static void TestPlanner(){
  var start=new DateTime(2027,1,4);
  var schedule=new State{Date=start};
  schedule.Schedule(new Plan{Start=start,Name="Reading",Minutes=45,At=540,Repeat=1});
  if(!schedule.MoveTask(schedule.Jobs[0],start,start,Slot(612))||schedule.Jobs.Single().At!=615||schedule.On(start.AddDays(1)).Single().At!=540)throw new Exception("Timed move");
  using(var mem=new System.IO.MemoryStream()){xml.Serialize(mem,schedule);mem.Position=0;schedule=(State)xml.Deserialize(mem);}
  if(schedule.Jobs.Single().At!=615||!schedule.MoveTask(schedule.Jobs.Single(),start,start,-1)||schedule.Jobs.Single().At!=-1)throw new Exception("Anytime");
  var edits=new State{Date=start};
  edits.Schedule(new Plan{Name="Study",Start=start,Minutes=25,Repeat=1});
  var one=start.AddDays(4);
  if(!edits.Edit(edits.On(one)[0],one,new Plan{Name="Read",Minutes=10},false))throw new Exception("Single edit");
  var split=start.AddDays(2);
  if(!edits.Edit(edits.On(split)[0],split,new Plan{Name="Math",Minutes=40,Repeat=4,Mask=21},true))throw new Exception("Series edit");
  if(edits.On(start.AddDays(1)).Single().Name!="Study"||edits.On(split).Single().Minutes!=40||edits.On(split.AddDays(1)).Count!=0||edits.On(one).Single().Name!="Read"||edits.On(start.AddDays(7)).Single().Name!="Math")throw new Exception("Series boundary");
  var active=edits.Jobs.Single();active.Seconds=150;
  if(edits.Edit(active,start,new Plan{Name="X",Minutes=2},false)||!edits.Edit(active,start,new Plan{Name="New",Minutes=20},false)||edits.Jobs.Single().Seconds!=150)throw new Exception("Focus preservation");
  var mon=new DateTime(2027,1,4);var sample=new State{Date=mon};
  sample.Schedule(new Plan{Name="Read",Start=mon,Minutes=15,Repeat=4,Mask=21});
  for(int i=0;i<14;i++)if(sample.On(mon.AddDays(i)).Count!=((i%7==0||i%7==2||i%7==4)?1:0))throw new Exception("MWF");
  if(!sample.MoveTask(sample.Jobs[0],mon,mon.AddDays(1))||sample.Jobs.Count!=0)throw new Exception("Move today");
  var wed=mon.AddDays(2);
  if(!sample.MoveTask(sample.On(wed)[0],wed,mon)||sample.On(wed).Count!=0||sample.Jobs.Count!=1)throw new Exception("Move future");
  sample.Jobs[0].Seconds=5;
  if(sample.MoveTask(sample.Jobs[0],mon,wed))throw new Exception("Started");
  using(var stream=new System.IO.MemoryStream()){xml.Serialize(stream,sample);stream.Position=0;sample=(State)xml.Deserialize(stream);}
  sample.Update(mon.AddDays(1));if(sample.Jobs.Count!=1||sample.On(wed).Count!=0||sample.On(wed.AddDays(7)).Count!=1)throw new Exception("Move persisted");
  var monday=new DateTime(2027,1,4);var a=new State{Date=monday};
  for(int r=0;r<4;r++)a.Schedule(new Plan{Name="Task",Minutes=20,Start=monday,Repeat=r});
  if(a.Jobs.Count!=4||a.On(monday.AddDays(5)).Count!=1||a.On(monday.AddDays(7)).Count!=3)throw new Exception("Repeat");
  a.Jobs[0].Seconds=60;
  a.Cancel(a.On(monday.AddDays(1))[0],monday.AddDays(1),false);
  a.Update(monday.AddDays(1));if(a.Jobs.Count!=1||a.On(monday)[0].Seconds!=60)throw new Exception("Skip");
  a.Cancel(a.Jobs[0],a.Date,true);
  using(var stream=new System.IO.MemoryStream()){xml.Serialize(stream,a);stream.Position=0;a=(State)xml.Deserialize(stream);}
  a.Update(monday.AddDays(7));a.Update(a.Date);
  if(a.Jobs.Count!=2||a.Jobs.Any(j=>j.Seconds!=0))throw new Exception("Rollover");
 }
}





