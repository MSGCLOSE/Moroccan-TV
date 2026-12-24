using System;
using System.IO;

partial class Maroc {
 static bool legacy=File.Exists(Path.Combine(root,"Legacy.txt"));
 readonly Finder decoderPicker=new Finder();
 int decoderAt,previousDecoder=-1;
 readonly byte[] low=new byte[640*360*3];

 // Legacy ports consume three equal, separate Y, Cr, Cb planes.
 static void ToLegacy(byte[] hd,byte[] dst){
  const int pixels=640*360,full=1920*1080;
  for(int y=0;y<360;y++)
   for(int x=0;x<640;x++){
    int i=y*640+x,xx=x*3+1,yy=y*3+1;
    int chroma=(yy/2)*960+xx/2;
    dst[i]=hd[yy*1920+xx];
    dst[pixels+i]=hd[full+chroma];
    dst[2*pixels+i]=hd[full+full/4+chroma];
   }
 }
 void PickLegacy(bool cycle){
  if(!cycle && modeSet && locked==!away && unchecked(now-decoderAt)<400)return;
  decoderAt=now;
  int id=0;
  try {
   if(!away){
    string path=Environment.GetEnvironmentVariable("MOROCCAN_TV_LOG");
    if(String.IsNullOrWhiteSpace(path))path=Path.Combine(root,@"..\logs\long-run.err");
    int hint=mem.ReadInt32(64);
    if(hint!=decoderPicker.signal){decoderPicker.signal=hint;decoderPicker.waitSignal=now;}
    if(File.Exists(path))id=decoderPicker.Pick(path,gamepid,cycle,now);
   }
   if(id==previousDecoder)return;
   File.WriteAllText(Path.Combine(root,"Decoder.txt"),id+" 1920 1088",System.Text.Encoding.ASCII);
   Log("Legacy TV decoder "+id);
   previousDecoder=id;modeSet=true;locked=!away;
  }catch(IOException){}
 }
}
