'use strict';
/* Small helpers, and everything Dogear draws itself: icons, paper, folded paper, and pictures of the pretend screen. */
const $=(s,p=document)=>p.querySelector(s),$$=(s,p=document)=>[...p.querySelectorAll(s)];
const h=html=>{const t=document.createElement('template');t.innerHTML=html.trim();return t.content.firstElementChild};
const clamp=(v,a=0,b=1)=>v<a?a:v>b?b:v,smooth=(a,b,x)=>{x=clamp((x-a)/(b-a));return x*x*(3-2*x)},wait=ms=>new Promise(r=>setTimeout(r,ms));
const cv=(w,h)=>{const c=document.createElement('canvas');c.width=Math.max(1,Math.round(w));c.height=Math.max(1,Math.round(h));return c};
const esc=s=>String(s).replace(/[&<>"]/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;'}[c]));
const INK={chalk:'#ECE8DD',dim:'#A5A299',amber:'#F0B84E',red:'#E06C68',dark:'#2C2E38'};
const CALM=matchMedia('(prefers-reduced-motion:reduce)').matches;

const hash=n=>{n=(n<<13)^n;return 1-((Math.imul(n,Math.imul(n,Math.imul(n,15731))+789221)+1376312589)&0x7fffffff)/1073741824};
const noise=(s,x)=>{const i=Math.floor(x);let f=x-i;f=f*f*(3-2*f);return hash(s*977+i)*(1-f)+hash(s*977+i+1)*f};
const rng=s=>()=>{s|=0;s=s+0x6D2B79F5|0;let t=Math.imul(s^s>>>15,1|s);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296};

/* one animation loop for everything that moves; a function that returns false is finished */
const moving=new Set;let looping=false,lastT=0;
function run(f){moving.add(f);if(!looping){looping=true;lastT=0;requestAnimationFrame(loop)}}
function loop(t){const dt=lastT?Math.min((t-lastT)/1000,.04):.008;lastT=t;for(const f of[...moving])if(moving.has(f)&&f(dt)===false)moving.delete(f);if(moving.size)requestAnimationFrame(loop);else looping=false}

/* redraws a clean outline the way a hand would (Ink.Rough) */
const probe=document.createElementNS('http://www.w3.org/2000/svg','path');
const roughCache={};
function rough(d,seed=1,amp=.42,step=1.6,wave=5){const key=d+seed+amp;return roughCache[key]??=d.split(/(?=M)/).filter(s=>s.trim()).map((sub,i)=>{probe.setAttribute('d',sub);const L=probe.getTotalLength(),n=Math.max(1,Math.ceil(L/step)),sd=seed*31+i*7;let o='';for(let j=0;j<=n;j++){const l=L*j/n,p=probe.getPointAtLength(l);o+=(j?'L':'M')+(p.x+amp*noise(sd,l/wave)).toFixed(2)+','+(p.y+amp*noise(sd+3,l/wave)).toFixed(2)}return o}).join('')}
const icon=(k,s=24)=>`<svg class="ic" width="${s}" height="${s}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="${rough(ICONS[k],k.length)}" stroke-width="${(Math.max(1.4,s/13)*24/s).toFixed(2)}"/><path d="${rough(ICONS[k],k.length+50)}" stroke-width="${(24/s).toFixed(2)}" opacity=".45"/></svg>`;
const boxPath=(w,h,sd)=>rough(`M8,1.5 H${w-8} Q${w-1.5},1.5 ${w-1.5},8 V${h-8} Q${w-1.5},${h-1.5} ${w-8},${h-1.5} H8 Q1.5,${h-1.5} 1.5,${h-8} V8 Q1.5,1.5 8,1.5 Z`,sd,.8,4,18);
/* draws the wobbly outline into every .rb once its size is known */
const boxer=new ResizeObserver(es=>{for(const e of es){const w=e.target.offsetWidth,hh=e.target.offsetHeight;if(w<8)continue;let s=e.target.querySelector(':scope>.rbs');if(!s){s=h('<svg class="rbs" fill="none" stroke="currentColor" stroke-width="1.5" aria-hidden="true"><path/></svg>');e.target.append(s)}s.setAttribute('width',w);s.setAttribute('height',hh);s.firstChild.setAttribute('d',boxPath(w,hh,1+(w*7+hh)%23))}});
const box=el=>{boxer.observe(el);return el};
const btn=(label,cls='',tip='')=>box(h(`<button class="rb ${cls}" ${tip?`title="${esc(tip)}"`:''}><span>${label}</span></button>`));
const icb=(k,tip,s=24,f)=>{const b=h(`<button class="ib" title="${esc(tip)}" aria-label="${esc(tip)}">${icon(k,s)}</button>`);if(f)b.onclick=e=>{e.stopPropagation();f(e)};return b};

/* Ink.Paper: dark ruled paper with a little grain, a few fibres and a red margin */
const PS=Math.min(1.5,Math.max(1,devicePixelRatio||1));
function paper(w,hh,base,upright,margin,from,seed,str=1,sc=PS){w=Math.round(w*sc);hh=Math.round(hh*sc);const c=cv(w,hh),x=c.getContext('2d'),im=x.createImageData(w,hh),d=im.data,R=rng(seed),white=base[0]>160,L=26*sc,ln=white?[128,160,206]:[74,94,128],mg=white?[222,112,112]:[150,62,68],row=new Float32Array(w/3+2|0),S1=new Float32Array(Math.max(w,hh)),S2=new Float32Array(Math.max(w,hh));
  for(let i=0;i<S1.length;i++)S2[i]=.8+.2*Math.sin((i+.5)*.05);
  for(let j=0;j<hh;j++){if(j%3==0)for(let i=0;i<row.length;i++)row[i]=(R()-.5)*5;const fy=hh-j-.5;for(let i=0;i<w;i++){const fx=w-i-.5,g=row[i/3|0]+(R()-.5)*6,al=upright?fx:fy,ac=upright?fy:fx,lines=ac/L+.5|0;let li=0;const near=Math.abs(ac-lines*L);if(near<3*sc){const wob=.45*sc*Math.sin(al*.013/sc+lines*1.7),dl=Math.abs(ac+wob-lines*L)/sc;li=Math.max(0,1-dl/1.1)*.62*str*S2[al|0]}
    const m=(upright?fx:fy)/sc,mi=margin>0?Math.max(0,1-Math.abs(m-(from-margin))/1.2)*.7:0,o=(j*w+i)*4;for(let k=0;k<3;k++){let v=base[k]+g;v+=(ln[k]-v)*li;v+=(mg[k]-v)*mi;d[o+k]=v}d[o+3]=255}}
  for(let f=0;f<w*hh/9000;f++){let px=R()*w,py=R()*hh,a=R()*6.28;const bend=(R()-.5)*.3,n=5+R()*10|0,ad=(5+R()*8|0)*(white?-1:1);for(let i=0;i<n;i++,a+=bend){px+=Math.cos(a);py+=Math.sin(a);if(px<0||py<0||px>=w||py>=hh)break;const o=((py|0)*w+(px|0))*4;for(let k=0;k<3;k++)d[o+k]+=ad}}
  x.putImageData(im,0,0);return c}
const TINTS=[[0x29,0x2A,0x31],[0x22,0x2E,0x3C],[0x23,0x33,0x2C],[0x39,0x28,0x2C],[0x31,0x29,0x3D],[0x39,0x30,0x20],[0xF6,0xF4,0xEE]],WHITE=6;
const sheets={},sheet=t=>sheets[t]??=paper(624,780,TINTS[t],true,26,624,11);

/* ── a picture of the pretend screen, and the words on it ── */
const svgs=new Map;
function svgImage(el){const c=getComputedStyle(el).color,r=el.getBoundingClientRect(),k=el.outerHTML+c;let i=svgs.get(k);if(!i){const s=el.cloneNode(true);s.setAttribute('xmlns','http://www.w3.org/2000/svg');s.setAttribute('width',r.width);s.setAttribute('height',r.height);s.style.color=c;s.removeAttribute('class');i=new Image;i.src='data:image/svg+xml;charset=utf-8,'+encodeURIComponent(s.outerHTML);svgs.set(k,i)}return i.complete&&i.naturalWidth?i:null}
const OWN='#corner,.over,.ghost,.nosnap';
function paint({x=0,y=0,w=innerWidth,h:hh=innerHeight,scale=1,root=$('#desk'),skip=OWN}={}){
  const c=cv(w*scale,hh*scale),g=c.getContext('2d',{willReadFrequently:true});let words=[];g.scale(scale,scale);g.translate(-x,-y);
  const cover=r=>{words=words.filter(q=>{const mx=q.x+q.w/2,my=q.y+q.h/2;return mx<r.left||mx>r.right||my<r.top||my>r.bottom})},solid=s=>s&&s!=='transparent'&&!/, 0\)$/.test(s);
  (function walk(el,al){if(el.matches(skip))return;const s=getComputedStyle(el);if(s.display==='none'||s.visibility==='hidden')return;const a=al*+s.opacity;if(a<.02)return;const r=el.getBoundingClientRect(),out=r.right<x||r.left>x+w||r.bottom<y||r.top>y+hh;if(out&&r.width&&(s.overflow!=='visible'||!el.children.length))return;
    g.save();g.globalAlpha=a;const rad=Math.min(parseFloat(s.borderTopLeftRadius)||0,r.width/2,r.height/2),shape=()=>{g.beginPath();g.roundRect(r.left,r.top,r.width,r.height,rad)};
    if(solid(s.backgroundColor)&&r.width){g.save();if(s.boxShadow!=='none'){g.shadowColor='rgba(0,0,0,.35)';g.shadowBlur=26*scale;g.shadowOffsetY=10*scale}g.fillStyle=s.backgroundColor;shape();g.fill();g.restore();if(a>.6&&!/rgba/.test(s.backgroundColor))cover(r)}
    const bw=parseFloat(s.borderBottomWidth);if(bw&&solid(s.borderBottomColor)){g.strokeStyle=s.borderBottomColor;g.lineWidth=bw;g.beginPath();if(parseFloat(s.borderLeftWidth))g.roundRect(r.left+bw/2,r.top+bw/2,r.width-bw,r.height-bw,rad);else{g.moveTo(r.left,r.bottom-bw/2);g.lineTo(r.right,r.bottom-bw/2)}g.stroke()}
    if(el.tagName==='CANVAS'){if(r.width){let b=r;if(s.objectFit==='contain'){const k=Math.min(r.width/el.width,r.height/el.height),bw=el.width*k,bh=el.height*k;b={left:r.left+(r.width-bw)/2,top:r.top+(r.height-bh)/2,width:bw,height:bh}}g.drawImage(el,b.left,b.top,b.width,b.height);if(!el.classList.contains('clear'))cover(r);if(el.words)for(const q of el.words){const k=b.width/el.wordsW;words.push({t:q.t,x:b.left+q.x*k,y:b.top+q.y*k,w:q.w*k,h:q.h*k})}}}
    else if(el.tagName==='svg'){const i=svgImage(el);if(i)g.drawImage(i,r.left,r.top,r.width,r.height)}
    else{if(s.overflow!=='visible'){shape();g.clip()}
      const text=(t,b)=>{g.font=`${s.fontStyle} ${s.fontWeight} ${s.fontSize} ${s.fontFamily}`;g.fillStyle=s.color;const m=g.measureText('x'),as=m.fontBoundingBoxAscent,de=m.fontBoundingBoxDescent;g.fillText(t,b.left,b.top+(b.height-as-de)/2+as);words.push({t,x:b.left,y:b.top,w:b.width,h:b.height})};
      if(el.tagName==='INPUT'){if(el.type!=='range'&&el.value)text(el.value,{left:r.left+4,top:r.top,width:r.width,height:r.height})}
      else{const kids=[...el.childNodes].map((n,i)=>[n,n.nodeType===1?+getComputedStyle(n).zIndex||0:0,i]).sort((p,q)=>p[1]-q[1]||p[2]-q[2]);
        for(const[n]of kids)if(n.nodeType===1)walk(n,a);else if(n.nodeType===3&&n.data.trim()){const re=/\S+/g,rg=document.createRange();let m;while(m=re.exec(n.data)){rg.setStart(n,m.index);rg.setEnd(n,m.index+m[0].length);const b=rg.getClientRects()[0];if(b&&b.right>x&&b.left<x+w&&b.bottom>y&&b.top<y+hh)text(m[0],b)}}}}
    g.restore()})(root,1);
  c.words=words.map(q=>({...q,x:q.x-x,y:q.y-y}));c.wordsW=w;return c}

/* ── folded paper (Origami) ── */
const LIGHT=(()=>{const v=[-.45,-.7,.62],l=Math.hypot(...v);return v.map(q=>q/l)})(),v3={x:(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],d:(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2],n:a=>{const l=Math.hypot(...a)||1;return a.map(q=>q/l)},s:(...t)=>[0,1,2].map(i=>t.reduce((q,[k,a])=>q+k*a[i],0))};
const lit=(t,k)=>{const c=TINTS[t];if(c[0]>160)k=.55+.23*k;return`rgb(${c.map(v=>clamp(v*k,0,255)|0)})`},edge=(t,a)=>t===WHITE?`rgba(80,84,96,${a})`:`rgba(236,232,221,${a})`,rule=t=>t===WHITE?'rgba(140,168,208,.95)':'rgba(74,94,128,.95)';
const path=(g,p)=>{g.beginPath();p.forEach((q,i)=>i?g.lineTo(q[0],q[1]):g.moveTo(q[0],q[1]));g.closePath()};
function cutPoly(p,a,n,side){const r=[],D=q=>side*((q[0]-a[0])*n[0]+(q[1]-a[1])*n[1]);for(let i=0;i<p.length;i++){const u=p[i],v=p[(i+1)%p.length],du=D(u),dv=D(v);if(du>=-1e-6)r.push(u);if(du>1e-6&&dv<-1e-6||du<-1e-6&&dv>1e-6){const k=du/(du-dv);r.push([u[0]+(v[0]-u[0])*k,u[1]+(v[1]-u[1])*k])}}return r}
function foldPile(pile,a,n,ang){if(ang<=0)return pile;const k=Math.cos(ang)-1,at=n[0]*a[0]+n[1]*a[1],f=new DOMMatrix([1+k*n[0]*n[0],k*n[0]*n[1],k*n[0]*n[1],1+k*n[1]*n[1],-k*n[0]*at,-k*n[1]*at]),stay=[],turn=[];for(const l of pile){const s=cutPoly(l.p,a,n,-1);if(s.length>2)stay.push({...l,p:s});const t=cutPoly(l.p,a,n,1);if(t.length>2)turn.push({p:t.map(q=>[f.a*q[0]+f.c*q[1]+f.e,f.b*q[0]+f.d*q[1]+f.f]),m:f.multiply(l.m),dark:l.dark+.45*Math.sin(ang)})}return stay.concat(turn.reverse())}
function drawPile(g,skin,w,hh,tint,pile,p){g.lineWidth=1;for(const l of pile){const back=l.m.a*l.m.d-l.m.b*l.m.c<0;path(g,l.p);if(back){g.fillStyle=lit(tint,1.32);g.fill()}else{g.save();g.clip();g.transform(l.m.a,l.m.b,l.m.c,l.m.d,l.m.e,l.m.f);g.drawImage(skin,0,0,w,hh);g.restore();path(g,l.p)}if(l.dark>.01){g.fillStyle=`rgba(0,0,0,${Math.min(.6,l.dark)})`;g.fill()}g.strokeStyle=edge(tint,.16+.12*p);g.stroke()}}
const flatSheet=(w,hh)=>[{p:[[0,0],[w,0],[w,hh],[0,hh]],m:new DOMMatrix,dark:0}],sm1=t=>smooth(0,1,t);
function dart(g,skin,w,hh,t,p){const one=Math.PI*sm1(p/.55),two=Math.PI*sm1((p-.45)/.55),c=Math.cos(Math.PI/8),s=Math.sin(Math.PI/8),q=Math.SQRT1_2,top=[w/2,0];let l=flatSheet(w,hh);l=foldPile(l,top,[-q,-q],one);l=foldPile(l,top,[q,-q],one);l=foldPile(l,top,[-c,-s],two);l=foldPile(l,top,[c,-s],two);drawPile(g,skin,w,hh,t,l,p)}
function hat(g,skin,w,hh,t,p){const one=Math.PI*sm1(p/.45),two=Math.PI*sm1((p-.38)/.37),three=Math.PI*sm1((p-.72)/.28),u=Math.max(1,w/hh),q=1/Math.sqrt(1+u*u),r=u*q,top=[w/2,hh/2];let l=flatSheet(w,hh);l=foldPile(l,top,[0,-1],one);l=foldPile(l,top,[-q,-r],two);l=foldPile(l,top,[q,-r],two);l=foldPile(l,[0,hh*.87],[0,1],three);drawPile(g,skin,w,hh,t,l,p)}
function boat(g,x,y,len,deg,side,time,wet,t){g.save();g.translate(x,y);g.save();g.rotate(deg*Math.PI/180);const P=(a,b)=>[a*len*side,b*len],k=len/112,F=(l,...p)=>{path(g,p);g.fillStyle=lit(t,l);g.fill();g.strokeStyle=edge(t,.62);g.lineWidth=1.25*k;g.stroke()},L=(a,b)=>{g.beginPath();g.moveTo(...a);g.lineTo(...b);g.strokeStyle=rule(t);g.lineWidth=1.1*k;g.stroke()};g.lineJoin='round';
  F(.95,P(-.5,-.25),P(0,-.13),P(.5,-.25),P(.3,.06),P(-.3,.06));F(1.95,P(-.2,-.02),P(0,-.5),P(0,-.02));F(1.35,P(0,-.02),P(0,-.5),P(.2,-.02));for(const q of[.4,.62,.84]){L(P(-.2*q,-.5+.48*q),P(0,-.5+.48*q));L(P(0,-.5+.48*q),P(.2*q,-.5+.48*q))}
  F(2.05,P(-.5,-.25),P(0,-.08),P(0,.13),P(-.29,.13));F(1.6,P(0,-.08),P(.5,-.25),P(.29,.13),P(0,.13));for(const q of[.3,.62]){L(P(-.5+.21*q,-.25+.38*q),P(0,-.08+.21*q));L(P(0,-.08+.21*q),P(.5-.21*q,-.25+.38*q))}g.restore();
  if(wet>.01){g.globalAlpha=Math.min(1,wet);g.strokeStyle='rgba(126,166,216,.85)';g.lineWidth=1.5*k;for(let r=0;r<2;r++){const w=len*(r?.33:.5);g.beginPath();for(let q=-w;q<=w;q+=3){const f=1-(q/w)**4,yy=-(r?5.4:2.4)*k+2.3*k*f*Math.sin(q/6.5+time*(r?-2.4:3.1));q===-w?g.moveTo(q,yy):g.lineTo(q,yy)}g.stroke()}}g.restore()}
function plane(g,x,y,len,span,hx,hy,side,tilt,flat,t){const f=[hx,hy,0],up=side*Math.cos(tilt)*(1-flat),u=[hy*up,-hx*up,Math.sqrt(Math.max(0,1-up*up))],w=v3.x(f,u),o=1-flat,nose=v3.s([.55*len,f]),tail=v3.s([-.45*len,f]),lt=v3.s([1,tail],[span*len,w],[.08*len*o,u]),rt=v3.s([1,tail],[-span*len,w],[.08*len*o,u]),li=v3.s([1,tail],[.04*len*o,w]),ri=v3.s([1,tail],[-.04*len*o,w]),ke=v3.s([1,tail],[.07*len,f],[-.25*len*o,u]);g.save();g.translate(x,y);g.lineJoin='round';
  for(const[p,wing]of[[[nose,lt,li],1],[[nose,ri,rt],1],[[nose,li,ke],0],[[nose,ke,ri],0]].sort((a,b)=>a[0].reduce((s,v)=>s+v[2],0)-b[0].reduce((s,v)=>s+v[2],0))){let n=v3.x(v3.s([1,p[1]],[-1,p[0]]),v3.s([1,p[2]],[-1,p[0]]));if(Math.hypot(...n)<.1)continue;n=v3.n(n);if(n[2]<0)n=n.map(v=>-v);path(g,p);g.fillStyle=lit(t,.75+1.35*Math.max(0,v3.d(n,LIGHT)));g.fill();g.strokeStyle=edge(t,.62);g.lineWidth=1.2*len/118;g.stroke();if(wing){g.strokeStyle=rule(t);g.lineWidth=1;g.beginPath();for(const q of[.35,.6,.85]){const a=v3.s([1-q,p[0]],[q,p[1]]),b=v3.s([1-q,p[0]],[q,p[2]]);g.moveTo(a[0],a[1]);g.lineTo(b[0],b[1])}g.stroke()}}g.restore()}
const MG=12,KNOTS=(()=>{const r=rng(9),J=n=>n===0||n===MG?n:n+(r()-.5)*.78;return Array.from({length:169},(_,k)=>[J(k%13)/MG,J(k/13|0)/MG])})(),LUMP=(()=>{const r=rng(5);return Array.from({length:169},(_,k)=>{const x=k%13*2/MG-1,y=(k/13|0)*2/MG-1,ring=Math.max(Math.abs(x),Math.abs(y)),a=Math.atan2(y,x)+(r()-.5)*.3/Math.max(ring,.3),pol=Math.PI*.95*Math.min(1,ring+(r()-.5)*.07),q=.8+.27*r();return[Math.sin(pol)*Math.cos(a)*q,Math.sin(pol)*Math.sin(a)*q,Math.cos(pol)*q]})})();
const ballSize=(w,hh)=>clamp(Math.sqrt(w*hh)*.135,30,52);
function mesh(g,skin,w,hh,t,v,shade){const T=[],add=(a,b,c)=>{let n=v3.x(v3.s([1,v[b]],[-1,v[a]]),v3.s([1,v[c]],[-1,v[a]]));const l=Math.hypot(...n);if(l<.05)return;n=n.map(q=>q/l);T.push({z:v[a][2]+v[b][2]+v[c][2],k:[a,b,c],nz:n[2],l:Math.max(0,v3.d(n[2]<0?n.map(q=>-q):n,LIGHT))})};
  for(let j=0;j<MG;j++)for(let i=0;i<MG;i++){const a=j*13+i,b=a+1,c=a+13,d=c+1;if((i+j)%2===0){add(a,b,d);add(a,d,c)}else{add(a,b,c);add(b,d,c)}}
  T.sort((p,q)=>p.z-q.z);for(const q of T){if(Math.abs(q.nz)<.02||!skin&&q.z<0)continue;const[A,B,C]=q.k.map(i=>v[i]),o=[(A[0]+B[0]+C[0])/3,(A[1]+B[1]+C[1])/3],G=p=>{const x=p[0]-o[0],y=p[1]-o[1],l=Math.hypot(x,y);return l<.01?p:[p[0]+x*.8/l,p[1]+y*.8/l]};path(g,[G(A),G(B),G(C)]);
    if(!skin){g.fillStyle=lit(t,t===WHITE?-.35+2.4*q.l:.5+1.6*q.l);g.fill();continue}
    if(q.nz<0){g.fillStyle=lit(t,1.32);g.fill()}else{const[a,b,c]=q.k.map(i=>[KNOTS[i][0]*w,KNOTS[i][1]*hh]),s=new DOMMatrix([b[0]-a[0],b[1]-a[1],c[0]-a[0],c[1]-a[1],a[0],a[1]]).invertSelf(),m=new DOMMatrix([B[0]-A[0],B[1]-A[1],C[0]-A[0],C[1]-A[1],A[0],A[1]]).multiply(s);if(!isFinite(m.a))continue;g.save();g.clip();g.transform(m.a,m.b,m.c,m.d,m.e,m.f);g.drawImage(skin,0,0,w,hh);g.restore();path(g,[G(A),G(B),G(C)])}
    const k=(q.l-.5)*shade;g.fillStyle=k<0?`rgba(0,0,0,${Math.min(.7,-k*1.15)})`:`rgba(236,232,221,${Math.min(.4,k*.55)})`;g.fill()}}
function crumple(g,skin,w,hh,t,hand,p){const e=sm1(p),R=Math.min(w,hh)*.42*(1-e)+ballSize(w,hh)*e,mid=[w/2+(hand[0]-w/2)*p*p,hh/2+(hand[1]-hh/2)*p*p];mesh(g,skin,w,hh,t,LUMP.map((L,k)=>{const[u,v]=KNOTS[k],far=Math.hypot(u,1-v)/1.4143,q=sm1(p*1.75-.75*far),tug=Math.exp(-far*far*14)*(1-q),fx=u*w+hand[0]*tug,fy=v*hh+(hand[1]-hh)*tug,wave=Math.sin(Math.PI*Math.min(1,q+p*.25)),n=26*wave*(1-q);return[fx+(mid[0]+L[0]*R-fx)*q+L[0]*n,fy+(mid[1]+L[1]*R-fy)*q+L[1]*n,L[2]*R*q+(Math.hypot(...L)-.93)*260*wave*(1-q)]}),sm1(p*2.4))}
const mul3=(a,b)=>[0,1,2].map(i=>[0,1,2].map(j=>a[i][0]*b[0][j]+a[i][1]*b[1][j]+a[i][2]*b[2][j])),turn3=(ax,a)=>{const c=Math.cos(a),s=Math.sin(a);return ax==='z'?[[c,-s,0],[s,c,0],[0,0,1]]:ax==='y'?[[c,0,s],[0,1,0],[-s,0,c]]:[[1,0,0],[0,c,-s],[0,s,c]]};
const paperBall=(g,x,y,r,rot,t)=>mesh(g,null,1,1,t,LUMP.map(v=>[x+r*v3.d(rot[0],v),y+r*v3.d(rot[1],v),r*v3.d(rot[2],v)]),1);

/* ── the sample pictures ── */
const picture=src=>new Promise(r=>{const i=new Image;i.onload=()=>{const c=cv(i.naturalWidth,i.naturalHeight);c.getContext('2d').drawImage(i,0,0);r(c)};i.onerror=()=>r(cv(400,260));i.src=src});
const crop=(s,w,hh,sx=0,sy=0,sw=s.width,sh=s.height)=>{const c=cv(w,hh),x=c.getContext('2d');x.imageSmoothingQuality='high';x.drawImage(s,sx,sy,sw,sh,0,0,c.width,c.height);return c};
const cover=(s,w,hh,px=.5)=>{const k=Math.max(w/s.width,hh/s.height),sw=w/k,sh=hh/k;return crop(s,w,hh,(s.width-sw)*px,(s.height-sh)/2,sw,sh)};
function libraryPicture(){const c=cv(800,576),g=c.getContext('2d'),f='"Segoe UI",system-ui,sans-serif';c.words=[];c.wordsW=800;const T=(s,x,y,z,w=400)=>{g.font=`${w} ${z}px ${f}`;for(const t of s.split(' ')){const m=g.measureText(t).width;g.fillText(t,x,y);c.words.push({t,x,y:y-z*.82,w:m,h:z*1.05});x+=m+g.measureText(' ').width}};
  g.fillStyle='#EFEBE2';g.fillRect(0,0,800,576);g.fillStyle='#24433B';g.fillRect(0,0,800,128);g.fillStyle='#EFEBE2';T('Town library',52,84,54,600);g.fillStyle='#24302D';[['Monday to Friday','9:00 to 18:00'],['Saturday','10:00 to 14:00'],['Sunday','closed']].forEach(([a,b],i)=>{T(a,52,216+i*72,38);T(b,472,216+i*72,38)});T('Books can be returned at any time, box by the door.',52,484,29);return c}
