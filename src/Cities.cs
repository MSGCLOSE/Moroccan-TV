using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
partial class Maroc {
 static readonly string[] cities={"Marrakech","Essaouira","Chefchaouen","Casablanca","Rabat","Fès"};
 static Color C(params int[] values){return Ink(values[theme]);}
 static Color Accent{get{return C(0xffc176,0x65f4da,0xb5dcff,0xffdf89,0xffb0b0,0xa3edb2);}}
 static Color Midnight{get{return C(0x210f1a,0x051e2e,0x0c1541,0x0b1b26,0x291328,0x08201d);}}
 static Color Stone{get{return C(0x9f4128,0x0e706f,0x3157aa,0x906022,0x9f3656,0x187455);}}
 static Color Sky{get{return C(0x643053,0x095f90,0x313592,0x24527c,0x63295e,0x155756);}}
 static Color Horizon{get{return C(0xff9754,0x77d6c2,0x93cfff,0xf8bb72,0xf28c88,0xdaca84);}}
 static void R(Graphics g,Color c,float x,float y,float w,float h){using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);}
 static void Line(Graphics g,Color c,float w,float x,float y,float a,float b){using(var p=new Pen(c,w))g.DrawLine(p,x,y,a,b);}
 static void Arch(Graphics g,Color c,float x,float y,float w,float h){Disc(g,c,x+w/2,y+w/2,w/2);R(g,c,x,y+w/2,w,h-w/2);}
 static void Tower(Graphics g,int x,int y,int w,Color c,bool crown){
  R(g,c,x,y,w,148-y);R(g,Color.FromArgb(95,Midnight),x+w*.7f,y,w*.3f,148-y);
  R(g,c,x-2,y,w+4,3);R(g,Accent,x,y+5,w,1);
  for(int j=0;j<3;j++)Arch(g,Accent,x+2+j*w*.225f,y+10,w*.145f,6);
  using(var pen=new Pen(Color.FromArgb(80,Accent),.65f)){
   for(int i=0;i<4;i++)for(int j=0;j<3;j++){
    float a=x+w*(.16f+.19f*j),b=y+23+i*6;
    g.DrawPolygon(pen,new[]{new PointF(a,b-3),new PointF(a+2,b),new PointF(a,b+3),new PointF(a-2,b)});
   }
  }
  if(crown){
   R(g,c,x+w*.28f,y-13,w*.44f,14);
   Poly(g,c,new PointF(x+w*.24f,y-13),new PointF(x+w*.5f,y-19),new PointF(x+w*.76f,y-13));
   Line(g,c,1,x+w*.5f,y-30,x+w*.5f,y-15);
   for(int i=0;i<3;i++)Disc(g,c,x+w*.5f,y-20-4*i,2-i*.45f);
  }else for(int i=0;i<6;i++)R(g,c,x+i*w/6,y-4,w/9,5);
 }
 static void Palm(Graphics g,float x,float y,float k,float t){
  var s=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(k,k);
  using(var p=new Pen(Midnight,4))g.DrawBezier(p,0,0,1,20,8,38,7,74);
  for(int i=-4;i<=4;i++){
   float end=i*7+(float)Math.Sin(t+i)*1.7f,h=-18+Math.Abs(i)*8;
   using(var path=new GraphicsPath()){path.AddBezier(0,0,end*.4f,-14,end,-10,end,h);path.AddBezier(end,h,end*.86f,-4,end*.4f,-8,0,2);using(var b=new SolidBrush(Midnight))g.FillPath(b,path);}
  }g.Restore(s);
 }
 static void CityScene(Graphics g,float t){
  var dark=Midnight;var mid=Stone;
  if(theme==0||theme==2||theme==5){
   for(int k=0;k<3;k++){
    PointF[] ridge=new PointF[70];for(int i=0;i<68;i++)ridge[i]=new PointF(i*10,(theme==2?68:102)+k*17+(float)(Math.Sin(i*.43+k)*11+Math.Cos(i*1.86)*3+Math.Cos(i*.17+k)*9));
    ridge[68]=new PointF(670,185);ridge[69]=new PointF(0,185);Poly(g,Color.FromArgb(80+k*45,dark),ridge);
   }
  }
  if(theme==0){
   for(int i=0;i<28;i++){int x=244+i*15,y=120+i*13%21;R(g,mid,x,y,16,44);R(g,Accent,x+3,y+4,2,4);}
   Tower(g,480,58,24,dark,true);
   for(int j=0;j<12;j++){int x=305+j*20;R(g,dark,x,136,21,38);Poly(g,dark,new PointF(x-3,136),new PointF(x+10,126-j%3*3),new PointF(x+23,136));R(g,Accent,x+2,136,4,3);}
   Palm(g,560,92,1.12f,t);Palm(g,592,110,.7f,t);Palm(g,329,110,.7f,t);
  }
  if(theme==1||theme==3){
   R(g,Sky,0,124,640,56);
   for(int i=0;i<75;i++){float x=(i*73+8*(float)Math.Sin(i+t*2))%640;R(g,Color.FromArgb(90,Accent),x,125+i*11%35,5+i%21,1);}
   if(theme==1){
    R(g,dark,470,99,190,31);
    for(int j=0;j<23;j++)R(g,dark,470+j*8,94,5,6);
    for(int j=0;j<8;j++)Arch(g,Sky,475+j*19,111,10,20);
    for(int j=0;j<2;j++){int x=500+j*73;R(g,dark,x,78,36,52);for(int i=0;i<5;i++)R(g,dark,x+i*8,73,5,6);for(int i=0;i<3;i++)R(g,Accent,x+6+i*10,85,3,5);}
    for(int i=0;i<3;i++){float x=320+i*60,y=134+i%2*12+(float)Math.Sin(t*2+i)*2;Line(g,dark,1,x,y-46,x,y);Poly(g,Paper(),new PointF(x-2,y-44),new PointF(x-25,y-6),new PointF(x-2,y-6));Poly(g,dark,new PointF(x-30,y-4),new PointF(x+17,y-4),new PointF(x+10,y+3),new PointF(x-20,y+3));}
   }else{
    R(g,dark,345,121,295,9);R(g,Paper(),406,90,166,32);
    Poly(g,Ink(0x105957),new PointF(399,92),new PointF(442,71),new PointF(529,71),new PointF(581,92));
    for(int i=0;i<12;i++)Arch(g,mid,410+i*13,101,9,21);
    Tower(g,511,43,26,Ink(0x245759),true);
    for(int i=0;i<2;i++){int x=403+148*i;R(g,mid,x,86,18,36);Arch(g,dark,x+3,96,12,26);}
    Palm(g,605,83,1.4f,t);
   }
  }
  if(theme==2){
   for(int j=0;j<3;j++)for(int i=0;i<18;i++){
    int x=250+i*24+j*8,y=64+j*29+i*13%21+Math.Abs(i-10)*3;
    Color c=Ink(new[]{0x5788dd,0x355dbb,0x779fe4,0x254695}[(i+j*3)%4]);
    R(g,c,x,y,25,58);R(g,Color.FromArgb(110,dark),x+17,y,7,58);R(g,Paper(),x-1,y,26,1);
    if(i%3==0)Poly(g,Ink(0xb05942),new PointF(x-3,y),new PointF(x+11,y-9),new PointF(x+26,y));
    Arch(g,dark,x+4,y+15,8,19);R(g,Accent,x+6,y+5,3,5);
   }
   Tower(g,481,69,15,Ink(0x254695),true);
   for(int i=0;i<10;i++)Disc(g,Ink(0xd76496),583+i*5,104+(float)Math.Sin(i*4)*9,6);
  }
  if(theme==4){
   R(g,mid,292,127,350,42);Tower(g,421,59,41,Ink(0xa94732),false);
   R(g,Paper(),501,99,85,38);Poly(g,Ink(0x126459),new PointF(495,100),new PointF(544,73),new PointF(592,100));
   for(int i=0;i<5;i++)Arch(g,dark,506+i*16,107,11,28);
   for(int i=0;i<17;i++){float x=297+i*20,y=124+(i%3)*5;R(g,dark,x,y,8,38);R(g,dark,x-2,y-3,12,5);}
   Palm(g,608,103,.9f,t);
  }
  if(theme==5){
   for(int i=0;i<24;i++)R(g,mid,296+i*15,103+i*17%22,16,60);
   Tower(g,372,83,17,mid,true);
   for(int i=0;i<2;i++){int x=412+i*126;R(g,Ink(0x174645),x,78,44,77);for(int j=0;j<6;j++)R(g,Ink(0x174645),x+j*8,73,4,6);}
   R(g,Ink(0x174645),452,63,92,91);
   for(int i=0;i<12;i++)R(g,Ink(0x174645),452+8*i,58,4,6);
   for(int i=0;i<3;i++){int w=i==1?58:27,x=i==1?469:i==0?423:546,y=i==1?78:99;
    Arch(g,Accent,x-3,y-3,w+6,85);Arch(g,Sky,x,y,w,82);Arch(g,Ink(0x0c373d),x+3,y+3,w-6,81);Arch(g,Horizon,x+6,y+7,w-12,80);}
   for(int i=0;i<7;i++)Rosette(g,458+13*i,69,7,t,Accent,150);
  }
  for(int i=0;i<4;i++){float x=329+19*i+8*(float)Math.Sin(t),y=48+7*(i%3);using(var p=new Pen(dark,1.1f))g.DrawLines(p,new[]{new PointF(x-5,y-2),new PointF(x,y+1),new PointF(x+5,y-2)});}
 }
 static readonly Dictionary<string,Bitmap> art=new Dictionary<string,Bitmap>();
 static Bitmap Logo(string id){
  Bitmap cached;if(art.TryGetValue(id,out cached))return cached;
  string name=id.Substring(2);
  if(name.IndexOfAny(Path.GetInvalidFileNameChars())>=0)return null;
  string path=Path.Combine(root,id[0]=='R'?"StationArt":"ChannelArt",name);
  foreach(string ext in new[]{".png",".jpg"})if(File.Exists(path+ext)){
   try{using(var img=Image.FromFile(path+ext)){
    if(img.Width>4096||img.Height>4096)break;
    float scale=Math.Min(152f/img.Width,88f/img.Height);
    cached=new Bitmap(Math.Max(1,(int)(img.Width*scale)),Math.Max(1,(int)(img.Height*scale)));
    using(var canvas=Graphics.FromImage(cached)){canvas.InterpolationMode=InterpolationMode.HighQualityBicubic;canvas.DrawImage(img,0,0,cached.Width,cached.Height);}
    art[id]=cached;return cached;
   }}catch(Exception){break;}
  }
  art[id]=null;return null;
 }
 static void Badge(Graphics g,string id,int x,int y){
  var img=Logo(id);if(img==null){Center(g,id[0]=='R'?"FM":"TV",x,y,12,Accent,true);return;}
  bool dark=id=="T MBC Drama"||id=="T MBC Action"||id=="T MBC 4"||id=="T MBC Max"||id=="T Al Arabiya"||id=="T Rotana Cinema";
  Box(g,x-23,y-13,46,26,8,Ink(dark?0x243451:0xe3e8ef));
  float w=img.Width*.26f,h=img.Height*.26f;g.DrawImage(img,x-w/2,y-h/2,w,h);
 }
 static void TestCities(){
  using(var bmp=new Bitmap(960,630))using(var g=Graphics.FromImage(bmp)){
   g.ScaleTransform(.5f,.5f);
   for(theme=0;theme<6;theme++){var save=g.Save();g.TranslateTransform(theme%3*640,theme/3*360);g.SetClip(new Rectangle(0,0,640,360));page=0;PaintHome(g,0);g.Restore(save);}
   theme=0;g.ResetTransform();R(g,Midnight,0,360,960,270);
   for(int i=0;i<title.Length+radioNames.Length;i++){
    bool fm=i>=title.Length;string id=Id(fm,fm?i-title.Length:i);if(Logo(id)==null)throw new Exception("Missing "+id);
    var s=g.Save();g.TranslateTransform(51+i%9*106,393+i/9*66);g.ScaleTransform(2,2);Badge(g,id,0,0);g.Restore(s);
   }
   bmp.Save(Path.Combine(root,"cities.png"));
  }
 }
}
