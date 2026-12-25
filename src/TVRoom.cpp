#define NOMINMAX
#include <windows.h>
#include <vise_game.hpp>
#include <cstdio>
#include <algorithm>
#include <string>
using vise::Vec3;
static const vise_host_api_v1 *host;
static vise_handle_t tickid;
struct Frame{LONG seq; DWORD stamp,active,visible;float range,x[8];DWORD away;};
static HANDLE section,player;
static Frame* out;
static void logline(const char* s){host->log(host->ctx,VISE_LOG_INFO,{s,strlen(s)});}
static float distance(Vec3 a,Vec3 b){return std::hypot(a.x-b.x,a.y-b.y,a.z-b.z);}
static bool down(int k){return (GetAsyncKeyState(k)&0x8000)!=0;}
#include <vise/native_tracer.hpp>
static vise_native_tracer_api_v1 a{};
struct Slot{bool tv=false,muted=false;float volume=1.0f;vise::NativeHandle entity{};DWORD lastMute=0;};
static Slot slots[64]{};
static vise::NativeHandle target{};
template<class Lookup>
static int nearestTV(Vec3 p,Vec3& result,Lookup lookup){
 float best=6.0f;int chosen=-1;
 for(int i=0;i<64;++i){
  auto &s=slots[i];if(!s.tv||!s.entity.valid())continue;
  Vec3 pos{};if(!lookup(s.entity,pos))continue;
  const float d=distance(p,pos);
  if(std::isfinite(d)&&d<best&&std::abs(p.z-pos.z)<2.25f){
   best=d;chosen=i;result=pos;
  }
 }
 return chosen;
}
static int findScreen(Vec3 p,Vec3& result){
 vise::game::NativeInvoker inv(host);
 return nearestTV(p,result,[&](vise::NativeHandle h,Vec3& xyz){
  if(!inv.call<bool>(vise::natives::ENTITY::DOES_ENTITY_EXIST,h))return false;
  auto point=inv.try_call<Vec3>(vise::natives::ENTITY::GET_ENTITY_COORDS,h,true);
  if(!point)return false;
  xyz=*point;return true;
 });
}
static void watchTV(bool live,const Vec3* preset=nullptr){
 static DWORD began=0,last=0;static bool done=false;static uint64_t seen=0;
 DWORD n=GetTickCount();
 if(done||n-last<35)return; last=n;
 if(!began){
  auto get=reinterpret_cast<decltype(&vise_core_get_native_tracer_bridge)>(GetProcAddress(GetModuleHandleW(L"vise_core.dll"),"vise_core_get_native_tracer_bridge"));
  if(!get||!get(&a,sizeof a)||a.version!=1||a.size<sizeof a||a.is_enabled(a.ctx)){logline("TVAudio tracer unavailable");done=true;return;}
  a.set_flags(a.ctx,0,1,0,0);
  for(auto hash:{0x1EB7555E83290BD6ULL,0xF8D32A3691B174F6ULL,0x1F33DC2C833FD48BULL,0x41A3B779106F0024ULL})a.add_allow(a.ctx,hash);
  a.set_enabled(a.ctx,1);began=n;
 }
 vise_native_trace_stats_v1 s{};a.stats(a.ctx,&s);
 if(began==n)logline(s.game_hook_active?"TVAudio active":"TVAudio no game events");

 if(!s.game_hook_active){a.set_enabled(a.ctx,0);a.clear_filters(a.ctx);done=true;return;}


 static vise_native_trace_event_v1 events[128];auto count=a.snapshot_recent(a.ctx,events,128);
 std::sort(events,events+count,[](const auto& x,const auto& y){return x.seq<y.seq;});
 for(unsigned i=0;i<count;i++){
  auto&e=events[i];if(e.seq<=seen)continue;seen=e.seq;
  if(e.source==VISE_NATIVE_TRACE_VISE_MOD)continue;
  auto id=uint32_t(e.hash==0x41A3B779106F0024ULL?e.result:e.args[0]);if(id>=64)continue;
  auto& z=slots[id];
  if(e.hash==0x1F33DC2C833FD48BULL||e.hash==0x41A3B779106F0024ULL)z=Slot{};
  else if(e.hash==0xF8D32A3691B174F6ULL&&e.arg_count>=4&&e.args[2]){
   vise::NativeHandle attached{e.args[1],e.args[2]};
   if(!(z.entity==attached)){z.tv=false;z.lastMute=0;}
   z.entity=attached;
   if(!z.tv&&uint32_t(e.args[3])==0xc1400000u){
    InterlockedIncrement(reinterpret_cast<volatile LONG*>(reinterpret_cast<BYTE*>(out)+64));z.tv=true;
   }
  }
  else if(e.hash==0x1EB7555E83290BD6ULL&&e.arg_count>=2){
   float v;memcpy(&v,&e.args[1],4);
   if(v>=0&&v<=1){z.volume=v;z.muted=false;}
  }
 }
 vise::game::NativeInvoker inv(host);
 static DWORD checked=0;static vise::NativeHandle selected{};
 if(!live||!preset||target.valid()){checked=0;selected={};}
 else if(!checked||n-checked>=200){
  bool first=!checked;checked=n;int match=-1,unique=-1;float best=2.5f;
  for(int j=0;j<64;j++){
   auto& item=slots[j];if(!item.entity.valid())continue;
   if(item.tv){if(unique==-1)unique=j;else if(unique>=0&&!(slots[unique].entity==item.entity))unique=-2;}
   if(!inv.call<bool>(vise::natives::ENTITY::DOES_ENTITY_EXIST,item.entity))continue;
   auto pos=inv.try_call<Vec3>(vise::natives::ENTITY::GET_ENTITY_COORDS,item.entity,true);
   if(pos){float d=distance(*pos,*preset);if(d<best){match=j;best=d;}}
  }
  if(match<0&&unique>=0&&slots[unique].tv)match=unique;
  auto next=match>=0?slots[match].entity:vise::NativeHandle{};
  if(first||!(selected==next)){char line[96];sprintf_s(line,"TVAudio screen group via movie %d",match);logline(line);}
  selected=next;
 }
 const auto screen=target.valid()?target:selected;
 for(int id=0;id<64;id++){
  auto&z=slots[id];const bool mute=live&&screen.valid()&&z.entity==screen;
  if(z.volume<=0||(!mute&&!z.muted)||(mute&&z.muted&&n-z.lastMute<150))continue;
  if(inv.invoke_void(0x1EB7555E83290BD6ULL,id,mute?0.f:z.volume)){
   z.lastMute=n;
   if(z.muted==mute)continue;
   z.muted=mute;char msg[96];sprintf_s(msg,"TVAudio %s TV movie %d",mute?"muted":"restored",id);logline(msg);
  }
 }
}
static vise_handle_t hintHandle{};static bool hasHint=false;
static volatile LONG hintUntil=0;
static void VISE_CALL hint(void*,const vise_draw_api_v1* v){
 if(!v||!v->draw_text||!v->draw_rect)return;
 DWORD t=InterlockedCompareExchange(&hintUntil,0,0);
 if(!t||DWORD(t-GetTickCount())>1500)return;
 const float k=v->viewport_height/1080.f,x=v->viewport_width*.924f,y=v->viewport_height*.546f;
 constexpr char label[]="Smart TV Home";
 constexpr char key[]="F8";
 for(int i=-2;i<=2;i+=2)for(int j=-2;j<=2;j+=2)
  v->draw_text(v->ctx,x+(-184+i)*k,y+j*k,{label,sizeof(label)-1},1.65f*k,0,0,0,.95f,0);
 v->draw_text(v->ctx,x-184*k,y,{label,sizeof(label)-1},1.65f*k,1,1,1,1,0);
 v->draw_rect(v->ctx,x-1*k,y,31*k,30*k,0,0,0,.9f,4*k);
 v->draw_rect(v->ctx,x,y,29*k,28*k,1,1,1,1,3*k);
 v->draw_text(v->ctx,x+4*k,y+1*k,{key,sizeof(key)-1},1.36f*k,0,0,0,1,0);
}
static void VISE_CALL tick(void*,double){
 static bool enabled=false,k8=false,k9=false,init=false,custom=false;
 static Vec3 center{},normal{};
 static float half=.596f;
 static const Vec3 home{-2351.61f,-5527.26f,6.62f};
 static const Vec3 hotel{2011.50f,1598.65f,25.81f};
 static uint32_t startRoom=0;static int startInterior=0;
 static DWORD roomCheck=0,away=0;
 static DWORD report=0,scan=0,startAttempt=0,missing=0;
 static bool manualOff=true,automatic=false;
 static int stable=0;
 static vise::NativeHandle candidate{};
 static bool hotelMode=false;static DWORD lastCfg=0;
 DWORD pid=0;GetWindowThreadProcessId(GetForegroundWindow(),&pid);
 bool fg=pid==GetCurrentProcessId();
 static bool prevLeft=false;
 bool left=down(VK_LBUTTON);
 bool focusClick=fg&&left&&!prevLeft;prevLeft=left;
 if(!fg)InterlockedExchange(&hintUntil,0);
 if(out&&enabled&&player&&fg&&out->active){
  auto slots=reinterpret_cast<volatile LONG*>(out);
  if(InterlockedCompareExchange(slots+19,2,1)==1){
   HWND tv=reinterpret_cast<HWND>(static_cast<ULONG_PTR>(static_cast<DWORD>(slots[20])));
   DWORD owner=0;GetWindowThreadProcessId(tv,&owner);
   if(owner&&owner==GetProcessId(player)&&GetAncestor(tv,GA_ROOT)==tv&&IsWindowVisible(tv)){
    AllowSetForegroundWindow(owner);
    SetForegroundWindow(tv);
    logline("TVRoom search focus granted");
    InterlockedExchange(slots+19,3);
   }else{logline("TVRoom search focus refused");InterlockedExchange(slots+19,4);}
  }
 }
 bool a=fg&&down(VK_CONTROL)&&down(VK_F8),b=fg&&down(VK_CONTROL)&&down(VK_F9);
 static bool wasF8=false,request=false;
 bool heldF8=fg&&down(VK_F8);
 bool edge=heldF8&&!wasF8;wasF8=heldF8;
 bool homeKey=edge&&!down(VK_CONTROL)&&!down(VK_MENU)&&!down(VK_SHIFT);
 bool toggle=a&&edge,mark=b&&!k9;k9=b;
 if(player&&WaitForSingleObject(player,0)==WAIT_OBJECT_0){DWORD exitCode=0;GetExitCodeProcess(player,&exitCode);if(exitCode==42){manualOff=true;logline("Smart TV original programs selected");} CloseHandle(player);player=nullptr;enabled=false;automatic=false;missing=0;out->active=0;}
 const bool reselect=homeKey&&enabled&&player&&out->away;
 if(homeKey)request=true;
 if(request&&enabled&&player){
  InterlockedIncrement(reinterpret_cast<volatile LONG*>(reinterpret_cast<BYTE*>(out)+68));
  logline("Smart TV F8 Home");request=false;
 }
 if(request&&!player){toggle=true;request=false;logline("Smart TV F8 start");}
 const bool presetRoom=hotelMode||(!custom&&distance(center,home)<.1f);
 watchTV(enabled&&(presetRoom||custom||target.valid())&&out->active&&out->range<=12&&!out->away&&!toggle,(presetRoom||custom)?&center:nullptr);
 if(enabled&&toggle){manualOff=true;automatic=false;enabled=false;out->active=0;logline("TVRoom off");return;}
  if(toggle||mark){manualOff=true;automatic=false;stable=0;}
 const DWORD clock=GetTickCount();
 const bool probe=!enabled&&!toggle&&!mark;
 if(probe){
   if(!focusClick||player||down(VK_F7)||down(VK_SHIFT))return;
   int open=0;if(host->is_menu_open)host->is_menu_open(host->ctx,&open);if(open)return;
   scan=clock;
 }
 vise::game::NativeInvoker inv(host);
 auto ped=inv.call<vise::NativeHandle>(0x6471F11FF69D8A77ULL);
 if(!ped.valid())return;
 auto pp=inv.try_call<Vec3>(0x6C660BB25792A0F9ULL,ped,true);
 if(!pp||!std::isfinite(pp->x)||!std::isfinite(pp->y)||!std::isfinite(pp->z))return;
 auto p=*pp;
 if(!init){init=true;center=home;normal={1,0,0};logline("Smart TV manual lock ready - Ctrl+F8 room, Ctrl+F9 set position");}
 if(probe){
   Vec3 nearPos{};int slot=findScreen(p,nearPos);
   if(slot<0){
    if(distance(p,hotel)<5.5f)nearPos=hotel;
    else if(distance(p,home)<5.5f)nearPos=home;
    else if(custom&&distance(p,center)<5.5f)nearPos=center;
    else return;
   }
   alignas(8) float sx[2]{},sy[2]{};
   bool framed=inv.call<bool>(0x3374F13934AF2850ULL,nearPos,&sx[0],&sy[0]);
   if(framed&&sx[0]>.13f&&sx[0]<.87f&&sy[0]>.08f&&sy[0]<.92f)
    InterlockedExchange(&hintUntil,LONG(clock+1450));
   return;
 }
 if((!enabled&&toggle&&!mark)||reselect){
   target={};hotelMode=false;
   Vec3 found{};
   int slot=down(VK_SHIFT)?-1:findScreen(p,found);
   if(slot>=0){
    target=slots[slot].entity;custom=false;center=found;
    float dx=p.x-center.x,dy=p.y-center.y,len=std::hypot(dx,dy);
    normal=len>.02f?Vec3{dx/len,dy/len,0}:Vec3{1,0,0};
    char text[150];sprintf_s(text,"TVRoom auto movie %d distance %.2f position %.2f %.2f %.2f",slot,distance(p,center),center.x,center.y,center.z);logline(text);
   }else if(automatic){automatic=false;return;}else if(reselect||!custom||distance(p,center)>6.f||down(VK_SHIFT)){
   hotelMode=distance(p,hotel)<6.f&&std::abs(p.z-hotel.z)<2.6f;
   if(hotelMode){center=hotel;normal={0,-1,0};half=.84f;custom=false;logline("TVRoom hotel preset");}
   else if(distance(p,home)<6.f&&std::abs(p.z-home.z)<2.6f){center=home;normal={1,0,0};half=.596f;custom=false;logline("TVRoom house preset");}
   else {logline("TVRoom no nearby TV event; using facing position");mark=true;} }
 }
 if(mark){
  target={};hotelMode=false;
  auto f=inv.call<Vec3>(0xA44F6468DBED263FULL,ped);
  float mag=std::hypot(f.x,f.y);
  if(!(mag>.5f)){auto c=inv.call<Vec3>(0xF467A691A6ACDFDFULL);f={p.x-c.x,p.y-c.y,0};mag=std::hypot(f.x,f.y);}
  if(!(mag>.01f)){logline("TVRoom facing unavailable");return;}
  normal={-f.x/mag,-f.y/mag,0};
  center={p.x-normal.x*1.25f,p.y-normal.y*1.25f,p.z+.18f};
  custom=true;half=.596f;logline("TVRoom manual screen set");toggle=!enabled;
 }
 if(enabled&&(reselect||mark)){
   startRoom=inv.call<uint32_t>(vise::natives::INTERIOR::GET_ROOM_KEY_FROM_ENTITY,ped);
   startInterior=inv.call<int32_t>(vise::natives::INTERIOR::GET_INTERIOR_FROM_ENTITY,ped);
   away=0;roomCheck=clock;report=0;logline("Smart TV refreshed room on manual selection");
 }
 if(!enabled&&toggle&&!player){

  if(distance(p,center)>14.f){logline("TVRoom away from TV; face screen at 1.25m and press Ctrl+F9");return;}
  wchar_t buf[MAX_PATH]{};GetModuleFileNameW(nullptr,buf,MAX_PATH);
  std::wstring dir(buf);dir.resize(dir.rfind(L'\\')+1);dir+=L"TV-Maroc";
  std::wstring exe=dir+L"\\TVRoom.exe";
  InterlockedExchange(&hintUntil,0);InterlockedExchange(reinterpret_cast<volatile LONG*>(reinterpret_cast<BYTE*>(out)+68),0);STARTUPINFOW si{sizeof(si)};PROCESS_INFORMATION pi{};
  std::wstring args=L"\""+exe+L"\" --host "+std::to_wstring(GetCurrentProcessId());
  if(!CreateProcessW(exe.c_str(),args.data(),nullptr,nullptr,FALSE,0,nullptr,dir.c_str(),&si,&pi)){logline("TVRoom player failed to launch");return;}
  InterlockedExchange(reinterpret_cast<volatile LONG*>(out)+19,0);startRoom=inv.call<uint32_t>(vise::natives::INTERIOR::GET_ROOM_KEY_FROM_ENTITY,ped);
  startInterior=inv.call<int32_t>(vise::natives::INTERIOR::GET_INTERIOR_FROM_ENTITY,ped);
  roomCheck=0;away=0;
  CloseHandle(pi.hThread);player=pi.hProcess;enabled=true;report=0;
 }
 if(!enabled)return;
 if(hotelMode&&GetTickCount()-lastCfg>1000){
  lastCfg=GetTickCount();
  if(auto file=_wfopen(L"TV-Maroc\\Hotel.txt",L"r")){
   float x,y,z,w;
   if(fscanf_s(file,"%f %f %f %f",&x,&y,&z,&w)==4&&distance({x,y,z},hotel)<2&&w>.25f&&w<1.4f){
    static float sx=0,sy=0,sz=0,sw=0;
    if(x!=sx||y!=sy||z!=sz||w!=sw||!report){center={x,y,z};half=w;sx=x;sy=y;sz=z;sw=w;}}
   fclose(file);
  }
 }
 float d=distance(p,center);
  if(automatic){
   bool present=false;
   for(auto &slot:slots)if(slot.tv&&slot.entity==target){present=true;break;}
   if(present)missing=0;else if(!missing)missing=clock;
   if(d>12.f||(missing&&clock-missing>3500)){
    automatic=false;missing=0;enabled=false;out->active=0;logline("TVRoom auto off");return;
   }
 }
 if(clock-roomCheck>=160){
   roomCheck=clock;
   uint32_t here=inv.call<uint32_t>(vise::natives::INTERIOR::GET_ROOM_KEY_FROM_ENTITY,ped);
   int inside=inv.call<int32_t>(vise::natives::INTERIOR::GET_INTERIOR_FROM_ENTITY,ped);
   Vec3 other{};int index=findScreen(p,other);
   bool nearer=index>=0&&distance(center,other)>1.6f&&distance(p,other)+0.45f<d;
   bool moved=(here!=startRoom&&(here||startRoom))||inside!=startInterior;
   DWORD next=nearer?2u:(moved||d>(away?6.5f:7.5f)||std::abs(p.z-center.z)>2.6f?1u:0u);
   if(next!=away){char msg[150];sprintf_s(msg,"TVRoom zone %lu dist %.1f room %u to %u",next,d,startRoom,here);logline(msg);}
   away=next;
   if(nearer){watchTV(false);enabled=false;out->active=0;logline("TVRoom released for another television");return;}
 }
 if(d>15){enabled=false;out->active=0;logline("TVRoom left area");return;}
 int menu=0;if(host->is_menu_open)host->is_menu_open(host->ctx,&menu);
  if(!away&&fg&&!menu&&d<=6.f&&!down(VK_CONTROL)&&!down(VK_MENU)&&!down(VK_SHIFT)){
   static constexpr unsigned actions[4][3]={
    {0xAD7FCC5B,0x1AF81D9E,0xA65EBAB4},{0x65F9EC5B,0x82A9B758,0xDEB34313},
    {0x911CB09E,0x0DC15ADD,0x6319DB71},{0x4403F97F,0xB1DA5574,0x05CA7C52}};
   constexpr int keys[]={VK_LEFT,VK_RIGHT,VK_UP,VK_DOWN};
   for(int j=0;j<4;++j)if(down(keys[j])){
    for(auto action:actions[j])inv.invoke_void(0xF863094301664992ULL,0,action,false);
   }
 }
 auto cam=inv.call<Vec3>(0xF467A691A6ACDFDFULL);
 Frame fr{};fr.range=d;fr.away=away;fr.stamp=GetTickCount();fr.active=1;
 bool show=fg&&!menu&&d<12&&(cam.x-center.x)*normal.x+(cam.y-center.y)*normal.y>.12f;
 if(fg&&down(VK_CONTROL)&&down(VK_SHIFT)){
  float du=.009f;
  center.z+=du*(down(VK_UP)-down(VK_DOWN));
  int side=down(VK_RIGHT)-down(VK_LEFT);
  center.x-=normal.y*du*side;center.y+=normal.x*du*side;
  half=std::clamp(half+du*(down(VK_PRIOR)-down(VK_NEXT)),.25f,1.3f);
 }
 for(int i=0;i<4&&show;++i){
   float side=(i%2?1:-1)*half;
   Vec3 v{center.x-normal.y*side,center.y+normal.x*side,center.z+(i<2?1:-1)*half*.5625f};
   alignas(8) float x[2]{},y[2]{};
   bool ok=inv.call<bool>(0x3374F13934AF2850ULL,v,&x[0],&y[0]);
   fr.x[i*2]=x[0];fr.x[i*2+1]=y[0];
   if(!ok||!(x[0]>=0&&x[0]<=1&&y[0]>=0&&y[0]<=1))show=false;
 }
 fr.visible=show;
 if(!report||fr.stamp-report>15000){
   char s[200];sprintf_s(s,"TVRoom distance %.2f visible %d screen %.3f %.3f - %.3f %.3f",d,show,fr.x[0],fr.x[1],fr.x[6],fr.x[7]);logline(s);report=fr.stamp;
 }
 InterlockedIncrement(&out->seq);memcpy(&out->stamp,&fr.stamp,sizeof(Frame)-4);InterlockedIncrement(&out->seq);
}
VISE_PLUGIN_ENTRY(const vise_host_api_v1* h,vise_plugin_info_v1* info){
 if(!h||!info||h->abi_major!=1||h->abi_minor<2)return VISE_ERR_ABI_MISMATCH;
 host=h;*info={sizeof(*info),1,2,{"TV Maroc Room",13},{"1.2",3},{"Local",5}};
 // The port's regular launcher may start without the generated batch file.
 // Enable the renderer before the first movie upload, in this process only.
 if(!SetEnvironmentVariableW(L"TV_MAROC_NATIVE",L"1")){
   logline("TVRoom could not enable the picture bridge. Start with Play-Moroccan-TV.cmd.");
   return VISE_ERR_UNAVAILABLE;
 }
 logline("TVRoom native picture enabled at plugin startup");
 wchar_t key[80];swprintf_s(key,L"Local\\MarocScreen%lu",GetCurrentProcessId());
 section=CreateFileMappingW(INVALID_HANDLE_VALUE,nullptr,PAGE_READWRITE,0,128,key);
 if(!section)return VISE_ERR_UNAVAILABLE;
 out=(Frame*)MapViewOfFile(section,FILE_MAP_WRITE,0,0,128);
 if(!out)return VISE_ERR_UNAVAILABLE;
 auto status=h->register_tick(h->ctx,tick,nullptr,&tickid);if(status==0&&h->abi_minor>=4&&h->register_hud){auto r=h->register_hud(h->ctx,hint,nullptr,&hintHandle);hasHint=r==0;logline(r==0?"Smart TV F8 HUD ready":"Smart TV HUD unavailable");}return status;
}
VISE_PLUGIN_SHUTDOWN(void){
 if(hasHint&&host->unregister_hud)host->unregister_hud(host->ctx,hintHandle);if(out){out->active=0;UnmapViewOfFile(out);}if(section)CloseHandle(section);if(player)CloseHandle(player);
}







