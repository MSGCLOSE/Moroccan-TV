using System;
using System.IO;
using System.Threading;
partial class Maroc {
 static HomeAudio sound;
 static void Cue(int id){if(sound!=null)sound.cue=id;}
 static void StartAudio(){
  try{sound=new HomeAudio();sound.Begin();}catch(Exception){Log("Menu audio unavailable");sound=null;}
 }
 static void AudioLevel(int level){
  if(sound==null)return;
  sound.volume=Math.Max(0,Math.Min(100,level));
 }
 static void StopAudio(){if(sound!=null){sound.device.Stop();sound=null;}}
 sealed class HomeAudio:Stream {
  public DirectRadio device=new DirectRadio();

  public volatile int volume;
  public int cue;
  int click=44,current;

  byte[][] data=new byte[4][];
  public HomeAudio(){
   int i=1;foreach(string file in new[]{"Move","Select","Back"}){
    var d=File.ReadAllBytes(Path.Combine(root,file+".wav"));
    if(d.Length<48||d.Length%4!=0||BitConverter.ToInt32(d,24)!=48000||BitConverter.ToInt16(d,22)!=2||BitConverter.ToInt16(d,34)!=16||BitConverter.ToInt32(d,36)!=0x61746164)throw new InvalidDataException();
    data[i++]=d;
   }
  }
  public void Begin(){device.StartMenu(this);}
  public override int Read(byte[] buf,int offset,int count){
   int next=Interlocked.Exchange(ref cue,0);if(next!=0){current=next;click=44;}
   double scale=volume*.01;
   for(int j=offset;j<offset+count;j+=4){

    for(int k=0;k<4;k+=2){
     double value=0;
     if(current>0)value+=BitConverter.ToInt16(data[current],click+k)*scale;
     int v=(int)Math.Max(-32768,Math.Min(32767,value));
     buf[j+k]=(byte)v;buf[j+k+1]=(byte)(v>>8);
    }

    if(current>0){click+=4;if(click>=data[current].Length)current=0;}
   }
   return count;
  }
  public override bool CanRead{get{return true;}}public override bool CanSeek{get{return false;}}public override bool CanWrite{get{return false;}}
  public override long Length{get{throw new NotSupportedException();}}public override long Position{get{throw new NotSupportedException();}set{throw new NotSupportedException();}}
  public override void Flush(){} public override long Seek(long a,SeekOrigin b){throw new NotSupportedException();} public override void SetLength(long n){throw new NotSupportedException();}public override void Write(byte[] b,int o,int n){throw new NotSupportedException();}
 }
 static void TestHomeAudio(){
  var a=new HomeAudio();var buf=new byte[1920];a.volume=40;for(int i=0;i<6;i++)a.Read(buf,0,buf.Length);
  if(Array.Exists(buf,x=>x!=0))throw new Exception("Loop did not stop");
  for(int j=1;j<=3;j++){a.cue=j;bool heard=false;for(int i=0;i<50;i++){a.Read(buf,0,buf.Length);heard|=Array.Exists(buf,x=>x!=0);}if(!heard)throw new Exception("No cue");}
  Log("Quiet home and remote cues passed");
 }
}
