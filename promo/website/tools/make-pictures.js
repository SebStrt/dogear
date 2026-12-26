// Draws the wallpaper and the sample photo from numbers and writes them to site/js/pictures.js. Needs ffmpeg.
// They are stored as text so the page may read their pixels even when it is opened straight from the disk.
const fs=require('fs'),path=require('path'),{execFileSync}=require('child_process'),os=require('os');
const hash=n=>{n=(n<<13)^n;return 1-((Math.imul(n,Math.imul(n,Math.imul(n,15731))+789221)+1376312589)&0x7fffffff)/1073741824};
const noise=(s,x)=>{const i=Math.floor(x);let f=x-i;f=f*f*(3-2*f);return hash(s*977+i)*(1-f)+hash(s*977+i+1)*f};
const rng=s=>()=>{s|=0;s=s+0x6D2B79F5|0;let t=Math.imul(s^s>>>15,1|s);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296};
const clamp=(v,a=0,b=1)=>v<a?a:v>b?b:v,sm=(a,b,x)=>{x=clamp((x-a)/(b-a));return x*x*(3-2*x)},mix=(a,b,t)=>a.map((v,i)=>v+(b[i]-v)*t);
function land(w,h,seed,P){const d=Buffer.alloc(w*h*3),R=rng(seed),N=7,hs=[],Z=1600/w*(w/1600);
  for(let l=0;l<N;l++){const f=l/(N-1),b=h*(P.hz+f*f*(1.02-P.hz)*.92+f*.05),a=h*(.10+.05*Math.sin(l*2.3+seed));hs.push(Float32Array.from({length:w},(_,i)=>{const u=i/w*P.zoom;let v=0,am=1,fr=1.1+f*1.2;for(let o=0;o<8;o++){v+=am*noise(seed*13+l*37+o,u*fr+l*3.1);am*=.48;fr*=2.07}
    let y=b-a*v;if(l>3){const sp=(l-3)*h*.012,t=u*(150-l*12);y-=sp*Math.pow(1-Math.abs((t%1)*2-1),1.4)*(.45+.55*Math.abs(noise(seed+l*91,Math.floor(t))))*(.6+.4*noise(l+5,u*9))}return y}))}
  for(let i=0;i<w;i++)for(let j=0;j<h;j++){const v=j/h;let col=mix(P.sky,P.glow,Math.pow(clamp(v/(P.hz+.08)),1.5));const sx=(i/w-P.sun)*1.6,sy=v-P.hz+.06;col=mix(col,P.light,.55*Math.exp(-(sx*sx+sy*sy)*9));
    for(let l=0;l<N;l++){const top=hs[l][i];if(j>top-1){const f=l/(N-1),dep=(j-top)/h,fog=clamp(.86-f*.95)+sm(0,.2,dep)*(.36-.3*f);let k=mix(mix(P.mid,P.near,sm(.2,1,f)),P.fog,clamp(fog));const q=1600/w*(w>1000?1:2.5),t=noise(l*7+3,i*q*.05+j*q*.02)*noise(l+9,j*q*.11-i*q*.012)*3*f;k=k.map(z=>z+t);col=mix(col,k,clamp(j-top+1))}}
    const g=(R()+R()-1)*2.4,vg=1-.16*((i/w-.5)**2+(v-.5)**2)*2,o=(j*w+i)*3;for(let k=0;k<3;k++)d[o+k]=clamp(col[k]*vg+g,0,255)}
  return d}
function jpg(w,h,buf,q){const t=path.join(fs.mkdtempSync(path.join(os.tmpdir(),'dg-')),'p');fs.writeFileSync(t+'.rgb',buf);execFileSync('ffmpeg',['-v','error','-y','-f','rawvideo','-pix_fmt','rgb24','-s',`${w}x${h}`,'-i',t+'.rgb','-q:v',q,'-frames:v','1',t+'.jpg']);return fs.readFileSync(t+'.jpg')}
const wall=jpg(2400,1350,land(2400,1350,4,{hz:.36,zoom:3.2,sun:.3,sky:[108,126,132],glow:[205,199,181],light:[240,222,186],fog:[196,197,186],mid:[112,130,131],near:[24,35,35]}),'2');
const valley=jpg(1200,788,land(1200,788,11,{hz:.42,zoom:2,sun:.66,sky:[92,104,122],glow:[222,176,138],light:[250,206,150],fog:[214,172,142],mid:[132,108,106],near:[40,30,32]}),'2');
fs.writeFileSync(path.join(__dirname,'../site/js/pictures.js'),`/* made by tools/make-pictures.js */\nconst PICTURES={wall:'data:image/jpeg;base64,${wall.toString('base64')}',valley:'data:image/jpeg;base64,${valley.toString('base64')}'};\n`);
console.log(wall.length,valley.length);
