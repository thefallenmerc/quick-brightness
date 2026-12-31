const canvas=document.querySelector('canvas'),ctx=canvas.getContext('2d');
const w=canvas.width,h=canvas.height;
let seed=32;
function rand(){seed=(seed*16807)%2147483647;return seed/2147483647}
const sky=ctx.createLinearGradient(0,0,0,h);
['#fb7045','#ffac63','#ffcf80','#ffe392','#ff8c50'].forEach((c,i)=>sky.addColorStop(i/4,c));
ctx.fillStyle=sky;ctx.fillRect(0,0,w,h);
const glow=ctx.createRadialGradient(935,258,70,935,258,600);
glow.addColorStop(0,'#ffeb9c');glow.addColorStop(1,'#ffc97800');
ctx.fillStyle=glow;ctx.fillRect(0,0,w,h);
ctx.fillStyle='#fff6c9';ctx.beginPath();ctx.arc(935,258,123,0,Math.PI*2);ctx.fill();
for(let i=0;i<65;i++){
 const x=rand()*w,y=rand()*340;
 ctx.fillStyle='rgba(255,246,190,'+rand()*.16+')';ctx.beginPath();ctx.ellipse(x,y,rand()*210,rand()*4,0,0,Math.PI*2);ctx.fill();
}
function tree(x,y,size){
 ctx.beginPath();ctx.moveTo(x,y-size);
 for(let i=1;i<9;i++){
 const t=i/9;ctx.lineTo(x-size*t*.21,y-size*(1-t));ctx.lineTo(x-size*t*.07,y-size*(1-t+.1));
 }
 ctx.lineTo(x,y+5);
 for(let i=8;i>0;i--){
 const t=i/9;ctx.lineTo(x+size*t*.21,y-size*(1-t));ctx.lineTo(x+size*t*.07,y-size*(1-t+.1));
 }
 ctx.fill();
}
function ridge(color,points,pines=0){
 let a=Array(w+1);
 function split(x,y,u,v,n){
 if(u-x<=1){a[x]=y;a[u]=v;return}
 const m=Math.floor((x+u)/2),z=(y+v)/2+(rand()-.5)*n;
 split(x,y,m,z,n*.59);split(m,z,u,v,n*.59);
 }
 for(let i=1;i<points.length;i++)split(...points[i-1],...points[i],38);
 ctx.fillStyle=color;ctx.beginPath();ctx.moveTo(0,h);
 for(let i=0;i<=w;i++)ctx.lineTo(i,a[i]);
 ctx.lineTo(w,h);ctx.fill();
 if(pines)for(let x=0;x<w;x+=2+rand()*pines*.12)tree(x,a[Math.floor(x)]+5,pines*(.25+rand()*.88));
}
ridge('#f99b58',[[0,257],[162,308],[311,238],[421,292],[561,251],[900,425],[1150,310],[1270,273],[1500,314]]);
ridge('#f17c49',[[0,188],[98,229],[177,301],[327,352],[639,495],[1104,408],[1316,343],[1500,214]]);
ridge('#dd5738',[[0,324],[210,445],[579,550],[955,463],[1104,496],[1389,348],[1500,333]],10);
ridge('#b44131',[[0,395],[165,423],[425,565],[836,601],[1085,557],[1500,417]],22);
ridge('#822e2c',[[0,510],[146,535],[324,600],[693,694],[981,613],[1109,618],[1360,535],[1500,478]],37);
ridge('#51222a',[[0,542],[192,617],[589,749],[788,781],[1215,633],[1500,581]],57);
ridge('#2d1a23',[[0,645],[175,705],[464,785],[789,866],[1177,772],[1500,661]],83);
for(const [x,y,s] of [[37,760,275],[110,768,190],[1390,760,160],[1450,752,300],[1493,723,207]])tree(x,y,s);
ctx.strokeStyle='#713327';ctx.lineWidth=3;
for(const [x,y,s] of [[385,159,23],[443,130,16],[485,163,11],[344,126,12]]){
 ctx.beginPath();ctx.moveTo(x-s,y-6);ctx.quadraticCurveTo(x-4,y-6,x,y+4);ctx.quadraticCurveTo(x+4,y-8,x+s,y-10);ctx.stroke();
}
const pixels=ctx.getImageData(0,0,w,h);
for(let i=0;i<pixels.data.length;i+=4){
 const noise=(rand()-.5)*13;
 for(let j=0;j<3;j++)pixels.data[i+j]+=noise;
}
ctx.putImageData(pixels,0,0);
const slider=document.querySelector('input'),readout=document.querySelector('output');
function adjust(){
 readout.value=slider.value+'%';
 slider.style.setProperty('--v',readout.value);
 canvas.style.filter='brightness('+(0.15+slider.value*.0118)+')';
}
slider.addEventListener('input',adjust);adjust();

const gear=document.querySelector('.gear'),back=document.querySelector('.return');
const startup=document.querySelector('.startup');
function showSettings(open){
 document.querySelector('.readout').hidden=open;
 document.querySelector('.slider').hidden=open;
 document.querySelector('#settings').hidden=!open;
 (open?back:gear).focus({preventScroll:true});
}
gear.onclick=()=>showSettings(true);
back.onclick=()=>showSettings(false);
startup.onclick=()=>{
 const enabled=startup.getAttribute('aria-checked')!=='true';
 startup.setAttribute('aria-checked',String(enabled));
 startup.querySelector('span').textContent=enabled?'On':'Off';
};
document.querySelector('#settings').addEventListener('keydown',event=>{
 if(event.key==='Escape')showSettings(false);
});
document.querySelector('.close-demo').onclick=()=>showSettings(false);
const quit=document.querySelector('.quit-demo');
quit.onclick=()=>{
 showSettings(false);
 const card=document.querySelector('.flyout');
 card.hidden=true;
 setTimeout(()=>{card.hidden=false;gear.focus({preventScroll:true})},1500);
};
