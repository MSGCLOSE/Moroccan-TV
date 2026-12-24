'use strict';
const screenVideo = document.querySelector('video');
const source = new URL(decodeURIComponent(location.hash.slice(1)));
if (!['http:', 'https:'].includes(source.protocol) || source.username || source.password) throw Error('Invalid stream');
let player, timer, retries = 0;
function stop(){
  clearTimeout(timer);
  if (player) player.destroy();
  player = null;
}
function start(){
  if (/\.(webm|mp4)$/i.test(source.pathname) || !window.Hls || !Hls.isSupported()){
    screenVideo.src = source.href;
    return;
  }
  const h = player = new Hls({maxBufferLength:12,maxMaxBufferLength:22,backBufferLength:4,capLevelToPlayerSize:true});
  h.on(Hls.Events.ERROR, (_,e)=>{
    if(!e.fatal || h!==player) return;
    document.title=e.details;
    stop();
    if(++retries<=2) timer=setTimeout(start,600*retries);
  });
  h.on(Hls.Events.MEDIA_ATTACHED,()=>h.loadSource(source.href));
  h.attachMedia(screenVideo);
}
window.addEventListener('pagehide',stop);
start();
