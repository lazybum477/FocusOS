using System;
using System.Linq;
using System.Security.Cryptography;
using System.Net;
using System.Net.Sockets;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Threading;

public partial class State {
 public string Salt,Hash,Backup;
 public int Attempts;
 public DateTime Retry;
 public bool Filter;
 public string Hosts="instructure.com\naccounts.google.com\nlogin.microsoftonline.com";
}
partial class Focus {
 static string RandomKey(){
  var bytes=new byte[16];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(bytes);
  return BitConverter.ToString(bytes).Replace("-","");
 }
 static string Digest(string value,string salt){
  using(var k=new Rfc2898DeriveBytes(value,Encoding.ASCII.GetBytes(salt),120000,HashAlgorithmName.SHA256))
   return Convert.ToBase64String(k.GetBytes(32));
 }
 static string Prompt(string title,string text,bool twice){
  var d=new Window{Owner=w,Title=title,Width=430,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  var p=new StackPanel{Margin=new Thickness(22)};d.Content=p;
  p.Children.Add(new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap});
  var a=new PasswordBox{Margin=new Thickness(0,12,0,12),Padding=new Thickness(6),MaxLength=32};p.Children.Add(a);
  var b=new PasswordBox{Margin=a.Margin,Padding=a.Padding,MaxLength=12};
  if(twice){p.Children.Add(new TextBlock{Text="Confirm PIN"});p.Children.Add(b);}
  var ok=new Button{Content="Continue",IsDefault=true,Padding=new Thickness(8)};p.Children.Add(ok);
  ok.Click+=delegate{
   if(twice&&(!Regex.IsMatch(a.Password,@"^[0-9]{6,12}$")||a.Password!=b.Password)){MessageBox.Show("Enter the same 6–12 digits twice.");return;}
   d.DialogResult=true;
  };
  StyledDialog(d);d.Loaded+=delegate{a.Focus();};return d.ShowDialog()==true?a.Password:null;
 }
 static bool Verify(){
  if(String.IsNullOrEmpty(s.Hash))return true;
  if(s.Retry>DateTime.UtcNow){MessageBox.Show("Please wait one minute after five failed attempts.");return false;}
  var input=Prompt("Trusted person","Enter the trusted person's PIN or the one-time recovery code.",false);
  if(input==null)return false;
  var hash=Digest(input.ToUpperInvariant(),s.Salt);
  if(hash==s.Hash||hash==s.Backup){
   if(hash==s.Backup){s.Hash=s.Backup=s.Salt=null;s.Record("PIN reset by recovery code");MessageBox.Show("PIN removed. Set a new PIN in Settings.");}
   s.Attempts=0;Save();SecurityStatus();return true;
  }
  if(++s.Attempts>=5){s.Retry=DateTime.UtcNow.AddMinutes(1);s.Attempts=0;}
  Save();MessageBox.Show("Incorrect PIN or recovery code.");return false;
 }
 static void Pin(){
  if(!Verify())return;
  var input=Prompt("Set trusted PIN","Hand the keyboard to your trusted person. Choose 6–12 digits. Protects pauses, apps and websites. Setting a PIN cancels pending rule changes.",true);
  if(input==null)return;
  var key=RandomKey();
  if(MessageBox.Show("Trusted person: store this one-time reset code separately. It will only appear now.\n\n"+key+"\n\nHave you saved it?","Save recovery code",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
  s.Salt=RandomKey();s.Hash=Digest(input,s.Salt);s.Backup=Digest(key,s.Salt);
  s.Change=default(DateTime);s.Record("PIN set • pending app changes cleared");Save();Draw();
 }
 static string Normalize(string raw){
  var domains=raw.Split(new[]{',',' ','\n','\r','\t'},StringSplitOptions.RemoveEmptyEntries).Select(item=>{
   Uri uri;
   if(!Uri.TryCreate(item.Contains("://")?item:"https://"+item,UriKind.Absolute,out uri)||uri.UserInfo!=""||(uri.Scheme!="http"&&uri.Scheme!="https"))throw new FormatException();
   var host=uri.IdnHost.ToLowerInvariant().TrimEnd('.');
   if(!Regex.IsMatch(host,@"^[a-z0-9-]+(\.[a-z0-9-]+)+$")||host.Length>253)throw new FormatException();
   return host;
  }).Distinct().ToArray();
  if(domains.Length<1||domains.Length>100)throw new FormatException();
  return String.Join("\n",domains);
 }
 static volatile string policy="off";
 static long contact;
 static bool unavailable;
 static void SecurityStatus(){
  Get<Button>("Pin").Content=String.IsNullOrEmpty(s.Hash)?"Set trusted PIN":"Change trusted PIN";
  Get<Button>("RemovePin").Visibility=String.IsNullOrEmpty(s.Hash)?Visibility.Collapsed:Visibility.Visible;
  policy=s.Filter&&s.Blocking&&!pass?"on\n"+s.Hosts:"off";
  Set("Connection",unavailable?"Local connection unavailable":DateTime.UtcNow.Ticks-Interlocked.Read(ref contact)<TimeSpan.FromSeconds(75).Ticks?"Browser connected • "+(policy=="off"?"filter inactive":"study list active"):"No recent browser connection");
 }
 static bool listening; static void Listen(){
  if(!s.Filter||listening)return;
  try{
   var listener=new TcpListener(IPAddress.Loopback,48371);listener.Start();listening=true;unavailable=false;
   var thread=new Thread(delegate(){
    while(true){
     try{using(var client=listener.AcceptTcpClient()){
      client.ReceiveTimeout=1500;client.SendTimeout=1500;
      using(var stream=client.GetStream()){
       var header=new StringBuilder();
       while(header.Length<8192){
        int c=stream.ReadByte();if(c<0)break;header.Append((char)c);
        if(c==10&&header.ToString().EndsWith("\r\n\r\n"))break;
       }
       string h=header.ToString();if(!Regex.IsMatch(h,@"(?i)\r\nX-FocusOS: study\r\n"))continue;
       if(!h.StartsWith("GET /focus HTTP/1.1\r\n")||!Regex.IsMatch(h,@"(?i)\r\nHost: 127\.0\.0\.1:48371\r\n"))continue;
       if(Regex.IsMatch(h,@"(?i)\r\nOrigin: (?!chrome-extension://[a-p]{32}\r\n)"))continue;
       var body=policy;
       var data=Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: text/plain\r\nCache-Control: no-store\r\nConnection: close\r\nContent-Length: "+body.Length+"\r\n\r\n"+body);
       stream.Write(data,0,data.Length);Interlocked.Exchange(ref contact,DateTime.UtcNow.Ticks);
      }
     }}catch(IOException){}catch(SocketException){}
    }
   });thread.IsBackground=true;thread.Start();
  }catch(SocketException){unavailable=true;}
 }
 static void Protect(){
  Get<Button>("Pin").Click+=delegate{Pin();};
  Get<Button>("RemovePin").Click+=delegate{if(Verify()){s.Hash=s.Salt=s.Backup=null;Save();Draw();}};
  var list=Get<TextBox>("Hosts");list.Text=s.Hosts;
  var filter=Get<CheckBox>("Filter");filter.IsChecked=s.Filter;
  Get<Button>("SaveSites").Click+=delegate{
   string hosts;
   try{hosts=Normalize(list.Text);}catch(FormatException){MessageBox.Show("Enter 1–100 valid domains or web addresses, one per line.");return;}
   if(!Verify())return;
   s.Hosts=hosts;list.Text=hosts;s.Filter=filter.IsChecked==true;Listen();s.Record("Website rules saved");Save();Draw();
   MessageBox.Show("Saved. Click the FocusOS browser extension to sync now. Filtering requires strict mode.");
  };
  Get<Button>("Folder").Click+=delegate{System.Diagnostics.Process.Start("explorer.exe",Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Browser"));};
  Listen();
 }
}



