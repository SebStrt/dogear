'use strict';
(async()=>{
  const wall=await picture(PICTURES.wall),valley=await picture(PICTURES.valley);await Promise.race([document.fonts?.load('700 18px "Dogear Hand"','Aa1').catch(()=>{}),wait(2500)]);
  {const g=cv(9,9).getContext('2d'),w=f=>{g.font='40px '+f;return g.measureText('Dogear 1.19').width};document.documentElement.classList.toggle('noink',['monospace','serif'].every(f=>w('"Ink Free",'+f)===w(f)))}
  const layWall=()=>{const c=$('#wall'),k=DPR(),p=cover(wall,innerWidth*k,innerHeight*k,.5);c.width=p.width;c.height=p.height;c.getContext('2d').drawImage(p,0,0)};
  for(const f of[{name:'budget.xlsx',bytes:11e3,view:sheetView()},{name:'letter.docx',bytes:28e3,view:letterView()},{name:'valley.jpg',bytes:41e3,pic:valley},{name:'opening hours.png',bytes:64e3,pic:libraryPicture()}])addFile({...f,...slot(Files.all.length)},true);
  Files.photo=Files.all[2];Files.binAt=slot(4);
  Clips.all.splice(2,0,{id:nextId++,kind:'image',pic:valley,app:'Browser',time:Date.now()-14*6e4});
  layWall();showFiles();bar();Corner.measure();Corner.build();
  const n=new Note({text:'Groceries\nbread, olives, lemons',tint:5});n.el.remove();n.filedAt=Date.now()-5*36e5;Notes.filed.push(n);
  openWin('readme');Corner.invite();setTimeout(()=>{if(Corner.mode==='rest'&&!tried.size&&!window.GHOST)Corner.hint('notes','Pull this corner')},1400);
  let t,ph=PH();addEventListener('resize',()=>{clearTimeout(t);t=setTimeout(()=>{layWall();Corner.measure();if(PH()!==ph||PH()){ph=PH();const r=Wins.open.readme;if(r){const p=WINS.readme.at(640,Math.min(772,innerHeight-BAR-16));place(r,p.x,p.y,p.w,p.h)}}[...Files.all,Files.binAt].forEach((f,i)=>{if(PH()||f.x>innerWidth-80||f.y>innerHeight-BAR-80)Object.assign(f,slot(i))});showFiles();for(const w of Object.values(Wins.open)){w.x=clamp(w.x,0,Math.max(0,innerWidth-120));w.y=clamp(w.y,0,Math.max(0,innerHeight-BAR-60));w.w=Math.min(w.w,innerWidth-8);w.h=Math.min(w.h,innerHeight-BAR-8);place(w,w.x,w.y,w.w,w.h)}for(const q of Notes.list){q.x=clamp(q.x,0,Math.max(0,innerWidth-q.w));q.y=clamp(q.y,0,Math.max(0,innerHeight-BAR-q.h));q.move()}for(const q of Pin.all){q.x=clamp(q.x,0,Math.max(0,innerWidth-80));q.y=clamp(q.y,0,innerHeight-120);q.fit()}for(const q of Toy.all){q.still=false;q.y=Math.min(q.y,innerHeight-BAR-q.R);q.go()}},120)});
  addEventListener('keydown',e=>{if(e.ctrlKey&&e.altKey){const f={Space:()=>Corner.toggle(),KeyD:()=>Corner.toggle(),KeyV:()=>Corner.toggle('clipboard'),KeyZ:()=>Undo.back(),KeyN:()=>Notes.fresh(),KeyC:()=>Dropper.start(),KeyT:()=>Reader.start(),KeyP:()=>Snip.start()}[e.code];if(f&&!Over){e.preventDefault();f();did('Shortcuts')}return}
    if(e.defaultPrevented)return;const typing=e.target.matches?.('input,select,textarea,[contenteditable]:not([contenteditable=false])');if(e.key==='Escape'&&Corner.isOpen&&!typing)return Corner.shut();if(typing)return;if(Corner.isOpen&&Corner.tab==='calculator'&&!Pages.calculator.past&&!(e.key==='Enter'&&e.target.matches?.('button')&&!e.target.closest('.calc'))&&!e.target.closest?.('.file'))Pages.calculator.type(e)});
  window.READY=true;
})();
