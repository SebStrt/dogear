'use strict';
/* What the calculator knows. Follows Calculator.cs; numbers are shown with 15 digits, so 0.1 + 0.2 is 0.3. */
class Calc{
  constructor(){this.mem=null;this.deg=true;this.past=[];this.clear()}
  static rank(o){return o==='+'||o==='−'?1:o==='×'||o==='÷'||o==='mod'?2:3}
  static bad(s){throw{calc:s}}
  static ok(v){if(Number.isNaN(v))Calc.bad('that isn’t possible');if(!isFinite(v))Calc.bad('too big for me');return v}
  static text(v,group=true){const a=Math.abs(v);if(!a)return'0';if(a>=1e16||a<1e-9)return v.toExponential(11).replace(/\.?0+e/,'e');const s=(+v.toPrecision(15)).toLocaleString('en-GB',{useGrouping:group,maximumFractionDigits:16,maximumSignificantDigits:15});return s}
  get cur(){return this.entry!=null?+this.entry.replace(/[.e+-]+$/,'')||0:this.val}
  get operand(){return this.entry!=null||this.has}
  get last(){return this.t.at(-1)}
  get closed(){return this.last?.k===')'}
  get deep(){return this.t.filter(q=>q.k==='(').length-this.t.filter(q=>q.k===')').length}
  get shown(){if(this.error)return this.error;if(this.entry==null)return Calc.text(this.val);const[n,e]=this.entry.split('e'),[w,d]=n.split('.'),neg=w.startsWith('-');return(neg?'-':'')+Number(w.replace('-','')||0).toLocaleString('en-GB')+(d==null?'':'.'+d)+(e==null?'':'e'+e)}
  get line(){return this.done||this.error?this.said:this.join()+(this.label&&this.has&&this.entry==null?(this.t.length?' ':'')+this.label:'')}
  join(){let b='';for(const q of this.t){if(b&&!b.endsWith('(')&&q.k!==')')b+=' ';b+=q.s}return b}
  clear(){this.t=[];this.entry=null;this.val=0;this.has=this.done=false;this.label=this.op=null;this.error=null;this.said=''}
  fresh(){if(this.error)this.clear();else if(this.done){this.t=[];this.entry=null;this.has=false;this.label=null;this.done=false;this.val=0}}
  times(){if(this.closed)this.t.push({s:'×',k:'o'})}
  put(v,label=null){this.fresh();this.times();this.entry=null;this.val=v;this.has=true;this.label=label}
  push(){const c=this.cur;if(this.operand)this.t.push({s:this.label??Calc.text(c,false),v:c,k:'n'});this.val=c;this.entry=null;this.has=false;this.label=null}
  back_(){let i=this.t.length,d=0;while(i>0){const k=this.t[i-1].k;if(k===')')d++;if(k==='('&&d--===0)break;i--}return i}
  try(f){const was=this.join();try{f()}catch(e){if(!e.calc)throw e;this.said=this.join()||was;this.error=e.calc}}
  redo(){if(this.done){const v=this.val;this.fresh();this.put(v)}}
  oper(o){if(this.error)return;this.redo();this.try(()=>{if(!this.operand&&this.last?.k==='o')this.t.pop();else if(!this.operand&&!this.closed)this.put(this.val);this.push();const i=Calc.rank(o)===1?this.back_():this.t.length;if(i<this.t.length)this.val=this.work(this.t.slice(i));this.t.push({s:o,k:'o'})})}
  equals(){if(this.error)return this.clear();this.try(()=>{if(this.done){if(!this.op)return;this.t=[{s:Calc.text(this.val,false),v:this.val,k:'n'},{s:this.op,k:'o'},{s:Calc.text(this.with,false),v:this.with,k:'n'}]}else{if(!this.operand&&!this.closed)this.put(this.val);this.push();while(this.deep>0)this.t.push({s:')',k:')'});this.op=this.t.length>2&&this.last.k==='n'&&this.t.at(-2).k==='o'?this.t.at(-2).s:null;this.with=this.last.v}
    this.said=this.join()+' =';this.val=this.work(this.t);this.done=true;this.has=false;this.past.unshift({line:this.said,v:this.val});this.past.length=Math.min(60,this.past.length)})}
  work(t){const n=[],o=[],sum=(a,b)=>Math.abs(a+b)<Math.abs(a)*2e-15?0:a+b,go=()=>{const p=o.pop(),b=n.pop(),a=n.pop();n.push(Calc.ok(p==='+'?sum(a,b):p==='−'?sum(a,-b):p==='×'?a*b:p==='÷'?b?a/b:Calc.bad(a?'can’t divide by zero':'that isn’t possible'):p==='mod'?b?a-b*Math.floor(a/b):Calc.bad('can’t divide by zero'):p==='^'?!a&&b<0?Calc.bad('can’t divide by zero'):a**b:!b?Calc.bad('that isn’t possible'):a<0&&Math.abs(b)%2===1?-((-a)**(1/b)):a**(1/b)))};
    for(const x of t)if(x.k==='n')n.push(x.v);else if(x.k==='(')o.push('(');else if(x.k===')'){while(o.at(-1)!=='(')go();o.pop()}else{while(o.length&&o.at(-1)!=='('&&(Calc.rank(o.at(-1))>Calc.rank(x.s)||Calc.rank(o.at(-1))===Calc.rank(x.s)&&x.s!=='^'))go();o.push(x.s)}while(o.length)go();return n.pop()}
  fn(f){if(this.error)return;this.redo();let x,l,cut=-1;if(this.closed&&!this.operand){let i=this.t.length-1,d=0;do{if(this.t[i].k===')')d++;if(this.t[i].k==='(')d--;i--}while(d>0);cut=i+1;x=this.val;const keep=this.t;this.t=keep.slice(cut);l=this.join();this.t=keep}else{x=this.cur;l=`(${this.label??Calc.text(x,false)})`}
    this.try(()=>{const D=this.deg,r=D?x*Math.PI/180:x,b=D?180/Math.PI:1,no=()=>Calc.bad('that isn’t possible'),tr=v=>Math.abs(v)<1e-15?0:+v.toPrecision(14);let y;switch(f){case'√':y=x<0?no():Math.sqrt(x);break;case'∛':y=Math.cbrt(x);break;case'sqr':y=x*x;break;case'cube':y=x*x*x;break;case'1/':y=x?1/x:Calc.bad('can’t divide by zero');break;case'abs':y=Math.abs(x);break;case'sin':y=D&&x%180===0?0:tr(Math.sin(r));break;case'cos':y=D&&Math.abs(x%180)===90?0:tr(Math.cos(r));break;case'tan':y=D&&Math.abs(x%180)===90?no():D&&x%180===0?0:tr(Math.tan(r));break;case'asin':y=tr(Math.asin(x)*b);break;case'acos':y=tr(Math.acos(x)*b);break;case'atan':y=tr(Math.atan(x)*b);break;case'ln':y=x<=0?no():Math.log(x);break;case'log':y=x<=0?no():tr(Math.log10(x));break;case'e^':y=Math.exp(x);break;case'10^':y=10**x;break;case'fact':if(x<0||x%1)no();if(x>170)Calc.bad('too big for me');y=1;for(let i=2;i<=x;i++)y*=i;break;default:y=x}
      y=Calc.ok(y);if(cut>=0)this.t.length=cut;this.entry=null;this.put(y,f==='fact'?l+'!':f+l)})}
  percent(){if(this.error)return;this.redo();if(this.closed)return;const c=this.cur;if(this.t.length>1&&/[+−]/.test(this.last.s)){const o=this.t.pop(),i=this.back_(),part=this.t.slice(i);this.t.push(o);this.try(()=>{const r=Calc.ok(this.work(part)*c/100);this.entry=null;this.put(r)})}else{this.entry=null;this.put(Calc.ok(c/100))}}
  settle(){if(!this.done&&this.entry!=null){const v=this.cur;this.entry=null;this.put(v)}}
  key(k){if(/^\d$/.test(k)){if(this.entry?.includes('e')&&!this.done){if(this.entry.length<24&&Math.abs(+(this.entry+k))<1e300)this.entry+=k;return}this.fresh();this.times();if(this.entry==null){this.entry='';this.label=null}if(this.entry.replace(/\D/g,'').length>=15)return;this.entry=this.entry.replace(/^(-?)0$/,'$1')+k;return}
    switch(k){case'.':this.fresh();this.times();this.entry??='0';this.label=null;if(!/[.e]/.test(this.entry))this.entry+='.';break;case'+':case'−':case'×':case'÷':case'mod':case'^':case'yroot':this.oper(k);break;case'=':this.equals();break;case'(':this.fresh();if(this.operand){this.push();this.t.push({s:'×',k:'o'})}else this.times();this.t.push({s:'(',k:'('});break;
      case')':if(this.error||this.done||this.deep<=0)break;this.try(()=>{if(!this.operand&&!this.closed)this.put(this.val);this.push();this.val=this.work(this.t.slice(this.back_()));this.t.push({s:')',k:')'})});break;case'%':this.percent();break;
      case'±':if(this.error)break;if(this.done){const v=this.val;this.fresh();this.put(-v)}else if(this.entry!=null)this.entry=this.entry[0]==='-'?this.entry.slice(1):'-'+this.entry;else if(!this.closed)this.put(-this.val,this.label?`-(${this.label})`:null);break;
      case'⌫':if(this.error)this.clear();else if(this.done)this.t=[];else if(this.entry!=null){this.entry=this.entry.slice(0,-1);if(!this.entry||this.entry==='-')this.entry='0'}break;case'C':this.clear();break;case'CE':if(this.error||this.done)this.clear();else{this.entry='0';this.label=null}break;
      case'exp':if(!this.error&&!this.done&&this.entry!=null&&!this.entry.includes('e'))this.entry=this.entry.replace(/\.$/,'')+'e+';break;case'π':this.put(Math.PI,'π');break;case'e':this.put(Math.E,'e');break;case'MC':this.mem=null;break;case'MR':if(this.mem!=null)this.put(this.mem);break;case'MS':if(!this.error){this.mem=this.cur;this.settle()}break;case'M+':case'M−':if(!this.error){this.mem=Calc.ok((this.mem??0)+(k==='M+'?1:-1)*this.cur);this.settle()}break;default:this.fn(k)}}
}
const calc=new Calc;
