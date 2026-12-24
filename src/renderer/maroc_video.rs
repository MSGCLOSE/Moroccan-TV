// Experimental local TV. Only replace a selected decoder's host upload while
// the room player sends fresh Y/Cr/Cb frames. Never change title memory.
use std::{io::Read, sync::{Arc, Mutex, OnceLock},time::{Duration,Instant}};
const SIZE:usize=1920*1080;
struct Picture { data:Vec<u8>, when:Instant, id:usize, w:usize,h:usize }
static FRAME:Mutex<Option<Arc<Picture>>>=Mutex::new(None);
static ENABLE:OnceLock<bool>=OnceLock::new();
static PLAYERS:Mutex<Vec<(usize,usize,usize,Instant)>>=Mutex::new(Vec::new());
const ROOM_LOCK:usize=999;
fn matches_screen(selector:usize,id:usize,w:usize,h:usize,age:Duration)->bool{
    if selector==ROOM_LOCK {
        // Explicit Smart TV session. The pipe disconnect clears FRAME immediately.
        return id>=2 && (w,h)==(1920,1088) && age<Duration::from_secs(4);
    }
    selector==id && age<=Duration::from_millis(700)
}
fn receive(){
    let Some(dir)=std::env::current_exe().ok().and_then(|p|p.parent().map(|p|p.join("TV-Maroc"))) else{return};
    let mut last_id=0;
    let pipe=format!(r"\\.\pipe\TVMarocHD-{}",std::process::id());
    loop{
        std::thread::sleep(Duration::from_millis(400));
        let Ok(mut file)=std::fs::File::open(&pipe) else {continue};
        loop {
            let mut data=vec![0u8;SIZE*3/2];
            if file.read_exact(&mut data).is_err(){break}
            let cfg=std::fs::read_to_string(dir.join("Decoder.txt")).unwrap_or_default();
            let mut fields=cfg.split_whitespace().map(|s|s.parse::<usize>().unwrap_or(0));
            let (id,w,h)=(fields.next().unwrap_or(0),fields.next().unwrap_or(0),fields.next().unwrap_or(0));
            if last_id!=id { eprintln!("TVMaroc: receiving {id} {w}x{h}");last_id=id; }
            if let Ok(mut slot)=FRAME.lock(){*slot=Some(Arc::new(Picture{data,when:Instant::now(),id,w,h}));}
        }
        if let Ok(mut slot)=FRAME.lock(){*slot=None;} eprintln!("TVMaroc: picture released");
    }
}
pub(super) fn paint(player:usize,plane:u32,part:&crate::texture::Part,data:*mut u8,total:usize){
    if !*ENABLE.get_or_init(||{
        if std::env::var("TV_MAROC_NATIVE").as_deref()!=Ok("1"){return false}
        eprintln!("TVMaroc: native video events available");
        std::thread::Builder::new().name("tv-maroc".into()).spawn(receive).is_ok()
    }) {return}
    let f=part.footprint.Footprint;
    let (w,h,pitch,off)=(f.Width as usize,f.Height as usize,f.RowPitch as usize,part.footprint.Offset as usize);
    let Some((id,width,height))=(||{
        let mut v=PLAYERS.lock().ok()?;
        let index=match v.iter().position(|x|x.0==player){
            Some(i)=>i,None if v.len()<128=>{let i=v.len();v.push((player,0,0,Instant::now()));i},_=>return None
        };
        let entry=&mut v[index];
        if plane==0 && (entry.1!=w||entry.2!=h||entry.3.elapsed().as_secs()>=5) {
            *entry=(player,w,h,Instant::now());
            eprintln!("TVMaroc: decoder {} {} {} format {:?} pitch {pitch} total {total} pid {}",index+1,w,h,f.Format,std::process::id());
        }
        Some((index+1,entry.1,entry.2))
    })() else{return};
    if plane>2 || f.Format.0!=61 || f.Depth!=1 || w==0 || h==0 || w>4096 || h>2160 || pitch<w ||
       h>part.rows as usize || off>total || (h-1).checked_mul(pitch).and_then(|n|n.checked_add(w)).is_none_or(|n|n>total-off) || data.is_null(){return}
    let factor=if plane==0{1}else{2};
    if w*factor!=width||h*factor!=height{return}
    let Some(pic)=FRAME.lock().ok().and_then(|s|s.clone()) else{return};
    if pic.w!=width || pic.h!=height || !matches_screen(pic.id,id,width,height,pic.when.elapsed()){return}
    let base=match plane{0=>0,1=>SIZE,_=>SIZE+SIZE/4};
    let src=&pic.data[base..];
    let sw=1920/factor;
    let sh=1080/factor;
    for y in 0..h {
        let start=(if w==sw { y.min(sh-1) } else { y*sh/h })*sw;
        let row=&src[start..start+sw];
        // SAFETY: the sole R8 footprint was just detiled into this upload;
        // the offset, pitch, dimensions and writable extent were checked above.
        let dest=unsafe{std::slice::from_raw_parts_mut(data.add(off+y*pitch),w)};
        if w==sw { dest.copy_from_slice(row); } else { for (x,value) in dest.iter_mut().enumerate(){*value=row[x*sw/w];} }
    }
    static ONCE:std::sync::atomic::AtomicU32=std::sync::atomic::AtomicU32::new(0);
    if ONCE.fetch_or(1<<plane,std::sync::atomic::Ordering::Relaxed)&(1<<plane)==0{
        eprintln!("TVMaroc: applied native plane {plane} on decoder {id}");
    }
}
