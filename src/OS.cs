using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;

partial class Maroc {
 static int page,cursor,theme,lang,selection;
 static bool still;
 static string note="";
 static int toast;
 static string pref=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TVMaroc","SmartTV","home.txt");
 static List<string> fav=new List<string>(),history=new List<string>();
 static string L(string a,string b){return lang==0?a:b;}
 static string[] Labels(){return new[]{L("Live TV","TV directe"),"Radio","YouTube","Twitch","Kick","Discord",L("Favorites","Favoris"),L("Recent","Récents"),L("Settings","Réglages"),"GTA TV"};}
 static string Id(bool fm,int n){return (fm?"R ":"T ")+(fm?radioNames:title)[n];}
 static int Find(string id){return Array.IndexOf(id.StartsWith("R ")?radioNames:title,id.Substring(2));}
 static void SaveOS(){
  try{Directory.CreateDirectory(Path.GetDirectoryName(pref));var lines=new List<string>{theme+" "+lang+" "+(still?1:0)};foreach(string s in fav)lines.Add("F "+s);foreach(string s in history)lines.Add("H "+s);File.WriteAllLines(pref,lines.ToArray());}catch(IOException){Log("OS settings not saved");}
 }
 static void LoadOS(){
  if(!File.Exists(pref))return;
  try{foreach(string s in File.ReadAllLines(pref)){
   if(s.Length==5&&s[0]>='0'&&s[0]<='5'&&s[2]>='0'&&s[2]<='1'){theme=s[0]-48;lang=s[2]-48;still=s[4]=='1';}
   else if(s.Length>4&&(s.StartsWith("F ")||s.StartsWith("H "))&&Find(s.Substring(2))>=0)(s[0]=='F'?fav:history).Add(s.Substring(2));
  }}catch(IOException){}
 }
 static void Remember(bool fm,int n){if(n<0||n>=(fm?radioNames:title).Length)return;string id=Id(fm,n);history.Remove(id);history.Insert(0,id);if(history.Count>12)history.RemoveAt(12);SaveOS();}
 static List<string> Items(){
  if(page==7)return new List<string>(fav);if(page==8)return new List<string>(history);
  var a=new List<string>();if(page==9){a.AddRange(new[]{L("City","Ville"),L("Language","Langue"),L("Motion","Animation"),L("Brightness","Luminosité"),L("Volume","Volume"),L("Clear recent stations","Effacer les récents")});return a;}
  bool fm=page==2;for(int i=0;i<(fm?radioNames:title).Length;i++)a.Add(Id(fm,i));return a;
 }
 static void Toast(string m){note=m;toast=unchecked(now+1750);}
 static int MoveOS(int i,int x,int y){if(y!=0)return i<6?6+Math.Min(3,i*4/6):Math.Min(5,(i-6)*6/4);return i<6?(i+6+x)%6:6+(i-6+4+x)%4;}
 static string OSKey(int x,int y,bool ok,bool back,ref int volume,ref int light){
  Cue(back?3:ok?2:1);toast=0;
  if(back){page=cursor=0;return "";}
  if(page==0){
   selection=MoveOS(selection,x,y);
   if(ok){if(selection==9)return "exit";if(selection>=2&&selection<=5)return "web"+selection;page=selection+1;cursor=0;}return "";
  }
  var list=Items();if(list.Count==0){if(ok)page=0;return "";}
  cursor=(cursor+y+list.Count)%list.Count;
  if(page==9){
   int d=x!=0?x:ok?1:0;if(d==0)return "";
   switch(cursor){
    case 0:theme=(theme+d+6)%6;break;
    case 1:lang=1-lang;break;
    case 2:still=!still;break;
    case 3:light=Math.Max(30,Math.Min(100,light+d*5));break;
    case 4:volume=Math.Max(0,Math.Min(100,volume+d*5));break;
    case 5:if(ok){history.Clear();Toast(L("History cleared","Historique effacé"));}break;
   }SaveOS();return "";
  }
  string id=list[cursor];if(x!=0){
   if(fav.Contains(id)){fav.Remove(id);Toast(L("Removed","Retiré"));if(page==7)cursor=Math.Max(0,Math.Min(cursor,fav.Count-1));}
   else{fav.Add(id);Toast(L("Saved","Ajouté"));}SaveOS();
  }
  return ok?id:"";
 }
 static void Disc(Graphics g,Color c,float x,float y,float r){using(var b=new SolidBrush(c))g.FillEllipse(b,x-r,y-r,r*2,r*2);}
 static void Poly(Graphics g,Color c,params PointF[] pts){using(var b=new SolidBrush(c))g.FillPolygon(b,pts);}
 static void Vista(Graphics g,float t){
  g.Clear(Midnight);Smooth(g);
  var top=Sky;var horizon=Horizon;
  using(var bg=new LinearGradientBrush(new Rectangle(0,0,640,177),top,horizon,90f))g.FillRectangle(bg,0,0,640,176);
  float sun=92+(float)Math.Sin(t)*5;
  for(int i=7;i>0;i--)Disc(g,Color.FromArgb(8,Accent),459,sun,32+i*7);
  Disc(g,Ink(0xffe5b3),459,sun,33);
  for(int i=0;i<39;i++)Disc(g,Color.FromArgb(120+(int)(80*Math.Sin(i+t*2)),Color.White),i*113%640,6+i*47%82,.6f);
  CityScene(g,t);
  for(int j=0;j<3;j++)for(int i=0;i<5;i++)Rosette(g,14+i*56+j%2*28,15+j*54,35,t,Accent,35);
  using(var shade=new LinearGradientBrush(new Rectangle(0,0,405,180),Color.FromArgb(215,Midnight),Color.Transparent,0f))g.FillRectangle(shade,0,0,404,177);
  using(var floor=new LinearGradientBrush(new Rectangle(0,133,640,53),Color.Transparent,Midnight,90f))g.FillRectangle(floor,0,133,640,53);
  using(var sky=new LinearGradientBrush(new Rectangle(0,0,640,50),Color.FromArgb(165,Midnight),Color.Transparent,90f))g.FillRectangle(sky,0,0,640,50);
 }
 static void Glyph(Graphics g,int i,int x,int y){
  using(var pen=new Pen(Color.White,2)){pen.LineJoin=LineJoin.Round;pen.StartCap=pen.EndCap=LineCap.Round;
   if(i==0){g.DrawRectangle(pen,x-13,y-9,26,17);g.DrawLine(pen,x-6,y+12,x+6,y+12);Poly(g,Color.White,new PointF(x-3,y-5),new PointF(x+5,y),new PointF(x-3,y+4));}
   if(i==1)for(int n=-3;n<=3;n++){int h=new[]{3,6,10,4,8,5,2}[n+3];g.DrawLine(pen,x+n*4,y-h,x+n*4,y+h);}
   if(i==2){Box(g,x-16,y-10,32,21,10,Color.White);Poly(g,Ink(0xdd172d),new PointF(x-3,y-6),new PointF(x+6,y),new PointF(x-3,y+6));}
   if(i==3){g.DrawPolygon(pen,new[]{new Point(x-10,y-11),new Point(x+12,y-11),new Point(x+12,y+2),new Point(x+5,y+9),new Point(x-1,y+9),new Point(x-6,y+14),new Point(x-6,y+9),new Point(x-10,y+9)});for(int j=0;j<2;j++)g.DrawLine(pen,x+j*6,y-6,x+j*6,y);}
   if(i==4){string[] k={"11011","11110","11100","11110","11011"};using(var b=new SolidBrush(Ink(0x081e0f)))for(int n=0;n<25;n++)if(k[n/5][n%5]=='1')g.FillRectangle(b,x-11+n%5*5,y-10+n/5*4,5,4);}
   if(i==5){Disc(g,Color.White,x-9,y+4,6);Disc(g,Color.White,x+9,y+4,6);Box(g,x-13,y-8,26,15,12,Color.White);for(int j=-1;j<2;j+=2){Disc(g,Ink(0x5362dc),x+j*5,y,2.4f);g.DrawLine(pen,x+j*7,y-10,x+j*10,y-6);}}
  }
 }
 static int uiVolume=35,uiLight=75;
 static void PaintHome(Graphics g,int unused){
  float t=still?0:Phase();Vista(g,t);var labels=Labels();var pale=Ink(0xfff5e8);
  Emblem(g,35,24,13);TextAt(g,"Moroccan TV",54,12,16,pale,true);
  Center(g,DateTime.Now.ToString("HH:mm"),582,24,16,pale,true);
  if(page==0){
   TextAt(g,L("HOME   /   ","ACCUEIL   /   ")+cities[theme].ToUpperInvariant(),24,65,10,Accent,true);
   TextAt(g,L("Marhba bik","Bienvenue"),20,73,37,pale,true);
   TextAt(g,title.Length+L(" channels    ·    "," chaînes    ·    ")+radioNames.Length+L(" radio stations"," radios"),25,124,13,pale,false);
   int[] colors={0x137e7a,0xbd532c,0xdd172d,0x7945cb,0x59d96a,0x5362dc};
   for(int i=0;i<6;i++){
    int x=24+i*100,y=selection==i?164:169;
    if(selection==i){Box(g,x-3,y-3,98,82,19,Accent);Box(g,x-1,y-1,94,78,16,Midnight);}
    Box(g,x,y,92,76,15,Ink(colors[i]));Glyph(g,i,x+46,y+27);
    Center(g,labels[i],x+46,y+58,13,i==4?Midnight:Color.White,true);
   }
   for(int i=0;i<4;i++){int x=24+i*150;bool on=selection==i+6;Box(g,x,263,142,38,16,on?Accent:Color.FromArgb(23,Color.White));Center(g,labels[i+6],x+71,282,14,on?Midnight:pale,true);}
  }else{
   Box(g,17,47,page==9?303:606,265,22,Color.FromArgb(238,Midnight));
   TextAt(g,labels[page-1],30,58,22,pale,true);
   if(page==9){
    string[] landmarks={"Koutoubia","Skala de la Ville",L("The blue medina","La médina bleue"),L("Hassan II Mosque","Mosquée Hassan II"),L("Hassan Tower","Tour Hassan"),"Bab Bou Jeloud"};
    Center(g,cities[theme],472,211,26,pale,true);Center(g,landmarks[theme],472,244,15,Accent,true);
    for(int k=0;k<cities.Length;k++)Disc(g,k==theme?Accent:Color.FromArgb(90,pale),432+k*16,278,k==theme?4:2);
   }
   var rows=Items();int start=page==9?Math.Max(0,cursor-5):cursor/6*6;
   Center(g,rows.Count==0?"0":(cursor+1)+" / "+rows.Count,page==9?275:565,75,13,Accent,true);
   if(rows.Count==0){Center(g,L("No stations yet","Aucune station"),320,169,20,pale,true);Center(g,page==7?L("In TV or Radio, press Right to save a station.","Dans TV ou Radio, appuyez sur Droite."):L("Choose a station to start.","Choisissez une station."),320,200,14,Accent,false);}
   for(int j=start;j<Math.Min(rows.Count,start+6);j++){
    int y=94+(j-start)*35;bool on=j==cursor;Color fg=on?Midnight:pale;
    if(on)Box(g,30,y,page==9?278:580,32,12,Accent);
    if(page==9){
     string[] values={cities[theme],lang==0?"English":"Français",still?L("Off","Non"):L("On","Oui"),uiLight+"%",uiVolume+"%","OK"};
     TextAt(g,rows[j],44,y+5,15,fg,on);Center(g,values[j],249,y+16,13,fg,true);
    }else{
     string id=rows[j];Badge(g,id,59,y+16);
     TextAt(g,id.Substring(2),87,y+5,15,fg,on);if(fav.Contains(id))Center(g,"★",580,y+16,18,on?fg:Accent,true);
    }
   }
  }
  string help=page==0?L("Arrows   Move      Enter   Open","Flèches   Déplacer      Entrée   Ouvrir"):page==9?L("Left / Right   Adjust      Backspace   Home","Gauche / Droite   Modifier      Retour   Accueil"):L("Enter   Play      Right   ★      Backspace   Home","Entrée   Lire      Droite   ★      Retour   Accueil");
  TextAt(g,unchecked(toast-now)>0&&unchecked(toast-now)<2000?note:help,22,324,12,pale,true);
  TextAt(g,"Created by MSGCLOSE",485,325,11,Accent,true);
 }
 bool Shell(int x,int y,bool ok,bool back){
  if(!ok&&!back&&x==0&&y==0)return false;
  int light=brightness,v=vol;
  string action=OSKey(x,y,ok,back,ref v,ref light);uiAt=now-1200;
  if(light!=brightness)Adjust(light,true);
  if(v!=vol){vol=v;level=RoomLevel();try{File.WriteAllText(volumeFile,v.ToString());}catch(IOException){}}
  if(action=="exit"){Environment.ExitCode=42;Close();return true;}
  if(action.StartsWith("web")){Go((App)(selection+1));return true;}
  if(action.Length>0){
   int n=Find(action);if(n<0)return false;
   if(action.StartsWith("R ")){station=n;Go(App.Radio);}else{channel=n;Go(App.Live);}return true;
  }
  return false;
 }
 sealed class Preview:Form{
  Timer clock=new Timer();int start=now;
  public Preview(){
   Text="Moroccan TV   /   MSGCLOSE   /   Menu preview";ClientSize=new Size(1120,630);MinimumSize=new Size(640,400);DoubleBuffered=true;StartPosition=FormStartPosition.CenterScreen;BackColor=Color.Black;
   StartAudio();clock.Interval=42;clock.Tick+=delegate{AudioLevel(ContainsFocus?uiVolume:0);Invalidate();};clock.Start();
  }
  protected override void Dispose(bool disposing){if(disposing){StopAudio();clock.Dispose();}base.Dispose(disposing);}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;float z=Math.Min(ClientSize.Width/640f,ClientSize.Height/360f);
   g.TranslateTransform((ClientSize.Width-640*z)/2,(ClientSize.Height-360*z)/2);g.ScaleTransform(z,z);
   float t=unchecked(now-start)/1000f;if(t<2.6f)Boot(g,t);else PaintHome(g,0);if(uiLight<75)using(var shade=new SolidBrush(Color.FromArgb((75-uiLight)*3,Color.Black)))g.FillRectangle(shade,0,0,640,360);else if(uiLight>75)using(var light=new SolidBrush(Color.FromArgb((uiLight-75)*2,Color.White)))g.FillRectangle(light,0,0,640,360);
  }
  protected override bool ProcessCmdKey(ref Message m,Keys k){
   if(k==Keys.Escape){Close();return true;}
   start=now-4000;
   int x=k==Keys.Right||k==Keys.NumPad6?1:k==Keys.Left||k==Keys.NumPad4?-1:0;
   int y=k==Keys.Down||k==Keys.NumPad2?1:k==Keys.Up||k==Keys.NumPad8?-1:0;
   bool ok=k==Keys.Enter||k==Keys.NumPad5,back=k==Keys.Back||k==Keys.F8||k==Keys.NumPad0;
   if(!ok&&!back&&x==0&&y==0)return base.ProcessCmdKey(ref m,k);
   string a=OSKey(x,y,ok,back,ref uiVolume,ref uiLight);
   if(a.Length>0){if(a.Length>2&&a[1]==' ')Remember(a[0]=='R',Find(a));Toast(L("Menu preview   /   Playback in game","Aperçu   /   Lecture en jeu"));}
   Invalidate();return true;
  }
 }
 static void VerifyOS(){TestHomeAudio();TestCities();
  pref=Path.Combine(root,"checkprefs.txt");
  int v=35,b=75;
  OSKey(0,0,true,false,ref v,ref b);
  OSKey(1,0,false,false,ref v,ref b);
  string a=OSKey(0,0,true,false,ref v,ref b);
  if(Find(a)!=0||fav.Count!=1||!a.StartsWith("T "))throw new Exception("guide");
  Remember(false,0);history.Clear();fav.Clear();LoadOS();
  if(history.Count!=1||fav.Count!=1)throw new Exception("persistence");
  toast=0;
  foreach(int n in new[]{0,1,2,7,8,9}){
   page=n;cursor=0;
   using(var bmp=new Bitmap(960,540))using(var g=Graphics.FromImage(bmp)){
    g.ScaleTransform(1.5f,1.5f);PaintHome(g,0);bmp.Save(Path.Combine(root,"screen"+n+".png"));
   }
  }
  page=0;selection=4;if(OSKey(0,0,true,false,ref v,ref b)!="web4")throw new Exception("App");
  page=2;cursor=1;if(Find(OSKey(0,0,true,false,ref v,ref b))!=1)throw new Exception("Radio");
  page=9;cursor=3;OSKey(-1,0,false,false,ref v,ref b);if(b!=70)throw new Exception("Light");
  theme=1;
  using(var bmp=new Bitmap(1280,720))using(var g=Graphics.FromImage(bmp)){
   g.ScaleTransform(2,2);Smooth(g);Vista(g,1.2f);Banner(g,0,35,75,"LIVE");Hint(g);
   bmp.Save(Path.Combine(root,"LiveHUD.png"));
   float[] bars=new float[32];for(int i=0;i<32;i++)bars[i]=(float)Math.Abs(Math.Sin(i*.82)*Math.Cos(i*.13));
   RadioCard(g,0,radioNames,35,"Playing","",Path.Combine(root,"StationArt"),bars);
   bmp.Save(Path.Combine(root,"RadioHUD.png"));
   Boot(g,2.5f);bmp.Save(Path.Combine(root,"WelcomeHUD.png"));
  }
  Log("OS check passed");
 }
}
