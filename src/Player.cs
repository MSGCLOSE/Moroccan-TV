using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.IO.MemoryMappedFiles;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

sealed class PanelTV:Form {
 public PanelTV(){
  FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
  ShowInTaskbar=false;TopMost=true;BackColor=Color.Fuchsia;TransparencyKey=Color.Fuchsia;
  DoubleBuffered=true;
 }
 protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x080800A0;return p;}}
 protected override bool ShowWithoutActivation{get{return true;}}
 Bitmap screen;
 protected override void OnPaint(PaintEventArgs e){if(screen!=null)e.Graphics.DrawImageUnscaled(screen,0,0);}
 protected override void Dispose(bool disposing){if(disposing&&screen!=null){screen.Dispose();screen=null;}base.Dispose(disposing);}
 public unsafe Bitmap Project(Bitmap frame,PointF[] q,byte[] curve,out Rectangle box){
  float l=q[0].X,r=l,t=q[0].Y,b=t;
  foreach(var p in q){l=Math.Min(l,p.X);r=Math.Max(r,p.X);t=Math.Min(t,p.Y);b=Math.Max(b,p.Y);}
  box=Rectangle.FromLTRB((int)l,(int)t,(int)Math.Ceiling(r),(int)Math.Ceiling(b));
  if(box.Width<14||box.Height<9||box.Width>3000||box.Height>1800)return null;
  // Invert the screen quadrilateral's homography.
  double x0=q[0].X,y0=q[0].Y,ax=q[1].X-x0,ay=q[1].Y-y0,bx=q[2].X-x0,by=q[2].Y-y0,cx=q[3].X-x0,cy=q[3].Y-y0;
  double det=(ax-cx)*(by-cy)-(ay-cy)*(bx-cx);
  if(det>=-4)return null;
  double g=((cx-ax-bx)*(by-cy)-(cy-ay-by)*(bx-cx))/det;
  double h=((ax-cx)*(cy-ay-by)-(ay-cy)*(cx-ax-bx))/det;
  ax*=1+g;ay*=1+g;bx*=1+h;by*=1+h;
  double z=ax*by-bx*ay;if(z<1)return null;
  var dst=new Bitmap(box.Width,box.Height,PixelFormat.Format32bppArgb);
  var a=frame.LockBits(new Rectangle(Point.Empty,frame.Size),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
  var d=dst.LockBits(new Rectangle(Point.Empty,dst.Size),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
  int w=frame.Width,k=frame.Height;
  try{
   for(int j=0;j<box.Height;j++){
    double y=j+box.Top+.5-y0;
    byte* line=(byte*)d.Scan0+j*d.Stride;
    for(int i=0;i<box.Width;i++){
     double x=i+box.Left+.5-x0, u=x*by-y*bx,v=y*ax-x*ay,den=z-u*g-v*h;
     byte* pix=line+4*i;
     if(u<0||v<0||u>=den||v>=den){*(uint*)pix=0xffff00ff;continue;}
     byte* src=(byte*)a.Scan0+Math.Min(k-1,(int)(v*k/den))*a.Stride+4*Math.Min(w-1,(int)(u*w/den));
     pix[0]=curve[src[0]];pix[1]=curve[src[1]];pix[2]=curve[src[2]];pix[3]=255;
    }
   }
  }finally{frame.UnlockBits(a);dst.UnlockBits(d);}
  return dst;
 }
 public void ShowFrame(Bitmap source,PointF[] q,byte[] curve){
  Rectangle rect;var next=Project(source,q,curve,out rect);if(next==null){Hide();return;}
  var old=screen;screen=next;Bounds=rect;
  if(!Visible)Show();Invalidate();Update();if(old!=null)old.Dispose();
 }
}

partial class Maroc : Form {
 protected override CreateParams CreateParams {get{var cp=base.CreateParams;cp.ExStyle=(cp.ExStyle|0x80)&~0x40000;return cp;}}
  int homeSeq,ignoreUntil;
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr w);
 static string SearchUrl(string input){return "https://www.youtube.com/results?search_query="+Uri.EscapeDataString(input.Trim());}
 volatile bool searching;
 readonly int ownPid=Process.GetCurrentProcess().Id;
 IntPtr gameWindow;
 int searchStart;
 const string InlineSearch=@"(()=>{
 const field=[...document.querySelectorAll('input[name=search_query],input#search,input[type=search],ytd-searchbox input,yt-searchbox input,input[placeholder*=search i],input[aria-label*=search i],input[data-a-target=tw-input][placeholder*=search i]')].find(n=>n.offsetWidth>0&&!n.disabled&&['text','search'].includes(n.type));
 if(!field)return false;
 if(window.marocEnd)window.marocEnd();
 const initial=field.value;
 window.marocEditing=true;
 const finish=()=>{window.marocEditing=false;field.removeEventListener('keydown',key,true);field.removeEventListener('blur',finish);document.removeEventListener('yt-navigate-start',finish);delete window.marocEnd;};
 function key(e){
  if(e.isComposing)return;
  if(e.key==='Escape'){e.preventDefault();e.stopImmediatePropagation();field.value=initial;finish();field.blur();}
  else if(e.key==='Enter'){if(!location.hostname.endsWith('youtube.com')){setTimeout(finish,130);return;}e.preventDefault();e.stopImmediatePropagation();const q=field.value.trim();finish();field.blur();if(q)location.assign('https://www.youtube.com/results?search_query='+encodeURIComponent(q));}
 }
 window.marocEnd=()=>{finish();field.blur();};
 field.addEventListener('keydown',key,true);field.addEventListener('blur',finish);document.addEventListener('yt-navigate-start',finish);
 field.focus();field.select();return document.activeElement===field;
 })()";
 const string ChatField=@"[data-a-target=chat-input][contenteditable=true],[data-a-target=chat-input] [contenteditable=true],textarea[data-a-target=chat-input],#message-input[contenteditable=true],#message-input [contenteditable=true],[contenteditable=true][role=textbox],[contenteditable=true][data-slate-editor=true],[contenteditable=true].ProseMirror,[contenteditable=true][data-lexical-editor=true],textarea[placeholder*=chat i],textarea[placeholder*=message i],[contenteditable=true][data-placeholder*=message i]";
 static string ChatScript(int x,int y){
  return @"(()=>{const sel='"+ChatField+@"';
  const hit=document.elementFromPoint("+x+","+y+@");
  const field=(hit&&hit.closest(sel))||[...document.querySelectorAll(sel)].find(n=>n.offsetWidth&&n.offsetHeight&&!n.disabled);
  if(!field||field.disabled||field.getAttribute('aria-disabled')==='true')return false;
  if(window.marocEnd)window.marocEnd();
  function finish(){window.marocEditing=false;field.removeEventListener('keydown',key,true);field.removeEventListener('blur',finish);delete window.marocEnd;}
  function key(e){if(e.isComposing)return;if(e.key==='Escape'){e.preventDefault();field.blur();finish();}
   else if(e.key==='Enter'&&!e.shiftKey)setTimeout(finish,100);}
  field.focus();if(document.activeElement!==field&&!field.contains(document.activeElement))return false;
  window.marocEditing=true;window.marocEnd=finish;field.addEventListener('keydown',key,true);field.addEventListener('blur',finish);return true;})()";
 }
 async Task SearchVideos(bool chat=false,int cx=-1,int cy=-1){
  if(chat&&app!=App.Twitch&&app!=App.Kick&&app!=App.Discord)return;
  gameWindow=GetForegroundWindow();int pid;GetWindowThreadProcessId(gameWindow,out pid);
  if(pid!=gamepid||searching)return;
  if(tvFull)await ToggleFull();
  if(!Allowed(app,browser.CoreWebView2.Source))return;
  searching=true;wheelDelta=0;searchStart=now;
  try{
   if(!Visible)Show();
   mem.Write(80,unchecked((int)Handle.ToInt64()));mem.Write(76,1);
   for(int i=0;i<40&&mem.ReadInt32(76)<3;i++)await Task.Delay(15);
   int result=mem.ReadInt32(76);mem.Write(76,0);
   if(result==3&&GetForegroundWindow()==gameWindow)SetForegroundWindow(Handle);
   await Task.Delay(70);
   if(GetForegroundWindow()==Handle){Activate();browser.Focus();await Task.Delay(50);}
   if(GetForegroundWindow()!=Handle){Log("YouTube focus declined, handshake "+result+" visible "+Visible);EndSearch();return;}
   if(await browser.CoreWebView2.ExecuteScriptAsync(chat?ChatScript(cx,cy):InlineSearch)!="true"){Log("TV input field unavailable");EndSearch();return;}
   Log(chat?"TV chat focused":"TV search focused");
  }catch{EndSearch();throw;}
 }
 void EndSearch(){
  if(!searching)return;
  accountTyping=false;searching=false;wheelDelta=0;held[13]=held[101]=true;ignoreUntil=unchecked(now+350);
  if(GetForegroundWindow()==Handle&&gameWindow!=IntPtr.Zero)SetForegroundWindow(gameWindow);
  Log("TV input ended");
 }
 async Task TypingTick(){
  if(GetForegroundWindow()!=Handle||unchecked(now-searchStart)>120000||!Web(app)||mem.ReadInt32(8)==0||homeSeq!=mem.ReadInt32(68)||GetAsyncKeyState(119)<0){
   EndSearch();return;
  }
  try{
   if(accountTyping){
    if(!accountOpen||accountProblem||!AccountAddress(app,browser.CoreWebView2.Source)||GetAsyncKeyState(27)<0||mem.ReadInt32(52)!=0){EndSearch();return;}
    if(unchecked(now-searchStart)>650&&await browser.CoreWebView2.ExecuteScriptAsync(Editable)!="true"){EndSearch();return;}
    await AccountFrame();return;
   }
   if(await browser.CoreWebView2.ExecuteScriptAsync("window.marocEditing===true")!="true"){EndSearch();return;}
   if(unchecked(now-uiAt)<52)return;
   uiAt=now;
   using(var stream=new MemoryStream()){
    await browser.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg,stream);
    stream.Position=0;
    using(var image=Image.FromStream(stream))using(var bmp=new Bitmap(FW,FH,PixelFormat.Format32bppArgb)){
     using(var g=Graphics.FromImage(bmp)){if(image.Width==FW&&image.Height==FH)g.DrawImageUnscaled(image,0,0);else g.DrawImage(image,0,0,FW,FH);g.ScaleTransform(3,3);}
     Publish(bmp);
    }
   }
  }catch{EndSearch();}
 }
 static Color Paper(){return Ink(0xfff4de);}
 static Color Indigo(){return Ink(0x212c57);}
 static void Smooth(Graphics g){
  g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
 }
 static void KeysBar(Graphics g,int accent,params string[] items){
  Smooth(g);
  int count=items.Length/2,step=count==7?85:count==6?96:count==5?112:138;
  int width=step*count+16,x=(640-width)/2,y=308;
  Box(g,x,y+3,width,41,26,Color.FromArgb(85,15,19,49));
  Box(g,x,y,width,41,26,Paper());
  for(int i=0;i<count;i++){
   int l=x+9+i*step;string key=items[2*i];int kw=key.Length>3?52:key.Length==3?36:26;
   if(i!=0)using(var sep=new Pen(Ink(0xe1d6c4),.7f))g.DrawLine(sep,l-5,y+11,l-5,y+30);
   Box(g,l,y+11,kw,22,11,Ink(0xd8c9b2));
   Box(g,l,y+9,kw,22,11,items[2*i]=="F8"?Ink(0xbc482f):Ink(accent));
   Center(g,key,l+kw/2,y+20,12,Color.White,true);
   Center(g,items[2*i+1],l+kw+(step-kw-5)/2,y+20,12,Indigo(),true);
  }
 }
 static void WebHints(Graphics g,App a){
  int col=a==App.Twitch?0x7339b4:a==App.Kick?0x157052:a==App.YouTube?0xbd3448:0x4956be;
  if(a==App.YouTube)KeysBar(g,col,"1","Login","5","Click","9","Fill","3","Exit","F2","Search","F8","Home");
  else if(a==App.Discord)KeysBar(g,col,"1","Login","5","Click","F3","Chat","7","Back","F8","Home");
  else KeysBar(g,col,"1","Login","5","Click","9","Fill","3","Exit","F2","Search","F3","Chat","F8","Home");
 }
 void Hint(Graphics g){
  KeysBar(g,0x284b91,"4 / 6","Channel","PgUp","Louder","PgDn","Softer","+ / -","Light","F8","Home");
 }
 enum App { Home, Live, Radio, YouTube, Twitch, Kick, Discord }
 static bool Web(App a){return a==App.YouTube||a==App.Twitch||a==App.Kick||a==App.Discord;}
 static string Domain(App a){return a==App.Twitch?"twitch.tv":a==App.Kick?"kick.com":a==App.Discord?"discord.com":"youtube.com";}
 static bool Allowed(App a,string url){
  Uri u;string d=Domain(a);
  return Web(a)&&Uri.TryCreate(url,UriKind.Absolute,out u)&&u.Scheme=="https"&&(u.Host==d||u.Host.EndsWith("."+d,StringComparison.OrdinalIgnoreCase));
 }
 volatile App app=App.Home;
 int tile,station,uiAt,entered;
 
 string radioState="Select station";
 string[] stations={},urls={};
 string radioDir=Path.GetFullPath(Path.Combine(root,@"..\plugins\gta6-custom-radio"));
 static readonly string[] labels={"Live TV","Radio Maroc","YouTube","Twitch","Kick","Discord"};
 static readonly string[] captions={"Live TV","Radio","Browse videos","Live streams","Live streams","Servers & chat"};
 static readonly Color[] colors={Color.FromArgb(26,191,161),Color.FromArgb(112,91,226),Color.FromArgb(230,53,72),Color.FromArgb(133,68,218),Color.FromArgb(20,142,70),Color.FromArgb(54,124,208)};
 static void TextAt(Graphics g,string text,float x,float y,float size,Color col,bool bold){
  using(var f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
  using(var b=new SolidBrush(col))g.DrawString(text,f,b,x,y);
 }
 static void Box(Graphics g,int x,int y,int w,int h,int r,Color fill){
  using(var p=new System.Drawing.Drawing2D.GraphicsPath())using(var b=new SolidBrush(fill)){
   p.AddArc(x,y,r,r,180,90);p.AddArc(x+w-r,y,r,r,270,90);p.AddArc(x+w-r,y+h-r,r,r,0,90);p.AddArc(x,y+h-r,r,r,90,90);p.CloseFigure();g.FillPath(b,p);
  }
 }
 static Color Ink(int rgb){return Color.FromArgb(unchecked((int)0xff000000)|rgb);}
 static void Star(Graphics g,float cx,float cy,float r,Color c,float angle){
  PointF[] v=new PointF[16];
  for(int i=0;i<16;i++){double t=i*Math.PI/8+angle;double d=(i%2==0?1:.68)*r;
   v[i]=new PointF(cx+(float)(Math.Cos(t)*d),cy+(float)(Math.Sin(t)*d));}
  using(var pen=new Pen(c,Math.Max(.55f,r*.019f)))g.DrawPolygon(pen,v);
 }
 static float Phase(){return (Environment.TickCount&0x7fffffff)%24000*(float)(Math.PI*2/24000);}
 static void Rosette(Graphics g,float x,float y,float r,float phase,Color stone,int opacity){
  var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(r/32,r/32);
  PointF[] leaf={new PointF(0,-9),new PointF(6,-15),new PointF(0,-30),new PointF(-6,-15)};
  using(var rim=new Pen(Color.FromArgb(opacity,stone),.65f))
  using(var fill=new SolidBrush(stone)){
   for(int k=0;k<8;k++){
    int light=(int)(opacity*(.32+.24*Math.Cos(phase*2-k*Math.PI/4)));
    fill.Color=Color.FromArgb(light,k%2==0?stone:Ink(0xf4c27a));
    g.FillPolygon(fill,leaf);g.DrawPolygon(rim,leaf);g.RotateTransform(45);
   }
   g.RotateTransform(22.5f);g.DrawRectangle(rim,-12,-12,24,24);g.RotateTransform(45);g.DrawRectangle(rim,-12,-12,24,24);
  }
  Star(g,0,0,9,Color.FromArgb(opacity,Ink(0xffdd97)),phase);g.Restore(state);
 }
 static void Backdrop(Graphics g){
  g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
  using(var bg=new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0,0,W,H),Ink(0x083b38),Ink(0x060d18),36f))g.FillRectangle(bg,0,0,W,H);
  float phase=Phase();
  for(int row=0;row<5;row++)for(int col=0;col<9;col++){
   float t=phase*2+col*.57f+row*.72f;
   Rosette(g,col*82+(row%2)*41,10+row*82,42,t,Ink(0x63deb7),22+(int)(11*Math.Sin(t)));
  }
  
 }
 static void Emblem(Graphics g,int x,int y,int radius){
  Star(g,x,y,radius,Ink(0x7ff6cb),0);Star(g,x,y,radius*.83f,Ink(0xffcb74),.39f);
  using(var b=new SolidBrush(Ink(0xffefd4)))g.FillPolygon(b,new[]{new PointF(x-radius*.2f,y-radius*.31f),new PointF(x+radius*.32f,y),new PointF(x-radius*.2f,y+radius*.31f)});
 }
 static void Center(Graphics g,string text,int x,int y,int size,Color color,bool bold){
  using(var f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
  using(var brush=new SolidBrush(color))using(var fmt=new StringFormat()){fmt.Alignment=StringAlignment.Center;fmt.LineAlignment=StringAlignment.Center;g.DrawString(text,f,brush,x,y,fmt);}
 }
 static float Ease(float f){f=Math.Max(0,Math.Min(1,f));return f*f*(3-2*f);}
 int welcomeAt;
 static void Boot(Graphics g,float t=2.5f){
  Backdrop(g);
  float bloom=Ease(t/1.22f),reveal=Ease((t-.58f)/.80f),credit=Ease((t-1.02f)/.6f);
  float cy=172-43*reveal;
  for(int i=0;i<24;i++){
   float a=i*(float)Math.PI/12+t*.09f;
   float r=90+190*(1-Ease((t-i%4*.085f)/1.16f))+6*(float)Math.Sin(t*2+i);
   float x=320+r*(float)Math.Cos(a),y=cy+r*(float)Math.Sin(a);
   if(y>cy+55&&reveal>.1f)continue;
   var save=g.Save();g.TranslateTransform(x,y);g.RotateTransform(90*i+110*(1-bloom)+t*12);
   using(var br=new SolidBrush(Color.FromArgb((int)(165*(1-.6f*reveal)),Ink(i%3==0?0xffcd79:0x34deb6))))
    g.FillPolygon(br,new[]{new PointF(-4,0),new PointF(0,-9),new PointF(4,0),new PointF(0,9)});
   g.Restore(save);
  }
  var ring=g.Save();g.TranslateTransform(320,cy);g.RotateTransform(-95*(1-bloom)+t*5);
  for(int i=0;i<3;i++)Rosette(g,0,0,(28+i*22)*(.2f+.8f*bloom),t+i*.22f,Ink(i==1?0xf5c370:0x62efc4),155-i*20);
  g.Restore(ring);
  using(var disc=new SolidBrush(Ink(0x0a302e)))g.FillEllipse(disc,320-33*bloom,cy-33*bloom,66*bloom,66*bloom);
  Emblem(g,320,(int)cy,Math.Max(1,(int)(40*bloom)));
  Center(g,"MOROCCAN TV",320,(int)(234-23*reveal),37,Color.FromArgb((int)(255*reveal),Ink(0xfff1da)),true);
  Star(g,320,258,8,Color.FromArgb((int)(255*reveal),Ink(0x86f4d1)),0);
  using(var pen=new Pen(Color.FromArgb((int)(200*credit),Ink(0xffcb74)),1))g.DrawLine(pen,320-53*credit,286,320+53*credit,286);
  Center(g,"Created by",320,302,11,Color.FromArgb((int)(255*credit),Paper()),false);
  Center(g,"M S G C L O S E",320,(int)(334-10*credit),15,Color.FromArgb((int)(255*credit),Ink(0xffcf80)),true);
 }
 void Startup(){
  using(var f=new Bitmap(FW,FH,PixelFormat.Format32bppArgb)){
   using(var g=Graphics.FromImage(f)){g.ScaleTransform(3,3);Boot(g,unchecked(now-welcomeAt)/1000f);}
   Publish(f);
  }
 }
 static void PaintHome(Graphics g,int sel){
  Backdrop(g);
  var cream=Ink(0xfff1da);var mint=Ink(0x8af8d1);var gold=Ink(0xffcb74);
  Emblem(g,48,42,20);
  TextAt(g,"MOROCCAN TV",74,23,23,cream,true);
  Box(g,314,25,173,29,26,Ink(0x172741));
  Star(g,329,39,7,Ink(0xe8c28d),0);
  Center(g,"Created by",371,39,11,Paper(),false);
  Center(g,"MSGCLOSE",445,39,12,Ink(0xffcf80),true);
  TextAt(g,DateTime.Now.ToString("HH:mm"),542,26,19,cream,true);
  int[] palette={0x60edc2,0xffb762,0xff575a,0xb899ff,0x76f775,0xabb5ff};
  for(int i=0;i<6;i++){
   int x=30+(i%3)*196,y=79+(i/3)*111;bool chosen=i==sel;
   Color accent=Ink(palette[i]),ink=chosen?Ink(0x071b22):cream;
   if(chosen)Box(g,x-3,y-3,194,105,29,cream);
   Box(g,x,y,188,99,24,chosen?accent:Ink(0x142c35));
   var save=g.Save();g.SetClip(new Rectangle(x+75,y+2,106,82));
   float angle=Phase()*(chosen?2:1)+i*.45f;
   g.TranslateTransform(x+147,y+39);g.RotateTransform(angle*57.29578f);
   Rosette(g,0,0,40,angle,chosen?Ink(0x073b35):accent,chosen?125:70);
   g.Restore(save);
   Box(g,x+13,y+11,36,32,15,chosen?Ink(0x0d292b):accent);
   Color mark=chosen?accent:Ink(0x0d2426);int a=x+31,b=y+27;
   using(var pen=new Pen(mark,2)){
    if(i==1){for(int k=-2;k<=2;k++){int len=new[]{4,7,10,6,3}[k+2];g.DrawLine(pen,a+4*k,b-len,a+4*k,b+len);}}
    else if(i==2){using(var brush=new SolidBrush(mark))g.FillPolygon(brush,new[]{new Point(a-5,b-8),new Point(a+9,b),new Point(a-5,b+8)});}
    else if(i==3){g.DrawRectangle(pen,a-9,b-8,18,14);g.DrawLine(pen,a-5,b+6,a-5,b+10);g.DrawLine(pen,a-5,b+10,a,b+6);g.DrawLine(pen,a-2,b-5,a-2,b+1);g.DrawLine(pen,a+4,b-5,a+4,b+1);}
    else if(i==5){g.DrawArc(pen,a-10,b-8,20,16,10,160);g.DrawArc(pen,a-10,b-7,20,13,185,170);using(var eyes=new SolidBrush(mark)){g.FillEllipse(eyes,a-6,b-2,4,5);g.FillEllipse(eyes,a+2,b-2,4,5);}}
    else if(i==4)Center(g,"K",a,b,21,mark,true);
    else {g.DrawRectangle(pen,a-10,b-6,20,13);g.DrawLine(pen,a-6,b+10,a+6,b+10);if(i==5){g.DrawLine(pen,a-5,b-10,a,b-6);g.DrawLine(pen,a+5,b-10,a,b-6);}else g.DrawEllipse(pen,a-2,b-2,4,4);}
   }
   TextAt(g,labels[i],x+11,y+44,19,ink,true);
   TextAt(g,captions[i],x+12,y+71,12,chosen?ink:Ink(0xb2ced2),false);
   if(chosen)TextAt(g,"↗",x+149,y+52,23,ink,true);
  }
  TextAt(g,"ARROWS   Move",29,316,12,mint,true);
  TextAt(g,"5   Open",175,316,12,cream,true);
  TextAt(g,"F8   Home",283,316,12,cream,true);
  Box(g,419,305,188,37,14,sel==6?mint:Ink(0x142c35));
  Center(g,"GTA TV    /    Ctrl + F8",513,323,13,sel==6?Ink(0x071b22):gold,true);
 }
 static void RadioCard(Graphics g,int n,string[] names,int volume,string state,string car,string extra,float[] bands=null){
  Smooth(g);
  using(var brush=new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0,0,W,H),Ink(0x33205d),Ink(0x0c3660),35f))g.FillRectangle(brush,0,0,W,H);
  for(int i=0;i<6;i++)Rosette(g,i*130,36,84,0,Ink(0xd4c0ff),32);
  Emblem(g,50,44,20);TextAt(g,"Radio Maroc",79,25,25,Paper(),true);
  Center(g,"VOLUME   "+volume+"%",539,43,14,Paper(),true);
  Box(g,27,85,586,191,37,Paper());
  Rosette(g,544,175,62,0,Ink(0x8552b0),42);
  for(int i=0;i<32;i++){
   int h=2+(int)(19*(bands==null||volume==0||state!="Playing"?0:bands[i]));
   Box(g,217+i*12,249-h,7,h*2,4,Ink(i<12?0x126b73:i<23?0x514195:0x9e4377));
  }
  Box(g,48,108,144,144,29,Color.White);
  if(n>=0&&n<names.Length){
   string file=Path.Combine(extra,names[n]+".png");
   try{using(var logo=Image.FromFile(file)){
    float size=Math.Min(128f/logo.Width,128f/logo.Height);
    float w=logo.Width*size,h=logo.Height*size;g.DrawImage(logo,120-w/2,180-h/2,w,h);
   }}catch{Center(g,"FM "+(n+1),120,180,24,Indigo(),true);}
   TextAt(g,"STATION    "+(n+1).ToString("00")+"   /   "+names.Length,215,118,13,Ink(0x7b459e),true);
   TextAt(g,names[n],212,145,names[n].Length>14?26:31,Indigo(),true);
  }
  TextAt(g,volume==0?"Muted":state,215,204,16,Ink(0x44476a),true);
  KeysBar(g,0x634699,"4 / 6","Station","PgUp","Louder","PgDn","Softer","Enter","Retry","F8","Home");
 }
 void RenderMenu(){
  using(var frame=new Bitmap(FW,FH,PixelFormat.Format32bppArgb))using(var g=Graphics.FromImage(frame)){
   g.ScaleTransform(3,3);if(app==App.Home)PaintHome(g,tile);
   else{
    RadioCard(g,station,stations,vol,radioState,radioDir,Path.Combine(root,"StationArt"),radio==null?null:radio.Bands());
   }
   Publish(frame);
  }
 }
 byte[] spare;
 void Recycle(byte[] oldFrame){if(oldFrame!=null)System.Threading.Interlocked.CompareExchange(ref spare,oldFrame,null);}
 void Publish(Bitmap frame){
  int left=unchecked(hudUntil-now);
  if(left>0&&left<=1400&&!searching&&!accountOpen){
   using(var g=Graphics.FromImage(frame)){g.ScaleTransform(3,3);Smooth(g);Box(g,183,14,274,35,20,Paper());Center(g,"Brightness  "+brightness+"%     Volume  "+vol+"%",320,31,15,Indigo(),true);}
  }
  var buf=System.Threading.Interlocked.Exchange(ref spare,null);
  var fresh=ConvertFrame(frame,curve,buf);
  Recycle(System.Threading.Interlocked.Exchange(ref pending,fresh));
  wake.Set();
 }
 // Radio output belongs to TVRoom, so TV capture and distance gain still apply.
 sealed class DirectRadio {
  [StructLayout(LayoutKind.Sequential,Pack=2)] struct Format{
   public ushort tag,channels; public uint rate,bytes; public ushort align,bits,extra;
  }
  [StructLayout(LayoutKind.Sequential)] struct Header{
   public IntPtr data;public uint size,recorded;public IntPtr user;public uint flags,loops;public IntPtr next,reserved;
  }
  [DllImport("winmm.dll")]static extern uint waveOutOpen(out IntPtr h,uint id,ref Format f,IntPtr cb,IntPtr instance,uint flags);
  [DllImport("winmm.dll")]static extern uint waveOutPrepareHeader(IntPtr h,IntPtr p,int size);
  [DllImport("winmm.dll")]static extern uint waveOutUnprepareHeader(IntPtr h,IntPtr p,int size);
  [DllImport("winmm.dll")]static extern uint waveOutWrite(IntPtr h,IntPtr p,int size);
  [DllImport("winmm.dll")]static extern uint waveOutReset(IntPtr h);
  [DllImport("winmm.dll")]static extern uint waveOutClose(IntPtr h);
  const int block=7680,count=5;
  volatile float[] energy=new float[32];
  volatile int meterAt;
  public float[] Bands(){return unchecked(now-meterAt)>320?null:energy;}
  void Analyze(byte[] pcm){
   var next=new float[32]; var last=energy;
   for(int k=0;k<32;k++){
    double c=2*Math.Cos(2*Math.PI*60*Math.Pow(200,k/31.0)/48000);
    double a=0,b=0;
    for(int j=0;j<pcm.Length;j+=4){
     double x=(BitConverter.ToInt16(pcm,j)+BitConverter.ToInt16(pcm,j+2))/65536.0;
     double y=x+c*a-b;b=a;a=y;
    }
    double amp=Math.Sqrt(Math.Max(0,a*a+b*b-c*a*b))/1920;
    next[k]=(float)Math.Max(last[k]*.83,Math.Min(1,Math.Log10(1+amp*480)*.58));
   }
   energy=next;meterAt=now;
  }
  volatile bool stopped;
  volatile Process decoder;
  volatile int heartbeat;
  public volatile int gain;
  public volatile string status="Connecting";
  public string Display(){return status=="Playing"&&unchecked(now-heartbeat)>2100?"Buffering":status;}
  public static bool Valid(string input){
   Uri u;
   return input!=null&&input.Length<2048&&input.IndexOfAny(new[]{'"','\\','\r','\n','\0'})<0&&Uri.TryCreate(input,UriKind.Absolute,out u)&&u.Scheme=="https"&&u.UserInfo==""&&u.HostNameType==UriHostNameType.Dns&&!u.IsLoopback;
  }
  public static string Args(string input,int attempt=0){
   if(!Valid(input))throw new ArgumentException("Invalid station");
   bool hls=new Uri(input).AbsolutePath.EndsWith(".m3u8",StringComparison.OrdinalIgnoreCase)||input.IndexOf("id=chadafmradio",StringComparison.OrdinalIgnoreCase)>=0;
   if(input=="https://stream.bodkas.com/playlist?id=chadafmradio"){
    if(attempt!=1)return "-nostdin -hide_banner -loglevel error -rw_timeout 12000000 -protocol_whitelist https,http,tcp,tls,crypto "+
     (attempt==0?"-icy 1 -probesize 32768 -analyzeduration 350000 ":"-icy 0 -f aac ")+
     "-i \"https://chadafm.ice.infomaniak.ch/chadafm-128.aac\" -vn -ac 2 -ar 48000 -f s16le pipe:1";
    return "-nostdin -hide_banner -loglevel error -rw_timeout 12000000 -protocol_whitelist https,http,tcp,tls,crypto -i \""+input+"\" -vn -ac 2 -ar 48000 -f s16le pipe:1";
   }
   if(new Uri(input).Host=="stream.bodkas.com"&&hls){
    return "-nostdin -hide_banner -loglevel quiet -rw_timeout 12000000 -protocol_whitelist https,http,tcp,tls,crypto "+
      (attempt==0?"":attempt==1?"-f hls -live_start_index -3 ":"-f hls -http_persistent 0 -live_start_index -4 ")+
      "-i \""+input+"\" -vn -ac 2 -ar 48000 -f s16le pipe:1";
   }
   return "-nostdin -hide_banner -loglevel quiet -rw_timeout 8000000 -protocol_whitelist https,http,tcp,tls,crypto "+
    (hls?"-live_start_index -2 ":"-icy 1 -probesize 32768 -analyzeduration 350000 ")+
    "-i \""+input+"\" -map 0:a:0 -vn -sn -dn -ac 2 -ar 48000 -f s16le pipe:1";
  }
  public void Start(string file,string url,int index){
   if(!File.Exists(file)||!Valid(url)){status="Check station or decoder";return;}
   var thread=new System.Threading.Thread(()=>Run(file,url,index));thread.IsBackground=true;thread.Start();
  }
  static void Halt(Process p){try{if(p!=null&&!p.HasExited)p.Kill();}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}}
  public void Stop(){stopped=true;gain=0;Halt(decoder);}
  bool Delay(int ms){for(int i=0;i<ms&&!stopped;i+=20)System.Threading.Thread.Sleep(20);return !stopped;}
  public static void Scale(byte[] samples,int percent){
   int factor=Math.Min(100,Math.Max(0,percent));
   for(int i=0;i<samples.Length;i+=2){
    int v=unchecked((short)(samples[i]|(samples[i+1]<<8)))*factor/100;
    samples[i]=unchecked((byte)v);samples[i+1]=unchecked((byte)(v>>8));
   }
  }
  void Run(string file,string url,int index){
   if(!Delay(120))return;
   for(int retry=0;retry<3&&!stopped;retry++){
    int begin=now;
    if(retry>0){status="Reconnecting";if(!Delay(retry*450))return;}
    try{
     using(var process=new Process()){
      process.StartInfo=new ProcessStartInfo(file,Args(url,retry)){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=Path.GetDirectoryName(file)};
      if(stopped)return;
      process.ErrorDataReceived+=(sender,e)=>{
       if(stopped||String.IsNullOrEmpty(e.Data))return;
       string msg=e.Data.ToLowerInvariant();
       string kind=msg.Contains("404")?"not found":msg.Contains("403")?"access denied":msg.Contains("50")&&msg.Contains("server")?"server error":msg.Contains("timed out")?"timeout":msg.Contains("invalid data")?"format error":msg.Contains("tls")?"TLS error":null;
       if(kind!=null)Log("Radio "+index+" "+kind);
      };
      process.Start();decoder=process;heartbeat=now;
      try{
       if(stopped)return;
       process.BeginErrorReadLine();
       using(var guard=new System.Threading.Timer(delegate{
        if(stopped||unchecked(now-heartbeat)>(new Uri(url).Host=="stream.bodkas.com"?23000:11000))Halt(process);
       },null,500,500))Pump(process.StandardOutput.BaseStream,index,begin);
      }finally{decoder=null;Halt(process);process.WaitForExit(700);}
     }
    }catch(Exception ex){if(!stopped)Log("Direct radio "+index+" "+ex.GetType().Name);}
    if(!stopped)Log("Radio "+index+" attempt "+(retry+1)+" ended after "+unchecked(now-begin)+" ms");
    if(status=="Playing"&&unchecked(now-begin)>45000)retry=-1;
   }
   if(!stopped)status="Unavailable - Enter to retry";
  }
  void Pump(Stream source,int index,int begin){
   var fmt=new Format{tag=1,channels=2,rate=48000,bytes=192000,align=4,bits=16};
   IntPtr output=IntPtr.Zero;int size=Marshal.SizeOf(typeof(Header)),prepared=0;
   IntPtr[] headers=new IntPtr[count];
   try{
    var buf=new byte[block];int cursor=0;
    while(!stopped){
     for(int n=0;n<block&&!stopped;){
      int part=source.Read(buf,n,block-n);
      if(part<=0)return;n+=part;
     }
     if(stopped)return;heartbeat=now;
     if(output==IntPtr.Zero){
      if(waveOutOpen(out output,uint.MaxValue,ref fmt,IntPtr.Zero,IntPtr.Zero,0)!=0)throw new IOException("Output unavailable");
      for(int i=0;i<count;i++){
       IntPtr header=headers[i]=Marshal.AllocHGlobal(size+block);
       Marshal.StructureToPtr(new Header{data=IntPtr.Add(header,size),size=block},header,false);
       if(waveOutPrepareHeader(output,header,size)!=0)throw new IOException("Header unavailable");
       prepared++;
      }
     }
     IntPtr slot=headers[cursor];
     while(!stopped&&(Marshal.ReadInt32(slot,IntPtr.Size*2+8)&16)!=0)System.Threading.Thread.Sleep(4);
     if(stopped)return;
     Analyze(buf);Scale(buf,gain);Marshal.Copy(buf,0,IntPtr.Add(slot,size),block);
     if(waveOutWrite(output,slot,size)!=0)throw new IOException("Write failed");
     if(status!="Playing"){status="Playing";Log("Direct radio "+index+" ready in "+unchecked(now-begin)+" ms");}
     cursor=(cursor+1)%count;
    }
   }finally{
    if(output!=IntPtr.Zero)waveOutReset(output);
    for(int i=0;i<count;i++)if(headers[i]!=IntPtr.Zero){
     if(i<prepared&&waveOutUnprepareHeader(output,headers[i],size)!=0)continue;
     Marshal.FreeHGlobal(headers[i]);
    }
    if(output!=IntPtr.Zero)waveOutClose(output);
   }
  }
 }
 DirectRadio radio;
 void StopRadio(){var old=radio;radio=null;if(old!=null)old.Stop();}
 void Tune(){
  StopRadio();
  if(urls.Length==0){radioState="No stations";return;}
  radioState="Connecting";entered=now;uiAt=now-1200;
  browser.CoreWebView2.IsMuted=true;Log("Tune direct "+station+" "+stations[station]);
  radio=new DirectRadio();radio.gain=focused?level:0;
  radio.Start(File.Exists(Path.Combine(root,"ffmpeg.exe"))?Path.Combine(root,"ffmpeg.exe"):Path.Combine(radioDir,"radio-ffmpeg.exe"),urls[station],station);
 }

 [StructLayout(LayoutKind.Sequential)] struct MouseDevice {public ushort page,usage;public uint flags;public IntPtr target;}
 [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterRawInputDevices(ref MouseDevice dev,uint count,uint size);
 [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr handle,uint cmd,IntPtr data,ref uint size,uint header);
 bool wheelOn,reportedWheel;
 int wheelDelta;
 void ListenWheel(bool on){
  wheelDelta=0;
  if(wheelOn==on)return;
  MouseDevice dev=new MouseDevice{page=1,usage=2,flags=on?0x100u:1u,target=on?Handle:IntPtr.Zero};
  if(RegisterRawInputDevices(ref dev,1,(uint)Marshal.SizeOf(typeof(MouseDevice)))){wheelOn=on;Log("YouTube mouse wheel "+(on?"on":"off"));}
  else Log("Wheel registration failed "+Marshal.GetLastWin32Error());
 }
 static int WheelValue(IntPtr data,int header){
  return Marshal.ReadInt32(data)==0&&(Marshal.ReadInt16(data,header+4)&0x400)!=0?Marshal.ReadInt16(data,header+6):0;
 }
 protected override unsafe void WndProc(ref Message m){
  if(m.Msg==0xff&&wheelOn&&Web(app)&&!tvFull&&!searching&&focused&&range<=15){
   byte* raw=stackalloc byte[64];uint size=64;int header=8+2*IntPtr.Size;
   uint bytes=GetRawInputData(m.LParam,0x10000003,(IntPtr)raw,ref size,(uint)header);
   if(bytes>=header+8&&bytes<=64){
    int delta=WheelValue((IntPtr)raw,header);
    if(delta!=0){
     int pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);
     if(pid==gamepid&&GetAsyncKeyState(17)>=0&&GetAsyncKeyState(18)>=0)
      wheelDelta=Math.Max(-960,Math.Min(960,wheelDelta+delta));
    }
   }
  }
  base.WndProc(ref m);
 }
 async Task ScrollWheel(int delta){
  var core=browser.CoreWebView2;
  var dims=(await core.ExecuteScriptAsync("innerWidth+','+innerHeight")).Trim('"').Split(',');
  int width,height,pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);
  if(pid!=gamepid||dims.Length!=2||!int.TryParse(dims[0],out width)||!int.TryParse(dims[1],out height))return;
  int pos=publishedPosition;int x=(pos&65535)*width/FW,y=(pos>>16)*height/FH;
  await core.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent","{\"type\":\"mouseWheel\",\"x\":"+x+",\"y\":"+y+",\"deltaX\":0,\"deltaY\":"+(-delta)+"}");
  if(!reportedWheel){reportedWheel=true;Log("YouTube wheel delivered");}
  uiAt=now-100;
 }
 void Go(App next){
  StopRadio();
  ListenWheel(Web(next));
  CancelNext();canWarm=false;playing=false;repeatDir=0;entered=now;uiAt=now-1200;
  browser.CoreWebView2.IsMuted=true;browser.CoreWebView2.Stop();browser.ZoomFactor=1;check=unchecked(now-1000);
  accountRequested=false;accountOpen=false;accountTyping=false;accountReturn=null;tvFull=false;app=next;Log("Smart TV "+app);
  if(next==App.Live){if(title.Length==0){app=App.Home;return;}Switch(0);return;}
  if(next==App.Radio){browser.CoreWebView2.Navigate("about:blank");Tune();return;}
  if(Web(next)){browser.ZoomFactor=next==App.YouTube?1.95:next==App.Discord?1.2:1.45;browser.CoreWebView2.Navigate(next==App.Discord?"https://discord.com/app":next==App.Kick?"https://kick.com/":"https://www."+Domain(next)+"/");return;}
  browser.CoreWebView2.Navigate("about:blank");
 }
 static int MoveTile(int sel,int x,int y){if(sel==6)return y<0?5:y>0?2:x!=0?5:6;
  if(x!=0)return sel/3*3+(sel%3+x+3)%3;
  if(y>0&&sel>=3)return 6;
  if(y<0&&sel<3)return 6;
  return y!=0?(sel+3)%6:sel;}
 static void CheckSmart(){
  if(!DirectRadio.Args("https://stream.bodkas.com/playlist?id=chadafmradio").Contains("12000000")||!DirectRadio.Args("https://stream.bodkas.com/playlist?id=chadafmradio",1).Contains("https://stream.bodkas.com/playlist?id=chadafmradio")||!DirectRadio.Args("https://stream.bodkas.com/playlist?id=chadafmradio",2).Contains("-f aac"))throw new Exception("Chada routing");
  if(!DirectRadio.Args("https://example.invalid/live.mp3").Contains("-icy 1")||
     !DirectRadio.Args("https://example.invalid/live.m3u8").Contains("-live_start_index")||
     !DirectRadio.Args("https://example.invalid/playlist?id=chadafmradio").Contains("-live_start_index")||
     DirectRadio.Valid("file:///invalid")||DirectRadio.Valid("https://example.invalid/a\"b"))throw new Exception("Radio route");
  byte[] fixture={0,64,0,192};DirectRadio.Scale(fixture,50);
  if(fixture[1]!=32||fixture[3]!=224)throw new Exception("Gain");
  DirectRadio.Scale(fixture,0);if(BitConverter.ToInt32(fixture,0)!=0)throw new Exception("Mute");
  Log("Direct radio routing, volume and mute passed");
  if(Bound(-20,W)!=0||Bound(705,W)!=639||Bound(380,H)!=359||Bound(151,H)!=151)throw new Exception("Pointer limits");
  if(MoveTile(0,1,0)!=1||MoveTile(1,0,1)!=4||MoveTile(4,-1,0)!=3||MoveTile(5,0,1)!=6||MoveTile(6,0,-1)!=5||MoveTile(3,0,-1)!=0||MoveTile(3,-1,0)!=5)throw new Exception("Navigation");
  using(var b=new Bitmap(FW,FH))using(var g=Graphics.FromImage(b)){g.ScaleTransform(3,3);PaintHome(g,0);b.Save(Path.Combine(root,"Smart.png"));System.Threading.Thread.Sleep(120);PaintHome(g,0);b.Save(Path.Combine(root,"Smart2.png"));if(System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(Path.Combine(root,"Smart.png")),File.ReadAllBytes(Path.Combine(root,"Smart2.png"))))throw new Exception("Home frozen");Log("Home animation passed");}
  using(var b=new Bitmap(FW,FH))using(var g=Graphics.FromImage(b)){g.ScaleTransform(3,3);Boot(g);b.Save(Path.Combine(root,"Boot.png"));}
  if(SearchUrl(" A&B ")!="https://www.youtube.com/results?search_query=A%26B")throw new Exception("Search URL");Log("Smart TV search, navigation and menu passed");
 }
 int mouseX=320,mouseY=160,moveStart,lastHover;volatile int lastMove,clickedAt;
 double px=320,py=160;
 int vw,vh,lastSize;
 static double Speed(int ms){double a=Math.Max(0,Math.Min(1,(ms-70)/720.0));return 48+235*a*a*(3-2*a);}
 void Advance(int dx,int dy,int t){
  if(moveStart==0||unchecked(t-lastMove)>200){moveStart=t;lastMove=t-26;}
  double step=Speed(unchecked(t-moveStart))*Math.Max(0,Math.Min(60,unchecked(t-lastMove)))/1000.0;
  if(dx!=0&&dy!=0)step*=0.70710678;
  px=Math.Max(0,Math.Min(W-1,px+dx*step));py=Math.Max(0,Math.Min(H-1,py+dy*step));
  mouseX=(int)Math.Round(px);mouseY=(int)Math.Round(py);lastMove=t;
 }
 static int Bound(int v,int size){return Math.Max(0,Math.Min(size-1,v));}
 volatile bool tvFull;
 const string FullScript=@"(()=>{
 const old=document.getElementById('maroc-theater');
 if(old){if(window.marocLeave){window.marocLeave();return false;}old.remove();document.querySelectorAll('[data-maroc-fit]').forEach(n=>n.removeAttribute('data-maroc-fit'));window.dispatchEvent(new Event('resize'));return false;}
 const player=document.querySelector('#movie_player, .html5-video-player');
 if(!player||!player.querySelector('video'))return false;
 const style=document.createElement('style');style.id='maroc-theater';
 for(let n=player.parentElement;n;n=n.parentElement)n.setAttribute('data-maroc-fit','');
 style.textContent='[data-maroc-fit]{transform:none!important;filter:none!important;contain:none!important;overflow:visible!important;clip-path:none!important;isolation:auto!important;z-index:auto!important}html,body{overflow:hidden!important}#movie_player,.html5-video-player[data-maroc-main]{position:fixed!important;margin:0!important;padding:0!important;inset:0!important;width:100vw!important;height:100vh!important;max-width:none!important;max-height:none!important;z-index:2147483647!important;background:black!important;border-radius:0!important}#movie_player .html5-video-container,#movie_player video,.html5-video-player[data-maroc-main] video{position:absolute!important;margin:0!important;inset:0!important;width:100%!important;height:100%!important;object-fit:contain!important}#movie_player .ytp-chrome-bottom{width:96%!important;left:2%!important}';
 player.setAttribute('data-maroc-main','');document.head.appendChild(style);
 const leave=()=>{document.removeEventListener('yt-navigate-start',leave);delete window.marocLeave;style.remove();player.removeAttribute('data-maroc-main');document.querySelectorAll('[data-maroc-fit]').forEach(n=>n.removeAttribute('data-maroc-fit'));window.dispatchEvent(new Event('resize'))};
 window.marocLeave=leave;document.addEventListener('yt-navigate-start',leave,{once:true});
 window.dispatchEvent(new Event('resize'));return true;
 })()";
 const string StreamFull=@"(()=>{
 const old=document.getElementById('maroc-theater');
 if(old){old.remove();document.querySelectorAll('[data-tvfit]').forEach(n=>n.removeAttribute('data-tvfit'));return false;}
 const video=[...document.querySelectorAll('video')].filter(v=>v.offsetWidth>0).sort((a,b)=>b.offsetWidth-a.offsetWidth)[0];
 if(!video)return false;
 const css=document.createElement('style');css.id='maroc-theater';
 for(let n=video.parentElement;n;n=n.parentElement)n.setAttribute('data-tvfit','parent');
 video.setAttribute('data-tvfit','video');
 css.textContent='[data-tvfit=parent]{transform:none!important;filter:none!important;contain:none!important;overflow:visible!important;clip-path:none!important;z-index:auto!important}body,html{overflow:hidden!important}video[data-tvfit=video]{position:fixed!important;margin:0!important;inset:0!important;width:100vw!important;height:100vh!important;max-width:none!important;max-height:none!important;object-fit:contain!important;background:black!important;z-index:2147483647!important}';
 document.head.appendChild(css);return true;
 })()";
 async Task ToggleFull(){
  tvFull=await browser.CoreWebView2.ExecuteScriptAsync(app==App.YouTube?FullScript:StreamFull)=="true";
  entered=now-6000;uiAt=now-120;Log(app+" TV fill "+tvFull);
 }
 static string TargetScript(int x,int y){return @"(()=>{
 const el=document.elementFromPoint("+x+","+y+@");if(!el)return '';
 if(el.closest('input[type=password],input[type=email],input[autocomplete=username],input[name=username],input[name=login],input[autocomplete=current-password],form:has(input[type=password]) input,a[href*=""accounts.google.com""],a[href*=""/signin""],a[href*=""/login""],[data-a-target=login-button]'))return 'account';
 const action=el.closest('a,button,[role=button]');
 if(action&&/^(sign in|log in|login|connexion|se connecter|تسجيل الدخول)$/i.test((action.innerText||action.getAttribute('aria-label')||'').trim()))return 'account';
 if(el.closest('"+ChatField+@"'))return 'chat';
 if(el.closest('input[name=search_query],input#search,input[type=search],ytd-searchbox input,yt-searchbox input,.ytSearchboxComponentInputBox,[role=search] input,input[placeholder*=search i],input[aria-label*=search i],input[data-a-target=tw-input][placeholder*=search i]'))return 'search';
 if(el.closest('.ytp-fullscreen-button,button[aria-keyshortcuts=f],button[data-a-target=player-fullscreen-button],button[aria-label*=fullscreen i]'))return 'full';
 return '';})()";}
 volatile int publishedPosition=(480<<16)|960;
 int hoverPosition=-1;
 volatile bool accountOpen;bool accountRequested;
 // Independent of browser JPEG captures. Coordinates are packed for atomic reads.
 bool StepPointer(int t,int pid){
  bool enabled=Web(app)&&!away&&!searching&&pid==gamepid;
  if(!enabled){moveStart=0;return false;}
  int dx=(GetAsyncKeyState(102)<0?1:0)-(GetAsyncKeyState(100)<0?1:0);
  int dy=(GetAsyncKeyState(98)<0?1:0)-(GetAsyncKeyState(104)<0?1:0);
  if(dx==0&&dy==0){moveStart=0;return false;}
  Advance(dx,dy,t);
  publishedPosition=((int)Math.Round(py*3)<<16)|(int)Math.Round(px*3);
  return true;
 }
 static byte[] MakeArrow(){
  var mask=new byte[60*75];
  using(var bmp=new Bitmap(60,75))using(var g=Graphics.FromImage(bmp)){
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   var points=new Point[]{new Point(3,4),new Point(5,60),new Point(20,46),new Point(32,69),new Point(43,63),new Point(31,40),new Point(53,40)};
   g.FillPolygon(Brushes.White,points);
   using(var pen=new Pen(Color.Black,5)){pen.LineJoin=System.Drawing.Drawing2D.LineJoin.Round;g.DrawPolygon(pen,points);}
   for(int y=0;y<75;y++)for(int x=0;x<60;x++){
    var c=bmp.GetPixel(x,y);if(c.A>=100)mask[y*60+x]=(byte)(16+c.R*219/255);
   }
  }
  return mask;
 }
 static void Stamp(byte[] plane,byte[] mask,int pos,bool pressed){
  int left=pos&65535,top=pos>>16;
  for(int y=0;y<75&&top+y<FH;y++)for(int x=0;x<60&&left+x<FW;x++){
   byte lum=mask[y*60+x];if(lum==0)continue;
   int i=(top+y)*FW+left+x,j=FW*FH+((top+y)/2)*(FW/2)+(left+x)/2;
   plane[i]=lum;plane[j]=(byte)(pressed&&lum>150?48:128);plane[j+FW*FH/4]=128;
  }
 }
 async Task Pointer(bool click){
  int t=now,point=publishedPosition;
  if(!click&&(point==hoverPosition||unchecked(t-lastHover)<42))return;
  hoverPosition=point;
  int mouseX=(point&65535)/3,mouseY=(point>>16)/3;
  lastHover=t;
  var core=browser.CoreWebView2;
  int width=vw,height=vh;
  if(click||vw==0||unchecked(t-lastSize)>1200){
  string viewport=await core.ExecuteScriptAsync("innerWidth+','+innerHeight");
  string[] size=viewport.Trim('"').Split(',');
  if(size.Length!=2||!int.TryParse(size[0],out width)||!int.TryParse(size[1],out height))return;
  vw=width;vh=height;lastSize=t;
  }
  string pos="\"x\":"+(mouseX*width/W)+",\"y\":"+(mouseY*height/H);
  await core.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent","{"+pos+",\"type\":\"mouseMoved\"}");
  if(!click||!focused)return;
  clickedAt=t;
  string target=accountOpen?"":await core.ExecuteScriptAsync(TargetScript(mouseX*width/W,mouseY*height/H));
  if(target=="\"account\""){await Account();return;}
  if(target=="\"chat\""&&(app==App.Kick||app==App.Twitch||app==App.Discord)){await SearchVideos(true,mouseX*width/W,mouseY*height/H);return;}
  if(target=="\"search\""){await SearchVideos();return;}
  if(target=="\"full\""){await ToggleFull();return;}
  string down="{"+pos+",\"button\":\"left\",\"clickCount\":1,\"type\":\"mousePressed\",\"buttons\":1}";
  await core.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent",down);
  await core.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent","{"+pos+",\"button\":\"left\",\"clickCount\":1,\"type\":\"mouseReleased\",\"buttons\":0}");
  if(accountOpen){
   await Task.Delay(50);
   if(AccountAddress(app,core.Source)&&await core.ExecuteScriptAsync(Editable)=="true")await AccountFocus();
   return;
  }
  Log("TV pointer click");
 }
 void PaintPointer(Graphics g){
  var points=new Point[]{new Point(0,0),new Point(1,19),new Point(6,14),new Point(10,22),new Point(14,20),new Point(10,12),new Point(17,12)};
  var state=g.Save();g.TranslateTransform(mouseX,mouseY);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  using(var pen=new Pen(Color.Black,2)){g.FillPolygon(unchecked(now-clickedAt)<200?Brushes.Aquamarine:Brushes.White,points);g.DrawPolygon(pen,points);}g.Restore(state);
 }
 static bool AccountAddress(App service,string raw){
  Uri u;
  if(!Uri.TryCreate(raw,UriKind.Absolute,out u)||u.Scheme!="https"||!u.IsDefaultPort||u.UserInfo.Length!=0)return false;
  if(Allowed(service,raw))return true;
  return service==App.YouTube&&u.Host=="accounts.google.com";
 }
 bool accountBlocked,accountTyping,accountProblem;int accountStartAt;
 string accountReturn;
 static string AccountStart(App service){
  return service==App.Discord?"https://discord.com/login":service==App.YouTube?"https://www.youtube.com/signin?next=%2F":service==App.Twitch?"https://www.twitch.tv/login":"https://kick.com/";
 }
 Task Account(){
  if(!Web(app))return Task.FromResult(false);
  var core=browser.CoreWebView2;
  if(accountOpen){
   string previous=accountReturn;
   Go(app);
   if(app!=App.Discord&&AccountAddress(app,previous)&&Allowed(app,previous))core.Navigate(previous);
   return Task.FromResult(true);
  }
  accountReturn=core.Source;accountProblem=false;accountStartAt=now;
  accountOpen=true;accountBlocked=false;accountRequested=false;tvFull=false;
  core.IsMuted=true;browser.ZoomFactor=1.35;uiAt=now-500;
  core.Navigate(AccountStart(app));
  Log("On-TV account mode");
  return Task.FromResult(true);
 }
 const string Editable=@"(()=>{const e=document.activeElement;return !!e&&(e.matches('input:not([type=submit]):not([type=button]):not([type=checkbox]):not([type=radio]):not([type=hidden]),textarea,iframe')||e.isContentEditable)})()";
 async Task AccountFocus(){
  if(!accountOpen||searching||!AccountAddress(app,browser.CoreWebView2.Source))return;
  gameWindow=GetForegroundWindow();int pid;GetWindowThreadProcessId(gameWindow,out pid);
  if(pid!=gamepid)return;
  searching=true;accountTyping=true;wheelDelta=0;searchStart=now;
  try{
   mem.Write(80,unchecked((int)Handle.ToInt64()));mem.Write(76,1);
   for(int i=0;i<40&&mem.ReadInt32(76)<3;i++)await Task.Delay(15);
   int result=mem.ReadInt32(76);mem.Write(76,0);
   if(result==3&&GetForegroundWindow()==gameWindow)SetForegroundWindow(Handle);
   await Task.Delay(70);
   if(GetForegroundWindow()!=Handle){EndSearch();return;}
   Activate();browser.Focus();
  }catch{EndSearch();throw;}
 }
 void AccountNotice(){
  using(var f=new Bitmap(FW,FH,PixelFormat.Format32bppArgb))using(var g=Graphics.FromImage(f)){
   g.ScaleTransform(3,3);Backdrop(g);Emblem(g,320,88,30);
   Center(g,app+" sign-in unavailable",320,156,24,Ink(0xffefd4),true);
   Center(g,app==App.YouTube?"Google may require a supported browser.":"This page could not open inside the TV.",320,199,15,Ink(0x92ebcf),false);
   Center(g,"1   Return to app          F8   Home",320,263,15,Ink(0xffcb74),true);Publish(f);
  }
 }
 async Task AccountFrame(){
  if(unchecked(now-uiAt)<60)return;uiAt=now;
  var core=browser.CoreWebView2;
  string src=core.Source;
  bool trusted=AccountAddress(app,src);
  if(accountBlocked||(!trusted&&unchecked(now-accountStartAt)>9000))accountProblem=true;
  if(accountProblem){AccountNotice();return;}
  using(var stream=new MemoryStream())using(var f=new Bitmap(FW,FH,PixelFormat.Format32bppArgb)){
   if(trusted){
    try{
     var capture=core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg,stream);
     if(await Task.WhenAny(capture,Task.Delay(2200))!=capture){accountProblem=true;Log("Account preview timed out");AccountNotice();return;}
     await capture;
    }catch(Exception){if(unchecked(now-accountStartAt)>4500){accountProblem=true;Log("Account preview unavailable");AccountNotice();}return;}
   }
   if(!accountOpen||IsDisposed||core.Source!=src)return;
   if(trusted&&stream.Length==0&&unchecked(now-accountStartAt)>8000){accountProblem=true;AccountNotice();return;}
   using(var g=Graphics.FromImage(f)){
    g.Clear(Ink(0x082322));
    if(trusted&&stream.Length>0){stream.Position=0;using(var im=Image.FromStream(stream))g.DrawImage(im,0,0,FW,FH);}
    g.ScaleTransform(3,3);
    Smooth(g);Box(g,9,331,622,26,16,Paper());
    TextAt(g,accountBlocked?"Unsupported sign-in link":trusted?new Uri(src).Host:"Opening account...",18,335,13,Indigo(),true);
    TextAt(g,accountTyping?"Typing     Esc  Return to pointer":"5  Click     F2  Type     1  Return to TV",315,335,13,Ink(0x533397),true);
   }
   Publish(f);
  }
 }
 async Task AccountKeys(){
  if(key(97)||key(103)){await Account();return;}
  if(accountProblem)return;
  if(key(113)){await AccountFocus();return;}
  if(!AccountAddress(app,browser.CoreWebView2.Source))return;
  int delta=wheelDelta;wheelDelta=0;
  if(delta!=0)await ScrollWheel(delta);
  await Pointer(key(101));
 }
 async Task<bool> SmartKeys(){
  if(unchecked(ignoreUntil-now)>0&&unchecked(ignoreUntil-now)<=400)return true;
  bool right=key(39),left=key(37),down=key(40),up=key(38),enter=key(13),pad=key(101);
  int x=((right|key(102))?1:0)-((left|key(100))?1:0);
  int y=((down|key(98))?1:0)-((up|key(104))?1:0);
  bool ok=enter||pad,back=key(8)|key(96);
  if(back){Go(App.Home);return true;}
  if(Web(app)){
   if(key(97)||accountRequested){accountRequested=false;await Account();return true;}
   if(key(114)&&(app==App.Kick||app==App.Twitch||app==App.Discord)){await SearchVideos(true);return true;}
   x=(right?1:0)-(left?1:0);y=(down?1:0)-(up?1:0);ok=enter;
   await Pointer(pad);if(searching)return true;
  }
  if(app==App.Home){
   tile=MoveTile(tile,x,y);if(x!=0||y!=0)uiAt=now-1200;
   if(ok){
    if(tile==6){Log("GTA TV requested");Environment.ExitCode=42;Close();return true;}
    Go((App)(tile+1));return true;
   }
  }else if(Web(app)){
   if(key(99)){
    if(browser.CoreWebView2.ContainsFullScreenElement)await browser.CoreWebView2.ExecuteScriptAsync("if(document.fullscreenElement)document.exitFullscreen()");
    if(tvFull)await ToggleFull();
    return true;
   }
   if(key(105)){await ToggleFull();return true;}
   if(key(113)){await SearchVideos();return true;}
   if(key(166)||key(103)){if(tvFull){await ToggleFull();return true;}if(browser.CoreWebView2.CanGoBack)browser.CoreWebView2.GoBack();return true;}
   int delta=wheelDelta;wheelDelta=0;
   if(delta!=0&&!tvFull)await ScrollWheel(delta);
   // Mouse wheel scrolls the page. Page keys control audio.
   if(x!=0||y!=0||ok){
    string js=@"(()=>{const links=[...document.querySelectorAll('a[href],button')].filter(e=>{let r=e.getBoundingClientRect();return r.width>30&&r.height>20&&getComputedStyle(e).visibility!='hidden'&&!e.disabled;});
    let v=document.querySelector('video');
    if(ACT&&v&&(location.pathname=='/watch'||!location.hostname.endsWith('youtube.com'))){if(v.paused)v.play();else v.pause();return;}
    let results=links.filter(t=>t.matches('a#video-title,a.yt-lockup-view-model__title,a#thumbnail'));if(results.length&&location.pathname=='/results'){links.splice(0,links.length,...results.filter((n,i)=>results.findIndex(t=>t.href==n.href)==i));} let a=window.marocLink,i=links.indexOf(a);if(ACT&&i>=0){a.click();return;}
    if(!links.length)return;if(a)a.style.outline='';let j=i<0?Math.max(0,links.findIndex(t=>{let r=t.getBoundingClientRect();return r.top>=40&&r.top<innerHeight;})):(i+DELTA+links.length)%links.length;let n=links[j];window.marocLink=n;n.scrollIntoView({block:'center'});n.style.outline='6px solid #21ffad';n.style.outlineOffset='-5px';})()";
    await browser.CoreWebView2.ExecuteScriptAsync(js.Replace("ACT",ok?"true":"false").Replace("DELTA",(x!=0?x:y!=0?y:0).ToString()));
   }
   // The numpad drives only the WebView pointer here.
  }else{
   if(x!=0){
    if(app==App.Radio&&urls.Length>0){station=(station+urls.Length+x)%urls.Length;Tune();}
    else if(app==App.Live&&unchecked(now-requestedAt)>110){Switch(x);return true;}
   }
   if(app==App.Radio&&ok)Tune();
   // Volume is handled across all screens.
  }
  return false;
 }
 async Task DrawApp(){
  var b=browser.CoreWebView2;
  if(accountOpen||!focused||range>15){b.IsMuted=true;return;}
  if(app==App.Home){b.IsMuted=true;if(!away&&unchecked(now-uiAt)>=75){uiAt=now;RenderMenu();}return;}
  if(app==App.Radio){
   string state=radio==null?"No stations":radio.Display();
   if(state!=radioState||unchecked(now-uiAt)>(state=="Playing"&&vol>0?65:400)){uiAt=now;radioState=state;RenderMenu();}return;
  }if(unchecked(now-check)>450){
   check=now;
   if(Web(app))PictureSize(app.ToString(),(await b.ExecuteScriptAsync("(()=>{let v=document.querySelector('video');return v?v.videoWidth+'x'+v.videoHeight:'page'})()")).Trim('"'));
   if(tvFull)tvFull=await b.ExecuteScriptAsync("!!document.getElementById('maroc-theater')")=="true";
   string status=await b.ExecuteScriptAsync("(()=>{let media=[...document.querySelectorAll('video,audio')],m=media.find(el=>!el.paused)||media[0];if(!m)return 'Loading';for(const el of media){let gain="+level+"/100;if(Math.abs(el.volume-gain)>.003)el.volume=gain;}return m.error?'Unavailable':m.paused?'Paused':m.readyState>=2?'Playing':'Buffering'})()");
   if(IsDisposed)return;
   radioState=status.Trim('"');
   if(unchecked(now-entered)>12000&&(radioState=="Loading"||radioState=="Buffering"))radioState="Enter to retry";
  }
  b.IsMuted=level==0||!focused||unchecked(now-entered)<500;
  
  if(unchecked(now-uiAt)<52)return;
  uiAt=now;
  using(var stream=new MemoryStream()){
   await b.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg,stream);
   if(IsDisposed)return;
   stream.Position=0;
   using(var image=Image.FromStream(stream))using(var frame=new Bitmap(FW,FH,PixelFormat.Format32bppArgb))using(var g=Graphics.FromImage(frame)){
    if(image.Width==FW&&image.Height==FH)g.DrawImageUnscaled(image,0,0);else g.DrawImage(image,0,0,FW,FH);g.ScaleTransform(3,3);
    if(unchecked(now-entered)<4100)WebHints(g,app);
    Publish(frame);
   }
  }
 }



 PanelTV panel=new PanelTV();
 PointF[] points=new PointF[4];
 bool visible,focused;
 int lastContact,level,prev=-1,refresh;
 float range;
 [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr h,out Rectangle r);
 [DllImport("user32.dll")]static extern bool ClientToScreen(IntPtr h,ref Point p);
 [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 static int Sound(int vol,float d){
  double r=Math.Max(0,d-1.5);
  return (int)Math.Round(vol*Math.Max(0,1-r/10.5)/(1+0.105*r*r));
 }
 volatile bool away;
 int RoomLevel(){return (int)Math.Round(Sound(vol,range)*(away?0.14:1));}
 bool ReadRoom(){
  var win=GetForegroundWindow();int pid;GetWindowThreadProcessId(win,out pid);
  focused=pid==gamepid;visible=false;
  int s=mem.ReadInt32(0);if((s&1)!=0)return true;
  int age=unchecked(now-mem.ReadInt32(4));
  if(mem.ReadInt32(8)==0||age>30000)return false;
  if(!focused||age>500){level=0;panel.Hide();browser.CoreWebView2.IsMuted=true;return true;}
  range=mem.ReadSingle(16);
  if(mem.ReadInt32(0)!=s)return true;
  away=mem.ReadInt32(52)!=0;MatchTV(false);
  if(float.IsNaN(range)||range<0||range>22)return false;
  level=RoomLevel();
  Rectangle client;Point corner=Point.Empty;
  if(mem.ReadInt32(12)!=0&&GetClientRect(win,out client)&&ClientToScreen(win,ref corner)){
   visible=true;
   for(int i=0;i<4;i++){
    float x=mem.ReadSingle(20+i*8),y=mem.ReadSingle(24+i*8);
    if(!(x>=0&&x<=1&&y>=0&&y<=1))visible=false;
    points[i]=new PointF(corner.X+x*client.Width,corner.Y+y*client.Height);
   }
  }
  if(mem.ReadInt32(0)!=s)visible=false;
  if(!visible)panel.Hide();
  if(level!=prev&&now-refresh>180){check=now-1000;prev=level;refresh=now;}
  if(now-lastContact>10000){Log("Room "+range.ToString("F1")+" m, volume "+level+", visible "+visible);lastContact=now;}
  return true;
 }
 static void Verify(){
  using(var panel=new PanelTV())using(var src=new Bitmap(Path.Combine(root,"preview1.jpg"))){
   var c=new byte[256];for(int i=0;i<256;i++)c[i]=(byte)i;
   Rectangle rect;
   using(var bmp=panel.Project(src,new[]{new PointF(42,6),new PointF(552,52),new PointF(42,312),new PointF(552,270)},c,out rect)){
    if(bmp==null||bmp.Width!=510||bmp.GetPixel(500,0).ToArgb()!=Color.Fuchsia.ToArgb()||bmp.GetPixel(248,150).ToArgb()==Color.Fuchsia.ToArgb())throw new Exception("projection");
    bmp.Save(Path.Combine(root,"room-test.png"));
   }
  }
  if(Sound(40,1)!=40||Sound(40,4)>=25||Sound(40,8)>5||Sound(40,12)!=0)throw new Exception("volume");
  Log("Room projection and volume tests passed");
 }

 
 byte[] pending;
 readonly System.Threading.AutoResetEvent wake=new System.Threading.AutoResetEvent(false);
 static byte[] HoldFrame(byte[] next,byte[] previous,byte[] card,int age){
  if(next!=null)return next;
  return previous!=null&&age>=0&&age<4500?previous:card;
 }
 static void VerifyHold(){
  var live=new byte[]{1};var newer=new byte[]{2};var card=new byte[]{3};
  if(HoldFrame(null,null,card,0)!=card||HoldFrame(null,live,card,900)!=live||
     HoldFrame(null,live,card,4500)!=card||HoldFrame(newer,live,card,1000)!=newer)
    throw new Exception("Frame hold failed");
  Log("Hold, startup, timeout and recovery passed");
 }
 volatile bool stopping;
 void SendLoop(){
  byte[] card=new byte[FW*FH*3/2];
  for(int k=0;k<card.Length;k++)card[k]=(byte)(k<FW*FH?16:128);
  byte[] last=null;int lastAt=0;
  var mask=MakeArrow();var scratch=new byte[card.Length];int stampAt=0,oldPos=-1;bool oldPressed=false;
  while(true){
   try{
    using(var pipe=new System.IO.Pipes.NamedPipeServerStream((legacy?"TVMarocRC4-":"TVMarocHD-")+gamepid,System.IO.Pipes.PipeDirection.Out,1,System.IO.Pipes.PipeTransmissionMode.Byte,System.IO.Pipes.PipeOptions.None,4096,1048576)){
     pipe.WaitForConnection();Log(legacy?"Legacy TV connected 640x360":"Native TV connected 1920x1080 YCrCb420");
     while(true){
            wake.WaitOne(Web(app)?14:200);
      if(stopping)return;
      byte[] next=System.Threading.Interlocked.Exchange(ref pending,null);
            int stamp=mem.ReadInt32(0);
      if(mem.ReadInt32(8)==0)continue;if((stamp&1)!=0||unchecked(now-mem.ReadInt32(4))>5000)continue;
      float dist=mem.ReadSingle(16);
      if(!(dist>=0&&dist<=15)||stamp!=mem.ReadInt32(0)){last=null;continue;}
      int pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);
      if(pid!=gamepid&&!(searching&&pid==ownPid))next=null;
      int time=now;
      StepPointer(time,pid);
      bool showPointer=Web(app)&&!away&&!searching&&pid==gamepid&&(!tvFull||unchecked(time-lastMove)<1600);
      int pos=showPointer?publishedPosition:-1;
      bool pressed=unchecked(time-clickedAt)<155;
      if(next==null&&pos==oldPos&&pressed==oldPressed&&unchecked(time-stampAt)<210)continue;
      oldPos=pos;oldPressed=pressed;stampAt=time;
      byte[] frame=HoldFrame(next,last,card,unchecked(time-lastAt));
      if(next!=null){Recycle(last);last=next;lastAt=time;}
      if(showPointer&&frame!=card){Buffer.BlockCopy(frame,0,scratch,0,frame.Length);Stamp(scratch,mask,pos,pressed);frame=scratch;}
      if(legacy){ToLegacy(frame,low);pipe.Write(low,0,low.Length);}else pipe.Write(frame,0,frame.Length);
     }
    }
   }catch(IOException){System.Threading.Thread.Sleep(500);}
   catch(Exception e){Log(e.Message);return;}
  }
 }
 static unsafe byte[] ConvertFrame(Bitmap frame,byte[] lut,byte[] reuse=null){
  int n=FW*FH;
  var yuv=reuse??new byte[n*3/2];
  var d=frame.LockBits(new Rectangle(0,0,FW,FH),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
  try{
   for(int y=0;y<FH;y++){
    byte* pixel=(byte*)d.Scan0+y*d.Stride;
    for(int x=0;x<FW;x++,pixel+=4){
     int b=lut[pixel[0]],g=lut[pixel[1]],r=lut[pixel[2]],i=y*FW+x;
     yuv[i]=(byte)(16+((66*r+129*g+25*b+128)>>8));
     if(((x|y)&1)==0){
      int j=n+(y>>1)*(FW/2)+(x>>1);
      byte* below=pixel+d.Stride;
      r+=lut[pixel[6]]+lut[below[2]]+lut[below[6]];
      g+=lut[pixel[5]]+lut[below[1]]+lut[below[5]];
      b+=lut[pixel[4]]+lut[below[0]]+lut[below[4]];
      yuv[j]=(byte)(128+((112*r-94*g-18*b+512)>>10));
      yuv[j+n/4]=(byte)(128+((-38*r-74*g+112*b+512)>>10));
     }
    }
   }
  }finally{frame.UnlockBits(d);}
  return yuv;
 }
 static void Banner(Graphics g,int id,int volume,int light,string status){
  Smooth(g);Box(g,20,16,600,44,25,Paper());Box(g,29,22,44,32,16,Indigo());
  Center(g,(id+1).ToString("00"),51,38,16,Paper(),true);
  Center(g,title[id],167,38,title[id].Length>16?13:17,Indigo(),true);
  Box(g,268,25,105,26,22,Ink(status=="LIVE"?0xb83243:0x655297));
  Center(g,status,320,38,12,Color.White,true);
  Center(g,"Vol  "+volume+"%",433,38,15,Indigo(),true);
  Center(g,"Light  "+light+"%",545,38,15,Indigo(),true);
 }
 static void VerifyNative(){
  using(var image=new Bitmap(FW,FH))using(var g=Graphics.FromImage(image)){
   g.ScaleTransform(3,3);g.Clear(Color.SlateGray);Banner(g,0,100,100,"TUNING 01");image.Save(Path.Combine(root,"TV-banner-test.png"));
  }
  using(var frame=new Bitmap(FW,FH,PixelFormat.Format32bppArgb)){
   for(int y=0;y<2;y++)for(int x=0;x<2;x++)frame.SetPixel(x,y,Color.Red);frame.SetPixel(2,0,Color.White);frame.SetPixel(FW-1,FH-1,Color.White);
   var lut=new byte[256];for(int i=0;i<256;i++)lut[i]=(byte)i;
   byte[] yuv=ConvertFrame(frame,lut);
   if(yuv.Length!=3110400||yuv[0]!=82||yuv[2]!=235||yuv[3]!=16||yuv[FW*FH]!=240||yuv[FW*FH*5/4]!=90||yuv[FW*FH-1]!=235)throw new Exception("conversion failed");
   if(title.Length<1||feed.Length!=title.Length||Step(0,-1)!=title.Length-1||Step(title.Length-1,1)!=0)throw new Exception("Channel wrap");Log("Banner and channel checks passed");
   if(NextVolume(35,1)!=40||NextVolume(35,-1)!=30||NextVolume(100,1)!=100||NextVolume(0,-1)!=0||Sound(100,1)!=100)throw new Exception("Volume limits");
   if(new int[]{PrevKey,NextKey,LouderKey,QuieterKey}[0]!=100||NextKey!=102||LouderKey!=104||QuieterKey!=98)throw new Exception("Numpad");Log("Numpad 4/6 8/2 and volume tests passed");
  }
 }

 const int W=640,H=360,FW=1920,FH=1080;
 static string root=AppDomain.CurrentDomain.BaseDirectory;
 static string log=Path.Combine(root,"Native.log");
 static string gameLog=Path.GetFullPath(Path.Combine(root,@"..\logs\vise-tv.log"));
 static void Log(string msg){try{File.AppendAllText(log,DateTime.Now.ToString("HH:mm:ss ")+msg+"\r\n");}catch{}}
 WebView2 browser=new WebView2();
 Timer timer=new Timer();
 int channel,vol=35,seq=Environment.TickCount&0x7ffffff,changed,started,info,check,fail,frames;

 sealed class Finder{
  public int selected,signal,latest,latestAt,waitSignal;
  long cursor;
  string partial="";
  readonly System.Collections.Generic.Dictionary<int,int> seen=new System.Collections.Generic.Dictionary<int,int>();
  readonly System.Collections.Generic.Dictionary<int,int> counts=new System.Collections.Generic.Dictionary<int,int>();
  static readonly System.Text.RegularExpressions.Regex decoder=new System.Text.RegularExpressions.Regex(@"TVMaroc: decoder (\d+) 1920 1088 format DXGI_FORMAT\(61\) pitch 2048 total 2228096 pid (\d+)");
  public int Pick(string path,int pid,bool cycle,int clock){
   using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
    if(cursor==0)cursor=Math.Max(0,file.Length-262144);
    file.Position=cursor;
    var bytes=new byte[65536];
    bool initial=seen.Count==0;
    var recent=new System.Collections.Generic.List<int>();
    for(int n=0;n<4;n++){
     int len=file.Read(bytes,0,bytes.Length);if(len==0)break;
     cursor+=len;
     string[] lines=(partial+System.Text.Encoding.ASCII.GetString(bytes,0,len)).Split('\n');
     partial=lines[lines.Length-1];
     for(int k=0;k<lines.Length-1;k++){
      var m=decoder.Match(lines[k]);if(!m.Success||m.Groups[2].Value!=pid.ToString())continue;
      int id;if(!int.TryParse(m.Groups[1].Value,out id)||id<2)continue;
      if(!initial&&id!=2&&(!seen.ContainsKey(id)||unchecked(clock-seen[id])>7000)){latest=id;latestAt=clock;}
      counts[id]=counts.ContainsKey(id)?counts[id]+1:1;
      if(initial){int pos=recent.IndexOf(id);if(pos>=0)recent.RemoveRange(0,pos+1);recent.Add(id);}
      else seen[id]=clock;
     }
    }
    if(initial)foreach(int id in recent)seen[id]=clock;
   }
   var keys=new System.Collections.Generic.List<int>();
   foreach(var p in seen)if(unchecked(clock-p.Value)<9000)keys.Add(p.Key);
   keys.Sort();
   if(keys.Count==0)return selected=0;
   if(cycle){waitSignal=0;return selected=keys[(keys.IndexOf(selected)+1)%keys.Count];}
   if(waitSignal!=0&&unchecked(clock-waitSignal)<2200&&latest!=0&&unchecked(latestAt-waitSignal)>=-800&&keys.Contains(latest)){
    waitSignal=0;return selected=latest;
   }
   if(keys.Contains(selected))return selected;
   selected=0;
   foreach(int id in keys)if(id!=2&&counts[id]>=2&&(selected==0||counts[id]>counts[selected]))selected=id;
   return selected;
  }
 }
 bool locked,modeSet;
 void MatchTV(bool cycle){if(legacy){PickLegacy(cycle);return;}
  if(modeSet&&locked==!away)return;
  try{
   File.WriteAllText(Path.Combine(root,"Decoder.txt"),away?"0 0 0":"999 1920 1088",System.Text.Encoding.ASCII);
   locked=!away;modeSet=true;
   Log(away?"Room changed, native picture restored":"Smart TV locked in original room");
  }catch(IOException){}
 } int retryAt,retries;
 bool test,busy,seen,playing,attached;
 MemoryMappedFile map;
 MemoryMappedViewAccessor mem;
 byte[] buf=new byte[W*H*4];
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 bool[] held=new bool[256];
 readonly string volumeFile=Path.Combine(root,"RoomVolume.txt");
 int repeatAt,repeatDir;
 static int NextVolume(int current,int direction){return Math.Max(0,Math.Min(100,current+direction*5));}
 const int PrevKey=(int)Keys.NumPad4, NextKey=(int)Keys.NumPad6, LouderKey=(int)Keys.NumPad8, QuieterKey=(int)Keys.NumPad2;
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern short VkKeyScanEx(char ch,IntPtr layout);
 bool SymbolHeld(char c,bool shift){
  int code=VkKeyScanEx(c,InputLanguage.CurrentInputLanguage.Handle);
  return code>=0&&(code>>8)==(shift?1:0)&&GetAsyncKeyState(code&255)<0;
 }
 int hudUntil,lightDir,lightAt;
 void RemoteKeys(){
  VolumeKeys();
  bool shift=GetAsyncKeyState(16)<0;
  int dir=((GetAsyncKeyState(107)<0||SymbolHeld('+',shift))?1:0)-((GetAsyncKeyState(109)<0||SymbolHeld('-',shift))?1:0);
  if(dir==0){lightDir=0;return;}
  bool first=lightDir!=dir;
  if(!first&&unchecked(now-lightAt)<0)return;
  lightDir=dir;lightAt=unchecked(now+(first?420:155));Adjust(brightness+dir*5,true);hudUntil=unchecked(now+1400);
 }
 void VolumeKeys(){
  bool old=app==App.Live||app==App.Radio;
  int dir=((GetAsyncKeyState(33)<0||old&&(GetAsyncKeyState(LouderKey)<0||GetAsyncKeyState(38)<0))?1:0)-((GetAsyncKeyState(34)<0||old&&(GetAsyncKeyState(QuieterKey)<0||GetAsyncKeyState(40)<0))?1:0);
  if(dir==0){repeatDir=0;return;}
  bool first=dir!=repeatDir;
  if(!first&&unchecked(now-repeatAt)<0)return;
  repeatDir=dir;repeatAt=unchecked(now+(first?450:155));
  hudUntil=unchecked(now+1400);int v=NextVolume(vol,dir);
  if(vol!=v){
    vol=v;level=RoomLevel();check=unchecked(now-1000);
    try{File.WriteAllText(volumeFile,vol.ToString());}catch(IOException){Log("Volume save failed");}
    Log("Room live volume "+vol+"%");
  }
  info=now;
 }
 bool key(int i){bool b=GetAsyncKeyState(i)<0;bool r=b&&!held[i];held[i]=b;return r;}
 static int now {get{return Environment.TickCount;}}
 int gamepid;
 long lastLog;
 string lastPicture="";
 void PictureSize(string source,string dims){
  var description=source+" "+dims;
  if(description!=lastPicture){lastPicture=description;Log("TV source "+description+" | output 1920x1080");}
 }
 int lastAudioReport; public Maroc(string[] args){Text="Moroccan TV";
  bool fromHost=args.Length==2 && args[0]=="--host";test=args.Length>0 && !fromHost;
  if(test)channel=int.Parse(args[0]);
  else{
   if(fromHost){using(var host=Process.GetProcessById(int.Parse(args[1]))){if(!String.Equals(Path.GetDirectoryName(host.MainModule.FileName),Path.GetFullPath(Path.Combine(root,"..")),StringComparison.OrdinalIgnoreCase))throw new Exception("Unexpected game folder");gamepid=host.Id;}}else foreach(var p in Process.GetProcessesByName("vodka")){
    try{if(String.Equals(p.MainModule.FileName,Path.GetFullPath(Path.Combine(root,@"..\vodka.exe")),StringComparison.OrdinalIgnoreCase))gamepid=p.Id;}catch{}
   }
   int focused;GetWindowThreadProcessId(GetForegroundWindow(),out focused);
   if(gamepid==0)throw new Exception("Game not running");
   if(File.Exists(gameLog))lastLog=new FileInfo(gameLog).Length;
  }
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
  Location=new Point(-12000,-12000);ClientSize=new Size(FW,FH);
  Controls.Add(browser);browser.Dock=DockStyle.Fill;
  Shown+=Init;
  timer.Interval=20;timer.Tick+=Tick;
  FormClosed+=delegate{StopRadio();EndSearch();ListenWheel(false);stopping=true;wake.Set();timer.Stop();CancelNext();panel.Dispose();browser.Dispose();if(mem!=null)mem.Dispose();if(map!=null)map.Dispose();};
 }
 protected override bool ShowWithoutActivation{get{return true;}}
 async void Init(object o,EventArgs e){
  try{
   Log("start "+(test?"muted test "+channel:"Game "+gamepid));
   {
    map=MemoryMappedFile.OpenExisting("Local\\MarocScreen"+gamepid,MemoryMappedFileRights.ReadWrite);
    mem=map.CreateViewAccessor(0,128,MemoryMappedFileAccess.ReadWrite);attached=true;MatchTV(false);Log("TV picture hold enabled");var worker=new System.Threading.Thread(SendLoop);worker.IsBackground=true;worker.Start();
   }
   Adjust(75,false);int bootAt=now;welcomeAt=bootAt;if(!test)Chime();Startup();if(!test && Process.GetProcessesByName("obs64").Length>0){while(unchecked(now-bootAt)<3500){await Task.Delay(34);if(IsDisposed)return;Startup();}} var env=await CoreWebView2Environment.CreateAsync(null,test?Path.Combine(root,"roomprofile"+channel.ToString()):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TVMaroc","SmartTV","Profile"),new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required --disable-background-timer-throttling --disable-backgrounding-occluded-windows --disable-renderer-backgrounding"){AreBrowserExtensionsEnabled=true});
   await browser.EnsureCoreWebView2Async(env);
   try{
    var filter=await TVFilter.Enable(browser.CoreWebView2.Profile,root,test?Path.Combine(root,"test-filter"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TVMaroc","SmartTV"));
    Log(filter.Name+" 1.78.2 enabled in TV browser");
   }catch(Exception filterError){Log("TV filter unavailable, continuing without filtering: "+filterError.Message);}
   sharedEnv=env;Configure(browser);int left=2450-unchecked(now-bootAt);while(left>0){await Task.Delay(34);if(IsDisposed)return;Startup();left=2450-unchecked(now-bootAt);}
   int saved;
   Adjust(File.Exists(brightnessFile)&&int.TryParse(File.ReadAllText(brightnessFile),out saved)?saved:75,false);
   if(File.Exists(volumeFile)&&int.TryParse(File.ReadAllText(volumeFile),out saved))vol=Math.Max(0,Math.Min(100,saved));
   Log("Room live volume "+vol+"% | "+"Numpad 4/6 channel, 8/2 volume");
   started=now;requestedAt=unchecked(now-1000);LoadStations();Go(App.Home);timer.Start();
  }catch(Exception ex){Log(ex.Message);Close();}
 }
 CoreWebView2Environment sharedEnv;
 WebView2 waiting;
 int wanted=-1,requestedAt,requestFrame;
 bool ready;
 void Configure(WebView2 view){
   var b=view.CoreWebView2;
   b.IsMuted=true;
   b.Settings.AreDefaultScriptDialogsEnabled=false;b.Settings.AreDevToolsEnabled=false;b.Settings.AreDefaultContextMenusEnabled=false;
   b.Settings.IsPasswordAutosaveEnabled=false;b.Settings.IsGeneralAutofillEnabled=false;
   b.NavigationCompleted+=(sender,args)=>{if(view==browser&&accountOpen){Log("Account page "+app+" "+(args.IsSuccess?"ready":args.WebErrorStatus.ToString()));if(!args.IsSuccess&&args.WebErrorStatus!=CoreWebView2WebErrorStatus.OperationCanceled)accountProblem=true;}};
   b.NavigationStarting+=(sender,args)=>{if(accountOpen&&view==browser){args.Cancel=!AccountAddress(app,args.Uri);accountBlocked=args.Cancel;if(!args.Cancel)accountStartAt=now;return;}
    if(view==browser&&app==App.Discord&&args.Uri.StartsWith("https://discord.com/login",StringComparison.OrdinalIgnoreCase)){accountOpen=true;accountReturn=null;accountBlocked=false;accountStartAt=now;accountProblem=false;}
    if(Web(app)&&!Allowed(app,args.Uri)){args.Cancel=true;if(view==browser&&app==App.YouTube&&AccountAddress(app,args.Uri))accountRequested=true;}};b.NewWindowRequested+=(s,a)=>{a.Handled=true;if(view!=browser||!Web(app))return;
    string dest=a.Uri;App service=app;
    if(!AccountAddress(service,dest)||!a.IsUserInitiated){if(accountOpen)accountBlocked=true;return;}
    if(accountOpen)BeginInvoke(new Action(()=>{if(accountOpen&&app==service&&!IsDisposed)b.Navigate(dest);}));
    else accountRequested=true;};
   b.PermissionRequested+=(s,a)=>a.State=CoreWebView2PermissionState.Deny;
   b.DownloadStarting+=(s,a)=>a.Cancel=true;
   b.SetVirtualHostNameToFolderMapping("player.example",Path.Combine(root,"web"),CoreWebView2HostResourceAccessKind.Deny);

 }
 void CancelNext(){
  var w=waiting;warm=-1;waiting=null;wanted=-1;ready=false;
  if(w!=null){Controls.Remove(w);w.Dispose();}
 }
 int direction=1,warm=-1,loadStart,lastPress;
 bool canWarm;
 static int Step(int current,int d){return (current+title.Length+d)%title.Length;}
 async void Prepare(int next,bool ahead){
  CancelNext();loadStart=now;canWarm=false;
  if(next==channel)return;
  if(ahead)warm=next;else wanted=next;
  requestFrame=frames;
  Log((ahead?"Preloading ":"Loading ")+title[next]+" while keeping "+title[channel]);
  var w=new WebView2();waiting=w;
  try{
   w.Size=new Size(FW,FH);Controls.Add(w);w.SendToBack();
   await w.EnsureCoreWebView2Async(sharedEnv);
   if(w!=waiting||IsDisposed)return;
   Configure(w);w.CoreWebView2.Navigate(ChannelUrl(next));
   int previous=-1;
   while(w==waiting&&!IsDisposed&&unchecked(now-loadStart)<22000){
    await Task.Delay(warm>=0?150:80);
    if(w!=waiting||IsDisposed)return;
    try{
     string status=await w.CoreWebView2.ExecuteScriptAsync(@"(()=>{let v=document.querySelector('video');document.documentElement.style.overflow='hidden';document.body.style.overflow='hidden';if(!v)return 'no video '+document.body.innerText.substring(0,100); if(!v.dataset.maroc){v.dataset.maroc='1';document.body.style.visibility='hidden';v.style.visibility='visible';v.style.cssText='visibility:visible!important;position:fixed!important;inset:0!important;display:block!important;width:100vw!important;height:100vh!important;z-index:2147483647!important;object-fit:contain!important;background:black';for(let p=v.parentElement;p&&p!==document.body;p=p.parentElement){p.style.transform='none';p.style.overflow='visible';p.style.filter='none';p.style.contain='none';p.style.borderRadius='0'}}v.volume="+level+@"/100; v.muted=false; if(v.paused)v.play().catch(()=>{});return [v.videoWidth,v.videoHeight,Math.floor(v.currentTime*100),v.readyState,v.paused].join(',')})()");
     if(w!=waiting||IsDisposed)return;
     var v=status.Trim('"').Split(',');int pts,rs;
     if(v.Length!=5||v[0]=="0"||v[1]=="0"||!int.TryParse(v[2],out pts)||!int.TryParse(v[3],out rs)||rs<3||v[4]!="false"){previous=-1;continue;}
     if(previous>=0&&pts>previous&&wanted==next){
      using(var snapshot=new MemoryStream()){
       await w.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg,snapshot);
       if(w!=waiting||IsDisposed)return;
       snapshot.Position=0;
       using(var img=Image.FromStream(snapshot)){if(img.Width<2||img.Height<2)continue;}
      }
      ready=true;return;
     }
     previous=pts;
    }catch(System.Runtime.InteropServices.COMException){if(w!=waiting)return;}
   }
  }catch(Exception ex){if(w==waiting)Log("Next channel error "+ex.Message);}
  if(w==waiting&&!IsDisposed){Log("Kept "+title[channel]+" after load failure");CancelNext();}
 }
 void Commit(){
  var old=browser;
  old.CoreWebView2.IsMuted=true;
  browser=waiting;waiting=null;ready=false;channel=wanted;wanted=-1;
  browser.Dock=DockStyle.Fill;browser.BringToFront();
  browser.CoreWebView2.IsMuted=test||!focused||!attached||level<=0;
  canWarm=true;
  Log("Switched in "+unchecked(now-lastPress)+" ms to "+title[channel]+" after "+(frames-requestFrame)+" continuing frames");
  Controls.Remove(old);old.Dispose();
  changed=unchecked(now-350);check=unchecked(now-1000);info=now;playing=true;frames=0;fail=0;retries=0;
 }
 void Switch(int d){
  if(d!=0){
   direction=d;lastPress=requestedAt=info=now;
   int next=Step(wanted>=0?wanted:channel,d);
   if(next==warm&&waiting!=null){wanted=warm;warm=-1;requestFrame=frames;loadStart=now;}
   else Prepare(next,false);
   return;
  }
  canWarm=true;
  changed=now;check=now;info=now;playing=false;frames=0;fail=0;retries=0;
  browser.CoreWebView2.IsMuted=true;browser.CoreWebView2.Navigate(ChannelUrl(channel));Log("channel "+title[channel]);
 }
 async void Tick(object o,EventArgs e){
  if(busy){
   if(!test&&!stopping&&mem!=null&&mem.ReadInt32(8)==0){Log("TV off during pending page request");timer.Stop();Close();}
   return;
  }
  busy=true;
  try{
   if(searching){await TypingTick();return;}if(!ReadRoom()){Close();return;} if(radio!=null)radio.gain=focused?level:0; int signal=mem.ReadInt32(68);if(signal!=homeSeq){homeSeq=signal;tile=0;Go(App.Home);RenderMenu();return;}
   if(accountOpen){
    if(!focused||away||range>7.5f){if(away||range>7.5f)Go(App.Home);return;}
    if(unchecked(now-ignoreUntil)>=0)await AccountKeys();
    if(accountOpen&&!searching)await AccountFrame();
    return;
   }
   if(!away&&focused&&!accountOpen&&!searching&&GetAsyncKeyState(17)>=0&&GetAsyncKeyState(18)>=0&&GetAsyncKeyState(91)>=0&&GetAsyncKeyState(92)>=0&&unchecked(now-ignoreUntil)>=0)RemoteKeys();
   if(!away && focused && GetAsyncKeyState(16)>=0 && GetAsyncKeyState(18)>=0 && GetAsyncKeyState(91)>=0 && GetAsyncKeyState(92)>=0){
    if(GetAsyncKeyState(17)<0){
     repeatDir=0;
     MatchTV(key(117));
     lightDir=0;
    }else{
     held[117]=false;
     if(await SmartKeys())return;
    }
   }else {wheelDelta=0;repeatDir=0;Array.Clear(held,0,held.Length);}
   if(app!=App.Live){if(focused&&range<=15)MatchTV(false);await DrawApp();return;}if(warm>=0&&(!focused||range>12||unchecked(now-loadStart)>12000))CancelNext();
   if(ready&&waiting!=null&&focused&&wanted>=0)Commit();
   if(!test&&canWarm&&playing&&focused&&range<=15&&waiting==null&&frames>=6)
    Prepare(Step(channel,direction),true);
   if(!test&&focused&&range<=15)MatchTV(false);
   if(now-check>=650){
    check=now;
    try{using(var p=Process.GetProcessById(gamepid)){if(p.HasExited){Close();return;}}}catch{Close();return;}
    string status=await browser.CoreWebView2.ExecuteScriptAsync(@"(()=>{let v=document.querySelector('video');document.documentElement.style.overflow='hidden';document.body.style.overflow='hidden';if(!v)return 'no video '+document.body.innerText.substring(0,100); if(!v.dataset.maroc){v.dataset.maroc='1';document.body.style.visibility='hidden';v.style.visibility='visible';v.style.cssText='visibility:visible!important;position:fixed!important;inset:0!important;display:block!important;width:100vw!important;height:100vh!important;z-index:2147483647!important;object-fit:contain!important;background:black';for(let p=v.parentElement;p&&p!==document.body;p=p.parentElement){p.style.transform='none';p.style.overflow='visible';p.style.filter='none';p.style.contain='none';p.style.borderRadius='0'}}v.volume="+level+@"/100; v.muted=false; if(v.paused)v.play().catch(()=>{});return [v.videoWidth,v.videoHeight,Math.floor(v.currentTime*100),v.readyState,v.paused].join(',')})()");
    if(IsDisposed)return;
    string[] vals=status.Trim('"').Split(',');
    if(vals.Length==5)PictureSize(title[channel],vals[0]+"x"+vals[1]);
    int pts=0;bool ok=vals.Length==5&&vals[0]!="0"&&int.TryParse(vals[2],out pts)&&pts>0&&int.Parse(vals[3])>=2&&vals[4]=="false";
    if(test||playing!=ok||(!ok&&fail++%7==0))Log(title[channel]+" "+status+" frames="+frames+" audio="+browser.CoreWebView2.IsDocumentPlayingAudio);
    if(now-lastAudioReport>3000){lastAudioReport=now;Log("TV audio active="+browser.CoreWebView2.IsDocumentPlayingAudio+" focused="+focused+" level="+level);} playing=ok;
    browser.CoreWebView2.IsMuted=test||!attached||!playing||level==0||!focused;
    if(!test&&!attached&&now-started>15000){Log("No TV page detected. Exit.");Close();return;}
    if(test&&((ok&&seen&&now-changed>8900)||now-changed>19500)){
     if(test&&Environment.GetCommandLineArgs().Length==3&&channel==0){Switch(1);seen=false;return;}
     Close();return;}
    seen=ok;
   }
   if(!focused||range>15||unchecked(now-changed)<300||(retries>0&&unchecked(now-retryAt)<0))return;
   using(var stream=new MemoryStream()){
    if(playing)await browser.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg,stream);
    if(IsDisposed)return;
    stream.Position=0;
    using(var img=playing?Image.FromStream(stream):null)using(var frame=new Bitmap(FW,FH,PixelFormat.Format32bppArgb)){
     using(var g=Graphics.FromImage(frame)){
      g.Clear(Color.Black);
      if(playing){if(img.Width==FW&&img.Height==FH)g.DrawImageUnscaled(img,0,0);else g.DrawImage(img,0,0,FW,FH);}g.ScaleTransform(3,3);
      if(unchecked(now-info)<2600||!playing||wanted>=0)Hint(g);if(unchecked(now-info)<2600||!playing||wanted>=0)
       Banner(g,channel,vol,brightness,wanted>=0?"TUNING "+(wanted+1).ToString("00"):playing?"LIVE":now-changed>14500?"OFFLINE":"LOADING");
     }
     retries=0;frames++;
     if(test){if(frames%12==1)frame.Save(Path.Combine(root,"preview"+channel+".jpg"),ImageFormat.Jpeg);}
     if(ReadRoom()&&focused&&range<=15)Publish(frame);
    }
   }
  }catch(System.Runtime.InteropServices.COMException ex){
    Log("Video capture retry "+ex.Message);
    if(++retries>8){if(!IsDisposed)Close();return;}
    retryAt=unchecked(now+400);
    }catch(Exception ex){if(accountOpen&&!IsDisposed){accountProblem=true;Log("Account recovery "+ex.GetType().Name);EndSearch();}else{Log(ex.Message);if(!IsDisposed)Close();}}
  finally{busy=false;}
 }
 int brightness=75;
 byte[] curve=new byte[256];
 string brightnessFile=Path.Combine(root,"Brightness.txt");
 void Adjust(int value,bool save){
  brightness=Math.Max(30,Math.Min(100,value));
  double gain=brightness/100.0;
  for(int i=0;i<256;i++){
   double x=i/255.0;
   curve[i]=(byte)Math.Round(255*gain*x*(1-(1-gain)*0.95*(1-x)));
  }
  if(save)try{File.WriteAllText(brightnessFile,brightness.ToString());}catch(IOException){Log("Could not save brightness");}
  info=now;Log("TV brightness "+brightness+" black="+curve[0]+" mid="+curve[128]+" peak="+curve[255]);
 }
 [STAThread]static void Main(string[] args){
  try{SetProcessDPIAware();LoadCatalog();if(args.Length>0&&args[0]=="check"){Environment.ExitCode=invalid==0&&title.Length>0?0:2;return;}if(args.Length>0&&args[0]=="verify"){CheckSmart();var probe=new byte[3110400];probe[1921]=23;probe[2073600]=44;probe[2592000]=99;var small=new byte[691200];ToLegacy(probe,small);if(small[0]!=23||small[230400]!=44||small[460800]!=99)throw new Exception("Legacy frame");VerifyHold();VerifyNative();return;}bool unique;using(var gate=new System.Threading.Mutex(true,"Local\\RC4TVRoom"+string.Join("",args),out unique)){
   if(!unique)return;Application.EnableVisualStyles();Application.Run(new Maroc(args));Log("ended "+string.Join("",args));
  }}catch(Exception e){Environment.ExitCode=1;Log(e.ToString());}
 }
}








