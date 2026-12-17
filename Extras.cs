using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using System.Media;

partial class Focus {
 static void Setup(){
  Get<Button>("Rules").Click+=delegate{Get<TabControl>("Pages").SelectedIndex=3;};
  Get<Button>("Configure").Click+=delegate{if(Verify())Rules();};
  Get<Button>("Startup").Click+=delegate{
   try{System.Diagnostics.Process.Start("explorer.exe",Environment.GetFolderPath(Environment.SpecialFolder.Startup));}
   catch(Exception e){MessageBox.Show(e.Message);}
  };
  Get<Button>("Rescue").Click+=delegate{
   if(!s.Blocking||s.Until>DateTime.UtcNow||!Verify())return;
   if(MessageBox.Show("Pause restrictions and focus tracking for five minutes? This will appear in your history.","Emergency access",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
   s.Recovery=true;s.Until=DateTime.UtcNow.AddMinutes(5);running=false;s.Record("Emergency access • 5 minutes");Save();Draw();
  };
  Get<Button>("Rain").Click+=delegate{Sound(1,25);};
  Get<Button>("Surf").Click+=delegate{Sound(2,40);};
 }
 static SoundPlayer player;
 static int playing;
 static void Sounds(){
  Get<Button>("Rain").Content=playing==1?"Stop rain":(s.OwnedSounds&1)>0?"Play rain":"Unlock • 25 pts";
  Get<Button>("Surf").Content=playing==2?"Stop waves":(s.OwnedSounds&2)>0?"Play waves":"Unlock • 40 pts";
  Get<Button>("Rescue").IsEnabled=s.Blocking&&!pass;
 }
 static void Sound(int id,int price){
  bool buy=(s.OwnedSounds&id)==0;
  if(buy&&!s.Developer&&s.Points<price){MessageBox.Show("You need "+(price-s.Points)+" more points.");return;}
  if(buy&&MessageBox.Show(s.Developer?"Try this sound with test points?":"Spend "+price+" points to permanently unlock this sound and play it now?","Study sounds",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
  int old=playing;playing=0;
  try{
   if(player!=null){player.Stop();player.Dispose();player=null;}
   if(old!=id){
    player=new SoundPlayer(Wave(id));player.Load();player.PlayLooping();playing=id;
    if(buy&&s.Developer)s.TestSounds|=id;else if(buy){s.Points-=price;s.Sounds|=id;s.Record((id==1?"Rain":"Ocean waves")+" unlocked   −"+price+" pts");Save();}
   }
  }catch(Exception e){MessageBox.Show("Audio unavailable. "+e.Message);}
  Draw();
 }
 static MemoryStream Wave(int id){
  const int rate=22050,n=rate*24;
  var m=new MemoryStream();var b=new BinaryWriter(m);
  b.Write(0x46464952);b.Write(36+n*2);b.Write(0x45564157);b.Write(0x20746d66);b.Write(16);
  b.Write((short)1);b.Write((short)1);b.Write(rate);b.Write(rate*2);b.Write((short)2);b.Write((short)16);
  b.Write(0x61746164);b.Write(n*2);
  var rand=new Random(27);double low=0,mid=0,drop=0,phase=0,freq=0;
  for(int i=0;i<n;i++){
   double noise=rand.NextDouble()*2-1,t=i/(double)rate;
   low+=.023*(noise-low);mid+=.32*(noise-mid);
   if(rand.NextDouble()<.001){drop=rand.NextDouble()*.13;freq=.2+rand.NextDouble()*.72;phase=0;}
   phase+=freq;drop*=.994;
   double surge=.55+.32*Math.Sin(t*Math.PI/4)+.12*Math.Sin(t*Math.PI/3);
   double value=id==1?.35*mid+.45*low+.05*noise+drop*Math.Sin(phase):surge*(1.25*low+.21*mid);
   b.Write((short)(10000*value*Math.Min(1,Math.Min(i,n-1-i)/150.0)));
  }
  m.Position=0;return m;
 }
}




