#![allow(non_snake_case, dead_code)]
mod texture{
 #[derive(Clone,Copy,Debug)]pub struct Format(pub i32);
 #[derive(Clone,Copy)]pub struct F{pub Width:u32,pub Height:u32,pub RowPitch:u32,pub Format:Format,pub Depth:u32}
 pub struct Layout{pub Footprint:F,pub Offset:u64}
 pub struct Part{pub footprint:Layout,pub rows:u32}
}
mod room{
include!("../src/renderer/maroc_video.rs");
#[test]fn replacement(){
 use crate::texture::*;
 ENABLE.set(true).unwrap();
 fn set(id:usize,age:u64){
 let mut data=vec![30;SIZE*3/2];data[SIZE..SIZE+SIZE/4].fill(60);data[SIZE+SIZE/4..].fill(90);
 *FRAME.lock().unwrap()=Some(Arc::new(Picture{data,id,w:1920,h:1088,when:Instant::now()-Duration::from_millis(age)}));
 }
 fn verify(player:usize,plane:u32,w:u32,h:u32,expected:u8){
 let pitch=w+128;
 let part=Part{footprint:Layout{Offset:8,Footprint:F{Width:w,Height:h,RowPitch:pitch,Format:Format(61),Depth:1}},rows:h};
 let mut dst=vec![7;(pitch*h) as usize+8];
 paint(player,plane,&part,dst.as_mut_ptr(),dst.len());
 assert!(dst[..8].iter().all(|v|*v==7));
 for line in dst[8..].chunks_exact(pitch as usize){assert!(line[..w as usize].iter().all(|v|*v==expected));assert!(line[w as usize..].iter().all(|v|*v==7));}
 }
 set(999,0);verify(1,0,1920,1088,7);
 for id in 2..=24 {verify(id,0,1920,1088,30);verify(id,1,960,544,60);verify(id,2,960,544,90);}
 verify(25,0,1280,720,7);verify(26,0,1920,1080,7);
 set(999,1500);verify(4,0,1920,1088,30);
 set(999,5000);verify(4,0,1920,1088,7);
 set(3,0);verify(2,0,1920,1088,7);verify(3,0,1920,1088,30);
 *FRAME.lock().unwrap()=None;verify(3,0,1920,1088,7);
}
}
