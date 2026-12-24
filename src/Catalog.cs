using System;
using System.IO;
using System.Collections.Generic;
using System.Media;
using System.Text;

partial class Maroc {
 static string[] title={},feed={},radioNames={},radioUrls={};
 static int invalid;
 static SoundPlayer startup;
 static int startupLevel=35;
 static void ReadList(string file,bool tv,out string[] names,out string[] urls){
  var keys=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  var n=new List<string>(); var u=new List<string>();
  string path=Path.Combine(root,file);
  try{
   int number=0;
   foreach(string raw in File.ReadLines(path,Encoding.UTF8)){
    number++;
    string row=raw.Trim();
    if(row==""||row.StartsWith("#"))continue;
    int pos=row.IndexOf('=');
    string label=pos<1?"":row.Substring(0,pos).Trim();
    string url=row.Substring(pos+1).Trim();
    Uri uri;
    bool valid=label.Length>0 && label.Length<=40 && label.IndexOfAny(Path.GetInvalidFileNameChars())<0 &&
       url.Length<2048 && url.IndexOfAny(new[]{'"','\\','\r','\n','\0',' '})<0 &&
       Uri.TryCreate(url,UriKind.Absolute,out uri) && uri.UserInfo=="" && uri.HostNameType==UriHostNameType.Dns &&
       !uri.IsLoopback && (tv?(uri.Scheme=="https"||uri.Scheme=="http"):DirectRadio.Valid(url)) && keys.Add(label);
    if(!valid){Log(file+" line "+number+" ignored (invalid or duplicate)");invalid++;continue;}
    n.Add(label);u.Add(url);
   }
  }catch(IOException){invalid++;Log("Cannot read "+file);}
  names=n.ToArray(); urls=u.ToArray();
 }
 static void LoadCatalog(){
  invalid=0;
  ReadList("Channels.txt",true,out title,out feed);
  ReadList("Radio.txt",false,out radioNames,out radioUrls);
  captions[0]=title.Length+" channels"; captions[1]=radioNames.Length+" stations";
  string path=Path.Combine(root,"StartupVolume.txt");
  int level;
  if(File.Exists(path)&&int.TryParse(File.ReadAllText(path).Trim(),out level))startupLevel=Math.Max(0,Math.Min(100,level));
  Log("Catalog: "+title.Length+" TV, "+radioNames.Length+" radio, "+invalid+" skipped");
 }
 void LoadStations(){stations=radioNames;urls=radioUrls;}
 static string ChannelUrl(int i){
  var uri=new Uri(feed[i]);
  if(uri.Scheme=="https"&&uri.Host=="snrt.player.easybroadcast.io"&&uri.AbsolutePath.StartsWith("/events/"))return uri.AbsoluteUri;
  return uri.Scheme+"://player.example/live.html#"+Uri.EscapeDataString(uri.AbsoluteUri);
 }
 static void Chime(){
  try{
   int level=startupLevel,saved;
   string volume=Path.Combine(root,"RoomVolume.txt");
   if(File.Exists(volume)&&int.TryParse(File.ReadAllText(volume),out saved))level=Math.Min(level,saved);
   if(level<=0)return;
   byte[] pcm=File.ReadAllBytes(Path.Combine(root,"Startup.wav"));
   if(pcm.Length<44||BitConverter.ToInt16(pcm,20)!=1||BitConverter.ToInt16(pcm,34)!=16||Encoding.ASCII.GetString(pcm,36,4)!="data")return;
   for(int i=44;i+1<pcm.Length;i+=2){
    int scaled=BitConverter.ToInt16(pcm,i)*level/100;
    pcm[i]=(byte)scaled;pcm[i+1]=(byte)(scaled>>8);
   }
   startup=new SoundPlayer(new MemoryStream(pcm));startup.Load();startup.Play();
  }catch(Exception){Log("Startup sound unavailable");}
 }
}
