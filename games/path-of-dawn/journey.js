/* An original playable journey. Chapter changes are committed only on completed actions. */
(() => {
'use strict';
const $ = s=>document.querySelector(s), T=window.THREE;
const hud=$('#hud'), menu=$('#title'), dialog=$('#dialogue'), veil=$('#veil'), panel=$('#panel');
const world=$('#world'), act=$('#act'), markers=$('#markers'), action=$('#action'), map=$('#radar');
const SAVE='galilee.deep.v1', PREF='galilee.view.v1';
const clamp=(x,a,b)=>Math.max(a,Math.min(x,b)), tau=Math.PI*2;
const wrap=a=>Math.atan2(Math.sin(a),Math.cos(a)), later=ms=>new Promise(r=>setTimeout(r,ms));
const get=k=>{try{return JSON.parse(localStorage.getItem(k))}catch{return null}};
const put=(k,v)=>{try{localStorage.setItem(k,JSON.stringify(v));return true}catch{return false}};
let opts=Object.assign({third:true,muted:false,full:true},get(PREF)||{});
const sound=name=>window.song?.effect(name), dimSound=()=>window.song?.mute(opts.muted||document.hidden);
const roles={
 jesus:['예수님','traveler',0,1,.49,.24], joseph:['요셉','family',0,2,.456,.091], mary:['마리아','family',1,2,.49,.111],
 simon:['시몬','people',0,2,.493,.078],hanna:['한나','people',1,2,.535,.093],
 old:['나오미','villagers',0,4,.48,.114],john:['세례 요한','villagers',1,4,.47,.095],
 youth:['어부','villagers',2,4,.46,.098],rachel:['라헬','villagers',3,4,.47,.107]
};
const books=[
 ['나사렛의 아침','누가복음 2장 51–52절','예수는 부모와 함께 나사렛으로 돌아가 순종하며 지내셨다. 지혜와 키가 자라고, 하나님과 사람에게 더욱 사랑을 받으셨다.'],
 ['요단강에서','누가복음 3장 21–22절','예수께서도 세례를 받으시고 기도하실 때에 하늘이 열렸다. 성령이 비둘기 같은 모습으로 그 위에 내려오시고 하늘에서 소리가 들렸다.'],
 ['빈 그물','누가복음 5장 1–5절','밤이 새도록 애썼지만 아무것도 잡지 못했습니다. 그러나 선생님께서 말씀하시니 그물을 내리겠습니다.'],
 ['깊은 데로','누가복음 5장 6–11절','그물을 내리자 물고기가 너무 많이 잡혀 그물이 찢어지기 시작했다. 시몬은 다른 배에 있는 동료들에게 손짓해 도와 달라고 했다. 그들은 배를 뭍에 대고 모든 것을 남겨 둔 채 예수를 따랐다.']
];
const places=['나사렛','요단강','갈릴리 호수'];
const steps=[
 ['joseph','요셉에게 아침 인사하기'],['bread','탁자에서 빵 챙기기'],['mary','마리아에게 인사하기'],['gate','요단강으로 떠나기'],
 ['john','강가에서 요한 만나기'],['water','강물에 들어가 세례 받기'],
 ['hanna','시장 앞에서 한나 만나기'],['simon','그물을 씻는 시몬 찾기'],['pier','선착장에서 배에 오르기'],
 ['simon','시몬과 이야기하기'],['pier','호숫가 자유롭게 둘러보기']
];
const names={bread:'길에서 나눌 빵',gate:'요단강으로',water:'세례 받기',pier:'배에 오르기',charm:'호숫가의 기록'};
let state, mode='home', beforeModal, hero, env, clock=0, yTime=0,renderer,camera,camYaw=0,camPitch=-.1,third=false;
let goals=[], target=null, current=null, auto=null, lineList=[], onDone, effectLoop=null;
let scenePartner, speaksAsHero=false, choice=0, tipTimer, zoneTimer, prev=0, saveTimer=0, look=null, thumb=null, sx=0,sz=0;
const keys=new Set(), cache=[], imgs={}, tex={}, p={x:0,z:5,yaw:0};
let fading=false,started=false, stride=0, jog=0;
const valid=save=>save&&Number.isInteger(save.step)&&steps[save.step]&&Array.isArray(save.notes);
const area=step=>step<4?0:step<6?1:2;
function save(){
 if(!state)return;
 state.pos=[p.x,p.z,p.yaw];state.zone=area(state.step);
 if(!put(SAVE,state)&&!save.failed){save.failed=true;tip('이 브라우저에서는 저장할 수 없습니다.')}
}
function refreshTitle(){
 const was=valid(get(SAVE));$('#begin').textContent=was?'이어서 걷기':'여정 시작'; $('#new').hidden=!was;
}
function tip(t){clearTimeout(tipTimer);$('#toast').hidden=false;$('#toast').textContent=t;tipTimer=setTimeout(()=>$('#toast').hidden=true,2500)}
function locationName(){
 const e=$('#location');clearTimeout(zoneTimer);e.hidden=false;e.querySelector('small').textContent=['떠나는 날','물가의 기도','깊은 데로'][env.i];
 e.querySelector('strong').textContent=places[env.i];zoneTimer=setTimeout(()=>{e.hidden=true},2850)
}
function clearInput(){keys.clear();auto=null;look=thumb=null;sx=sz=jog=0;$('#stick i').style.transform='';window.song?.walk(0)}
function change(next){
 clearInput();mode=next;hud.hidden=next!=='walk';dialog.hidden=next!=='talk';action.hidden=next!=='game';
 if(next!=='walk'){$('#location').hidden=true;$('#toast').hidden=true}
}
function fade(fn){
 if(fading)return;fading=true;change('travel');const overlay=$('#curtain');
 overlay.classList.add('fade');
 setTimeout(async()=>{await fn();overlay.classList.remove('fade');setTimeout(()=>fading=false,500)},510)
}
function resize(){
 if(!renderer)return;
 const w=world.clientWidth,h=world.clientHeight;
 renderer.setPixelRatio(Math.min(window.devicePixelRatio||1,opts.full?1.8:1,Math.sqrt((opts.full?2200000:850000)/(w*h))));
 renderer.setSize(w,h,false);camera.aspect=w/h;camera.fov=w<h?72:59;camera.updateProjectionMatrix();
}
window.addEventListener('resize',resize);
function sky(scene){
 const material=new T.ShaderMaterial({side:T.BackSide,depthWrite:false,uniforms:{paint:{value:tex.sky}},
 vertexShader:'varying vec3 d;void main(){d=position;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}',
 fragmentShader:`uniform sampler2D paint;varying vec3 d;
 void main(){
 vec3 n=normalize(d);
 float u=.32+atan(n.x,-n.z)/3.14159;
 float alt=asin(n.y);
 float v=clamp(.145+alt*1.36,0.01,.996);
 vec3 col=texture2D(paint,vec2(u,v)).rgb;
 col=mix(col,vec3(.095,.34,.74),smoothstep(.43,1.10,alt));
 col=mix(vec3(.80,.87,.91),col,smoothstep(-.02,.19,alt));
 gl_FragColor=vec4(col,1.);
 #include <colorspace_fragment>
 }`});
 const dome=new T.Mesh(new T.SphereGeometry(390,48,32),material);
 dome.renderOrder=-20;scene.add(dome);return dome;
}
function shade(parent,x,z,size){
 if(!tex.shade){
  const c=document.createElement('canvas');c.width=c.height=96;const ctx=c.getContext('2d'), g=ctx.createRadialGradient(48,48,0,48,48,48);
  g.addColorStop(0,'rgba(29,21,34,.65)');g.addColorStop(.5,'rgba(39,25,30,.27)');g.addColorStop(1,'rgba(23,15,36,0)');ctx.fillStyle=g;ctx.fillRect(0,0,96,96);
  tex.shade=new T.CanvasTexture(c);
 }
 const o=new T.Mesh(new T.PlaneGeometry(size*1.26,size),new T.MeshBasicMaterial({map:tex.shade,transparent:true,depthWrite:false,polygonOffset:true,polygonOffsetFactor:-2}));
 o.rotation.x=-Math.PI/2;o.position.set(x,.032,z);parent.add(o);return o;
}
async function init(){
 if(renderer)return;
 if(!T)throw Error('WebGL library');
 const cv=document.createElement('canvas');world.appendChild(cv);
 const engine=new T.WebGLRenderer({canvas:cv,antialias:true,alpha:false,powerPreference:'high-performance'});
 engine.outputColorSpace=T.SRGBColorSpace;
 camera=new T.PerspectiveCamera(59,1,.035,520);camera.rotation.order='YXZ';
 await Promise.all(['family','people','villagers','sky','traveler','catch'].map(async name=>{
   const img=new Image();img.src='art/'+name+'.webp';await img.decode();imgs[name]=img;
   const t=new T.Texture(img);t.colorSpace=T.SRGBColorSpace;t.anisotropy=4;t.needsUpdate=true;tex[name]=t;
 }));
 tex.sky.wrapS=T.MirroredRepeatWrapping;
 hero=buildPilgrim();renderer=engine;resize();
}
function setUp(i){
 if(cache[i])return cache[i];
 const scene=new T.Scene(), blockers=[], updates=[], members={}, actors=[];
 scene.background=new T.Color(0xa9dcf7);scene.fog=new T.FogExp2(0xc8e1f2,.012);
 const dome=sky(scene);
 const sun=new T.DirectionalLight(0xffe8c1,2.0);sun.position.set(-9,14,-5);
 const back=new T.DirectionalLight(0xf7ecda,.5);back.position.set(4,7,5);
 scene.add(sun,back,new T.HemisphereLight(0xfff8f0,0xc7c2e6,1.75));
 const build=fn=>{const u=fn(scene,blockers);if(typeof u==='function')updates.push(u)};
 if(i===0)build(buildHome);
 if(i===1)build(buildRiver);
 if(i===2){build(buildLand);build(buildTown);build(buildShore)}
 const avatarShadow=shade(scene,0,0,.84);
 function mark(id,x,z,y=1.15){
  const item={id,x,z,y,name:roles[id]?.[0]||names[id],reach:id==='water'?1.15:id==='pier'?1.85:2.23};
  members[id]=item;return item;
 }
 function person(id,x,z,h){
  const [name,file,n,count]=roles[id], t=tex[file].clone();
  t.offset.x=n/count;t.repeat.x=1/count;t.needsUpdate=true;
  const base=i===1?.065:.02;
  const plane=new T.Mesh(new T.PlaneGeometry(h*imgs[file].width/imgs[file].height/count,h),new T.MeshBasicMaterial({map:t,side:T.DoubleSide,alphaTest:.39,alphaToCoverage:true}));
  plane.position.set(x,base+h*.5,z);scene.add(plane);const o=mark(id,x,z,base+h+.14);
  const foot=shade(scene,x,z,.86);foot.position.y=base+.033;
  Object.assign(o,{plane,h,foot,name});actors.push(o);
 }
 if(!i){
  person('joseph',1.56,.92,1.78);person('mary',-1.76,-2.18,1.68);
  const item=mark('bread',-2.7,1,1.22);item.loaf=new T.Group();scene.add(item.loaf);item.loaf.position.set(item.x,.843,item.z);
  for(let b=0;b<2;b++){
    const bread=new T.Mesh(new T.SphereGeometry(.185,28,14),new T.MeshStandardMaterial({color:b?0xce782f:0xe69c4e}));
    bread.scale.set(1.16,.38,.76);bread.position.set(.04*b,.056+.102*b,0);bread.rotation.y=b*1.19;item.loaf.add(bread);
    for(let j=-1;j<=1;j++){
      const slit=new T.Mesh(new T.SphereGeometry(.12,16,10),new T.MeshStandardMaterial({color:0xffda91}));
      slit.scale.set(.15,.13,.88);slit.position.set(j*.077,.065-j*j*.005,0);slit.rotation.y=-.34;bread.add(slit);
    }
  }
  mark('gate',0,-5,1.8)
 }else if(i===1){
  person('john',1.38,.42,1.88);person('old',-4,2.2,1.65);person('youth',4.8,2,1.74);
  mark('water',-.32,-2.45,.72);
 }else{
  person('hanna',1.5,3.98,1.67);person('simon',-1.18,-5.85,1.82);
  person('rachel',-2.16,5.9,1.64);person('youth',-5.29,-5.75,1.74);person('old',3.81,-1.98,1.63);
  mark('pier',0,-12.75,1.3);
  mark('charm',6.83,-5.17,.94);
 }
 return cache[i]={i,scene,dome,blockers,members,updates,actors,avatarShadow};
}
function free(x,z,pad=.24){
 const i=env.i;
 if(!i&&(Math.abs(x)>4.5||z< -5.7||z>7.2))return false;
 if(i===1&&(Math.abs(x)>7||z< -3||z>8.5))return false;
 if(i===2&&(Math.abs(x)>14.9||z>16||z< -14.6||(z< -7.84&&Math.abs(x)>1.28)))return false;
 if(env.blockers.some(([l,b,r,t])=>x>l-pad&&x<r+pad&&z>b-pad&&z<t+pad))return false;
 return env.actors.every(a=>(x-a.x)**2+(z-a.z)**2>.56);
}
function enter(reset=false){
 if(env)env.scene.remove(hero.root);
 env=setUp(area(state.step));env.scene.add(hero.root);
 const defaults=[[0,4.31,.03],[0,6,.01],[0,9,0]][env.i];
 let pt=!reset&&state.pos?.length===3&&state.pos.every(Number.isFinite)&&state.zone===env.i?state.pos:defaults;
 if(!free(pt[0],pt[1]))pt=defaults;
 [p.x,p.z,p.yaw]=pt;camYaw=p.yaw;camPitch=-.075;
 window.song?.setLocation(env.i);change('walk');updateGoals();save();locationName();
 $('#keys').style.opacity=1; yTime=clock;
}
function updateGoals(){
 const task=steps[state.step];$('#task').textContent=task[1];
 $('#mission small').lastChild.textContent=['길을 떠나는 날','강가의 목소리','깊은 데로'][env.i];
 if(env.i===0)env.members.bread.loaf.visible=state.step<2;
 goals.length=0;markers.replaceChildren();
 function add(id,extra=false){
  const a=env.members[id];if(!a||goals.includes(a))return;
  a.btn=document.createElement('button');a.btn.type='button';a.btn.className='marker'+(extra?' alt':'');a.btn.innerHTML='<span>'+a.name+'</span><b></b><em></em>';
  a.btn.onclick=e=>{e.stopPropagation();goTo(a)};a.primary=!extra;
  markers.appendChild(a.btn);goals.push(a);
 }
 if(state.step!==10)add(task[0]);
 else add('pier',true);
 if(env.i===2){
  if(!state.notes.includes('charm'))add('charm',true);
  if(state.step>=7&&!state.notes.includes('rachel'))add('rachel',true);
 }
 target=goals.find(a=>a.primary);current=null;act.hidden=true;
}
function delta(a){return Math.hypot(a.x-p.x,a.z-p.z)}
function facing(a){return Math.atan2(a.x-p.x,p.z-a.z)}
function focus(a){p.yaw=camYaw=facing(a);camPitch=-.11}
function goTo(a){
 if(mode!=='walk'||fading)return;
 clearInput();
 if(delta(a)<=a.reach){focus(a);interact(a);return}
 // Breadth-first search on a short-lived quarter-metre grid. Hand movement
 // interrupts immediately, using the same solid-world test as the walker.
 const q=[[p.x,p.z,null]],seen=new Set(),dirs=[[0,1],[0,-1],[1,0],[-1,0],[1,1],[-1,-1],[1,-1],[-1,1]];
 const n=.26,route=[];
 for(let j=0;j<q.length&&j<18000;j++){
  let cell=q[j], [x,z]=cell;
  if(Math.hypot(a.x-x,a.z-z)<Math.min(a.reach-.1,1.62)){
   while(cell[2]){route.push(cell);cell=cell[2]} break;
  }
  for(const [dx,dz] of dirs){
   const X=x+dx*n,Z=z+dz*n,key=Math.round(X/n)*1000+Math.round(Z/n);
   if(seen.has(key))continue;seen.add(key);
   if(!free(X,Z,.27)||(dx&&dz&&(!free(X,z)||!free(x,Z))))continue;
   q.push([X,Z,cell]);
  }
 }
 if(!route.length){tip('조금 더 가까이 다가가세요');return}
 auto={a,route};
}
function advance(next,notice){
 state.step=next;
 if(env.i!==area(next)){state.pos=null;fade(()=>enter(true));return}
 change('walk');updateGoals();save();if(notice)tip(notice);
}
function talk(role,lines,done){
 change('talk');lineList=lines.slice();onDone=done;
 const person=env.members[role];scenePartner=person;if(person)focus(person);
 sound('tap');say()
}
function portrait(id){
 const el=$('#speaker');el.style.backgroundImage='';el.replaceChildren();
 if(!roles[id])return;
 const [,file,n,count,cx,cy]=roles[id];
 // Select one painted actor from the atlas. Never reuse the dialogue panel
 // to cover up a missing field actor: both have independent render paths.
 const img=imgs[file],sub=img.width/count,w=sub*.87,h=w/.82;
 const c=document.createElement('canvas');c.width=Math.ceil(w);c.height=Math.ceil(h);
 const l=clamp(cx*sub-w/2,0,sub-w), offset=file==='traveler'?8:0;
 c.getContext('2d').drawImage(img,n*sub+l,offset,w,h,0,0,w,h);
 c.style='width:100%;height:100%;object-fit:cover;object-position:50% 0';el.appendChild(c);
}
function say(){
 const [id,words,answers,still]=lineList.shift();
 dialog.classList.toggle('picture',!!still);$('#illustration').textContent=still?' ':'';
 $('#name').textContent=roles[id]?.[0]||id;
 $('#line').textContent=words;
 speaksAsHero=id==='jesus'&&!still;
 dialog.classList.toggle('solo',!speaksAsHero);
 portrait(speaksAsHero?id:null);
 $('#next').hidden=!!answers;const choices=$('#replies');choices.replaceChildren();
 if(answers)answers.forEach(([label,branch],j)=>{
   const b=document.createElement('button');b.className='choice';b.textContent=label;
   b.onclick=e=>{e.stopPropagation();choice=j;lineList.unshift(...branch);next(true)};choices.appendChild(b)
 });
}
function next(force=false){
 if(mode!=='talk'||(!force&&$('#replies').childElementCount))return;
 sound('tap');
 if(lineList.length)say();else{const done=onDone;onDone=null;change('walk');done?.()}
}
dialog.onclick=()=>next();
function progress(){
 if(mode!=='walk'||fading)return;
 if(current)interact(current);else if(target)goTo(target)
}
act.onclick=()=>interact(current);
function interact(a){
 if(!a||mode!=='walk'||fading)return;
 if(delta(a)>a.reach+.15){goTo(a);return}
 clearInput();focus(a);sound('tap');
 if(a.id==='charm'){
  state.notes.push('charm');updateGoals();save();showReading(3);return;
 }
 if(a.id==='rachel'&&state.step>=7&&!state.notes.includes('rachel')){
  talk('rachel',[['rachel','그 빵, 혹시 나눠 주실 수 있나요? 동생이 밤새 그물을 손질하느라 아무것도 못 먹었어요.'],
   ['jesus','물론이지요. 같이 나눠 드세요.'],['rachel','이 고운 실을 받아 주세요. 그물의 찢어진 데를 기울 때 쓰는 실이에요.']],
  ()=>{state.notes.push('rachel');updateGoals();save();sound('success');tip('고운 아마실 획득 · 그물을 당기기 쉬워집니다')});return
 }
 if(a.id!==steps[state.step][0]){
  const aside={joseph:'바닷바람을 맞으면 더 출출할 게다. 빵은 챙겼니?',mary:'네가 가는 곳마다 평안이 함께하기를.',old:'사람들이 새벽부터 물가에 모였어요.',youth:'물살이 잔잔해지는 곳을 잘 보세요.',rachel:'오늘 아침엔 물고기 한 마리도 올라오지 않았다네요.',simon:'이제 배를 띄울까요?',hanna:'시몬은 저 아래, 선착장 옆에 있어요.',john:'물로 내려오십시오.'};
  if(aside[a.id])talk(a.id,[[a.id,aside[a.id]]]);else tip(steps[state.step][1]);
  return
 }
 switch(state.step){
  case 0:talk('joseph',[
   ['joseph','일찍 일어났구나. 오늘 요단강으로 간다고 했지?'],
   ['jesus','네. 강가에서 요한이 사람들에게 세례를 주고 있어요.'],
   ['joseph','길이 멀다. 탁자에 빵을 두었으니 가져가거라. 길에서 만난 사람과 나누기에도 넉넉할 게다.']
  ],()=>advance(1,'빵을 챙겨 마리아에게 인사하세요'));break;
  case 1:advance(2,'따뜻한 빵 두 덩이');sound('success');break;
  case 2:talk('mary',[
   ['mary','떠날 채비는 다 했니?'],
   ['jesus','어머니…',[
    ['걱정하지 마세요.',[['mary','네 발소리가 한동안은 그리울 거야. 그래도 기쁜 마음으로 보내 주마.']]],
    ['함께 기도해 주세요.',[['mary','그럼, 잠시 손을 잡자꾸나. 네가 만나는 이들에게 평안이 함께하기를.']]]
   ]],
   ['mary','강으로 가려면 돌문 너머로 난 길을 따라가렴.']
  ],()=>advance(3));break;
  case 3:advance(4);break;
  case 4:talk('john',[
   ['jesus','요한, 나도 당신에게 세례를 받으러 왔습니다.'],
   ['john','제가 오히려 당신께 세례를 받아야 할 텐데, 당신이 제게 오십니까?'],
   ['jesus','지금은 그렇게 해 주십시오. 우리가 이처럼 모든 의를 이루는 것이 마땅합니다.'],
   ['john','그러시면… 이쪽으로 내려오십시오.']
  ],()=>advance(5));break;
  case 5:baptism();break;
  case 6:talk('hanna',[
   ['hanna','선생님! 저도 말씀을 들으러 왔는데, 벌써 물가가 사람들로 가득해요.'],
   ['jesus','저 빈 배의 주인이 누군지 아세요?'],
   ['hanna','시몬이에요. 밤새 고기를 한 마리도 못 잡았대요. 부두에서 그물을 씻고 있을 거예요.']
  ],()=>advance(7,'선착장은 마을길 끝에 있습니다'));break;
  case 7:talk('simon',[
   ['jesus','시몬, 배를 뭍에서 조금만 떼어 주겠습니까? 저 사람들에게 들려줄 이야기가 있습니다.'],
   ['simon','그럼요. 어차피 오늘은 빈 배인걸요.'],
   ['jesus','말씀을 마치고 나면 깊은 데로 가서 그물을 내려 봅시다.'],
   ['simon','선생님, 밤새 애썼지만 아무것도 잡지 못했습니다. 그래도 말씀하시니 그물을 내리겠습니다.']
  ],()=>advance(8,'부두 끝에서 배에 오르세요'));break;
  case 8:embark();break;
  case 9:ending();break;
  case 10:embark();break;
 }
}
function ending(){
 talk('simon',[
  ['simon','주님, 제게서 떠나 주십시오. 저는 죄 많은 사람입니다.'],
  ['jesus','두려워하지 마십시오. 이제부터 당신은 사람을 낚을 것입니다.'],
  ['simon','배를 뭍에 대겠습니다. 저도 선생님을 따르겠습니다.']
 ],()=>{advance(10);finishPanel()})
}

function walk(dt){
 let f=+keys.has('w')-keys.has('s')+(+keys.has('arrowup')-keys.has('arrowdown'))-sz;
 let r=+keys.has('d')-keys.has('a')+sx;
 p.yaw+=dt*1.9*(+keys.has('arrowright')-keys.has('arrowleft'));
 let speed=keys.has('shift')?4.5:2.75;
 const oldX=p.x,oldZ=p.z;
 if(auto){
  const wp=auto.route.at(-1),angle=Math.atan2(wp[0]-p.x,p.z-wp[1]);
  const d=Math.hypot(wp[0]-p.x,p.z-wp[1]);
  p.yaw+=wrap(angle-p.yaw)*Math.min(1,dt*10);
  const limit=dt*3.55;
  if(d<=limit){p.x=wp[0];p.z=wp[1];auto.route.pop()}
  else{p.x+=Math.sin(angle)*limit;p.z-=Math.cos(angle)*limit}
  if(auto.route.length===0){const a=auto.a;auto=null;interact(a);return}
 }else{
  const step=speed*dt/Math.max(1,Math.hypot(f,r));
  const x=p.x+(Math.sin(p.yaw)*f+Math.cos(p.yaw)*r)*step,z=p.z+(-Math.cos(p.yaw)*f+Math.sin(p.yaw)*r)*step;
  if(free(x,p.z))p.x=x;
  if(free(p.x,z))p.z=z;
 }
 const dist=Math.hypot(p.x-oldX,p.z-oldZ);stride+=dist*4.55;
 jog+=(dist/Math.max(.001,dt)-jog)*Math.min(1,dt*14);window.song?.walk(jog);
 if(dist>0&&clock>saveTimer){saveTimer=clock+1.7;save()}
}
function cameraPose(dt){
 const d=Math.sin(p.yaw),c=Math.cos(p.yaw);
 let thirdView=mode==='walk'&&opts.third;
 const dock=env.i===2&&p.z< -7.1;
 const floor=dock?.068:0;
 if(thirdView){
  const wanted=camera.aspect<1?2.48:2.84;
  for(let s=.3;s<wanted;s+=.15){
   const x=p.x-s*d,z=p.z+s*c;
   if(env.blockers.some(([l,b,r,t])=>x>l-.15&&x<r+.15&&z>b-.15&&z<t+.15)||env.actors.some(o=>Math.hypot(o.x-x,o.z-z)<.55)){thirdView=false;break}
  }
 }
 third=thirdView;
 hero.root.visible=env.avatarShadow.visible=third;
 if(third){
  hero.root.position.set(p.x,floor,p.z);hero.root.rotation.y=-p.yaw;
  env.avatarShadow.position.set(p.x,floor+.045,p.z);hero.update(clock,jog,Math.min(.067,dt))
 }
 camYaw+=wrap(p.yaw-camYaw)*Math.min(1,dt*20);
 if(third)camYaw=p.yaw-clamp(wrap(p.yaw-camYaw),-.51,.51);
 const a=Math.sin(camYaw),b=Math.cos(camYaw);
 const bob=Math.min(jog*.006,.024)*Math.sin(stride);
 let pitch=camPitch;
 if(third){
  const rad=(camera.aspect<1?2.45:2.8),tilt=clamp(.18-pitch,-.06,.6);
  const dist=rad*Math.cos(tilt);
  camera.position.set(p.x-a*dist,1.23+rad*Math.sin(tilt)+bob*.29+floor,p.z+b*dist);
  pitch=-tilt+.078;
 }else{
  camera.position.set(p.x,floor+1.595+bob,p.z);
  if(mode==='talk'&&scenePartner?.plane){
   // Frame the standing figure once. The reverse line adds the traveller
   // beside the listener, whose position and scale belong to the scene.
   const distance=clamp(delta(scenePartner),.98,1.27);
   const lift=env.i===1?.05:0;
   const offset=speaksAsHero?-.15:0;
   camera.position.set(scenePartner.x-a*distance+b*offset,scenePartner.h-.19+lift,scenePartner.z+b*distance+a*offset);
   pitch=-.159
  }
 }
 camera.rotation.set(pitch,-camYaw,0,'YXZ');
}
const proj=new T.Vector3();
function guide(){
 camera.updateMatrixWorld();let best=1e4;current=null;
 const W=innerWidth,H=innerHeight;
 for(const o of goals){
  const dst=delta(o),bearing=wrap(facing(o)-p.yaw);
  proj.set(o.x,o.y+.035*Math.sin(3*clock),o.z).project(camera);
  const outside=proj.z>1||proj.z< -1||Math.abs(proj.x)>.9||Math.abs(proj.y)>.9;
  let x=(proj.x+1)*.5*W,y=(1-proj.y)*.5*H;
  if(outside){
   x=(.5+.41*Math.sin(bearing))*W;y=(.52-.29*Math.cos(bearing))*H;
   o.btn.style.setProperty('--direction',bearing+'rad')
  }
  o.btn.classList.toggle('out',outside);
  o.btn.style.left=clamp(x,57,W-57)+'px';o.btn.style.top=clamp(y,90,H-58)+'px';
  o.btn.hidden=!o.primary&&(outside||dst>10||!!auto);
  o.btn.querySelector('em').textContent=dst>o.reach?Math.ceil(dst)+' m':'';
  if(dst<o.reach&&(!outside||Math.abs(bearing)<1.62)&&dst<best){best=dst;current=o}
 }
 if(!current&&!target)for(const actor of env.actors){
  const dist=delta(actor);if(dist<2&&dist<best&&Math.abs(wrap(facing(actor)-p.yaw))<.81){best=dist;current=actor}
 }
 act.hidden=!current||!!auto;
 if(current)act.querySelector('span').textContent=current.plane?current.name+' · 대화':current.name;
 $('#keys').style.opacity=clock-yTime<9&&!current&&!auto?'1':'0';
}
function drawMap(c,big=false){
 const g=c.getContext('2d'),w=c.width,h=c.height;iMap();
 function iMap(){
  const s=big?Math.min(w,h)/(env.i===2?39:21):w/(env.i===2?27:18);
  const cx=big?0:p.x,cz=big?(env.i===0?0:1):p.z;
  const X=x=>(x-cx)*s+w/2,Y=z=>(z-cz)*s+h/2;
  g.fillStyle='#acb887';g.fillRect(0,0,w,h);
  g.fillStyle='#efd5a4';g.fillRect(X(-3.3),Y(-9),6.6*s,35*s);
  if(env.i){
   g.fillStyle='#3895ae';g.fillRect(0,0,w,Y(env.i===2?-8:0));
   g.fillStyle='#a3dce0';g.fillRect(0,Y(env.i===2?-8.25:-.25),w,s*.25)
  }
  if(env.i===2){g.fillStyle='#b5794f';g.fillRect(X(-1.48),Y(-15),s*2.96,s*7.35)}
  g.fillStyle='#a27554';g.strokeStyle='#ffedc7';g.lineWidth=1.6;
  for(const [x,z,r,t] of env.blockers){g.fillRect(X(x),Y(z),(r-x)*s,(t-z)*s);g.strokeRect(X(x),Y(z),(r-x)*s,(t-z)*s)}
  for(const a of env.actors){g.fillStyle='#fff8da';g.beginPath();g.arc(X(a.x),Y(a.z),big?6:4,0,tau);g.fill()}
  for(const a of goals){
   g.save();g.translate(X(a.x),Y(a.z));g.fillStyle=a.primary?'#f6b023':'#176585';g.strokeStyle='#fffae7';g.lineWidth=3;
   g.rotate(.785);g.fillRect(-8,-8,16,16);g.strokeRect(-8,-8,16,16);g.restore();
   if(big){g.font='25px Lake';g.fillStyle='#092c3b';g.strokeStyle='#ffefd9';g.lineWidth=4;g.strokeText(a.name,X(a.x)+14,Y(a.z));g.fillText(a.name,X(a.x)+14,Y(a.z))}
  }
  g.save();g.translate(X(p.x),Y(p.z));g.rotate(p.yaw);g.beginPath();g.moveTo(0,-18);g.lineTo(12,12);g.lineTo(0,7);g.lineTo(-12,12);g.closePath();g.strokeStyle='white';g.lineWidth=3;g.fillStyle='#153b67';g.fill();g.stroke();g.restore()
 }
}
function tick(now){
 if(!started)return;
 rafId=requestAnimationFrame(tick);
 if(document.hidden||!veil.hidden||!menu.hidden)return;
 const dt=clamp((now-prev)/1000,.001,.34);prev=now;clock+=dt;
 if(mode==='walk'&&!fading){
   // Substeps guard thin walls and keep assisted walking usable at low framerates.
   let remaining=dt;
   while(remaining>0&&mode==='walk'&&!fading){const h=Math.min(remaining,.047);walk(h);remaining-=h}
 }
 const zoom=mode==='talk'&&scenePartner?.plane&&!effectLoop?1.23:1;
 if(camera.zoom!==zoom){camera.zoom=zoom;camera.updateProjectionMatrix()}
 if(!effectLoop)cameraPose(dt);else effectLoop(dt);
 env.dome.position.copy(camera.position);
 for(const update of env.updates)update(clock);
 for(const a of env.actors){
  a.plane.rotation.y=Math.atan2(camera.position.x-a.x,camera.position.z-a.z);
  a.plane.visible=Math.hypot(camera.position.x-a.x,camera.position.z-a.z)>.28;
 }
 if(mode==='walk'){guide();drawMap(map)}
 renderer.render(env.scene,camera)
}
function openPanel(title,content){
 clearInput();beforeModal=document.activeElement;veil.hidden=false;
 panel.innerHTML='<button type="button" class="close" aria-label="닫기">×</button><h2 id="panelTitle">'+title+'</h2>'+content;
 panel.scrollTop=0;$('#panel .close').onclick=closePanel;$('#panel .close').focus({preventScroll:true});sound('book')
}
function closePanel(){veil.hidden=true;panel.replaceChildren();if(beforeModal?.isConnected)beforeModal.focus({preventScroll:true})}
function button(label,fn,cls='quiet'){
 const b=document.createElement('button');b.className=cls;b.textContent=label;b.onclick=fn;panel.append(b);return b;
}
function askRestart(){
 openPanel('처음부터 걸을까요?','<p>이 데모에서 저장한 여정과 기록을 지우고 나사렛에서 다시 시작합니다. 예전 공개판의 저장 내용은 유지됩니다.</p>');
 button('새 여정 시작',()=>{closePanel();begin(true)},'illuminated');button('돌아가기',closePanel)
}
function settings(){
 openPanel('여정 설정','<p>WASD로 걷고 화면을 드래그해 둘러보세요. 금빛 표식을 누르면 그곳까지 자동으로 걷습니다. E로 행동하고 V로 시점을 바꿉니다.</p>');
 const toggle=(key,on,off,fn)=>{
  const b=button(opts[key]?on:off,()=>{opts[key]=!opts[key];b.textContent=opts[key]?on:off;put(PREF,opts);fn?.()});
 };
 toggle('muted','소리 켜기','소리 끄기',dimSound);toggle('third','시점 · 인물 뒤에서','시점 · 주인공의 눈으로');toggle('full','그래픽 · 선명하게','그래픽 · 가볍게',resize);
 if(menu.hidden){
  button('저장하고 시작 화면으로',()=>{save();closePanel();change('home');menu.hidden=false;refreshTitle();window.song?.mute(true);started=false;cancelAnimationFrame(rafId)})
 }
 panel.insertAdjacentHTML('beforeend','<p class="note">누가복음 2·3·5장과 마태복음 3장을 바탕으로 구성했습니다. 가족과의 작별, 마을 사람들, 대화와 일부 동선은 이야기로 각색했습니다.</p><a class="note" href="./classic.html">이전 여정 열기</a>')
}
function notebook(){
 openPanel('여정의 말씀','<p>'+places[env.i]+'　·　'+steps[state.step][1]+'</p>');
 for(let i=0;i<books.length;i++)if(i===0||i===1&&state.step>=6||i===2&&state.step>=8||i===3&&(state.step>=9||state.notes.includes('charm')))addReading(i);
 panel.insertAdjacentHTML('beforeend','<p class="note">본문을 바탕으로 짧게 풀어 쓴 말씀입니다.</p>');
 if(env.i===2)panel.insertAdjacentHTML('beforeend','<p>호숫가 기록 '+state.notes.length+' / 2　'+(state.notes.includes('rachel')?'아마실 보유':'')+'</p>')
}
function addReading(n){let [name,verse,body]=books[n];panel.insertAdjacentHTML('beforeend','<div class="entry"><b>'+verse+'　·　'+name+'</b><p>'+body+'</p></div>')}
function showReading(n){openPanel('호숫가에 남은 기록','');addReading(n)}
function bigMap(){
 openPanel(places[env.i],'<canvas width="840" height="654"></canvas><p>금빛 표식은 다음 목적지, 파란 표식은 주변 이야기입니다.</p>');
 drawMap($('#panel canvas'),true);
 if(target)button('목적지로 걷기',()=>{closePanel();goTo(target)},'illuminated');
 for(const goal of goals)if(!goal.primary){
  button('주변 이야기　·　'+goal.name,()=>{closePanel();goTo(goal)})
 }
}
function finishPanel(){
 sound('miracle');openPanel('깊은 데로 · 여정 완료','<p>나사렛에서 갈릴리까지의 길을 마쳤습니다.</p>');addReading(3);
 button('호숫가 둘러보기',closePanel,'illuminated');button('다시 배에 오르기',()=>{closePanel();embark()});button('처음부터',askRestart)
}
$('#settingsBtn').onclick=$('#titleOptions').onclick=settings;
$('#map').onclick=bigMap;$('#journalBtn').onclick=notebook;veil.onclick=e=>{if(e.target===veil)closePanel()};
function switchView(){
 opts.third=!opts.third;put(PREF,opts);sound('tap');camPitch=-.086;
 tip(opts.third?'인물 뒤에서 보기':'주인공의 눈으로 보기')
}
$('#viewBtn').onclick=switchView;
let rafId=0;
async function begin(reset){
 if($('#load').hidden===false)return;
 $('#load').hidden=false;$('#load').textContent='여정 준비 중…';
 try{
  window.song?.start();dimSound();
  await init();
  const saved=get(SAVE);
  state=reset||!valid(saved)?{step:0,notes:[],pos:null}:saved;
  enter();menu.hidden=true;
  if(!started){started=true;prev=performance.now();rafId=requestAnimationFrame(tick)}
  if(state.step===10)finishPanel()
 }catch(e){
  console.error(e);menu.hidden=false;
  openPanel('여정을 시작하지 못했습니다','<p>브라우저의 3D 그래픽과 네트워크 연결을 확인한 뒤 다시 시도해 주세요.</p>');
  button('다시 시도',()=>{closePanel();begin(reset)})
 }finally{$('#load').hidden=true}
}
$('#begin').onclick=()=>begin(false);$('#new').onclick=askRestart;refreshTitle();
for(let j=0;j<26;j++){
 const mote=document.createElement('i');mote.style.cssText='left:'+Math.random()*92+'%;top:'+Math.random()*96+'%;animation-duration:'+(8+Math.random()*11)+'s;animation-delay:-'+Math.random()*12+'s';
 $('.breeze').append(mote)
}
window.addEventListener('pagehide',()=>{if(mode==='walk')save()});
document.addEventListener('visibilitychange',()=>{clearInput();dimSound();if(document.hidden&&mode==='walk')save()});
window.addEventListener('blur',clearInput);
window.addEventListener('keyup',e=>keys.delete(e.key.toLowerCase()));
window.addEventListener('keydown',e=>{
 if(e.ctrlKey||e.altKey||e.metaKey)return;
 const k=e.key.toLowerCase();if(k==='tab')return;
 if(!veil.hidden){if(k==='escape')closePanel();return}
 if(!menu.hidden){if(k==='enter'&&e.target===document.body)begin(false);return}
 if(fading)return;
 if([' ','enter','e','arrowup','arrowdown','arrowleft','arrowright'].includes(k))e.preventDefault();
 if(e.repeat)return;
 if(mode==='talk'){
  if(k==='1'||k==='2')$('#replies').children[+k-1]?.click();
  else if(['e','enter',' '].includes(k)){if($('#replies').children.length)$('#replies button').click();else next()}
  return
 }
 if(mode==='game'&&['e',' ','enter'].includes(k)){$('#pull').click();return}
 if(mode!=='walk')return;
 if(['w','a','s','d','arrowleft','arrowright','arrowup','arrowdown','shift'].includes(k)){keys.add(k);auto=null}
 else if([' ','e','enter'].includes(k))progress();
 else if(k==='escape')settings();else if(k==='m')bigMap();else if(k==='j')notebook();else if(k==='v')switchView()
});
world.addEventListener('pointerdown',e=>{
 if(mode!=='walk'||look||fading)return;
 look={id:e.pointerId,x:e.clientX,y:e.clientY,travel:0};world.setPointerCapture(e.pointerId)
});
world.addEventListener('pointermove',e=>{
 if(look?.id!==e.pointerId)return;
 const dx=e.clientX-look.x,dy=e.clientY-look.y;look.x=e.clientX;look.y=e.clientY;look.travel+=Math.hypot(dx,dy);
 if(look.travel>4){auto=null;p.yaw-=dx*3.45/Math.max(innerWidth,600);camPitch=clamp(camPitch+dy*2.16/innerHeight,-.78,.58)}
});
world.addEventListener('pointerup',e=>{
 if(look?.id!==e.pointerId)return;
 if(look.travel<8){
  const ray=new T.Raycaster();ray.setFromCamera(new T.Vector2(e.clientX*2/innerWidth-1,1-e.clientY*2/innerHeight),camera);
  const targets=env.actors.map(o=>o.plane);
  const hit=ray.intersectObjects(targets,false)[0];
  if(hit)goTo(env.actors.find(o=>o.plane===hit.object));
 }
 look=null
});
world.addEventListener('pointercancel',()=>look=null);
const stick=$('#stick');
function axis(e){
 if(thumb!==e.pointerId)return;
 const b=stick.getBoundingClientRect(),x=e.clientX-b.left-b.width/2,y=e.clientY-b.top-b.height/2,k=Math.max(Math.hypot(x,y),b.width*.31);
 sx=x/k;sz=y/k;$('#stick i').style.transform='translate('+sx*31+'px,'+sz*31+'px)'
}
stick.onpointerdown=e=>{thumb=e.pointerId;stick.setPointerCapture(thumb);auto=null;axis(e)};stick.onpointermove=axis;
stick.onlostpointercapture=e=>{if(thumb===e.pointerId){thumb=null;sx=sz=0;$('#stick i').style.transform=''}};

function baptism(){
 fade(()=>{
  const descent=makeDescent(env.scene,p);camYaw=p.yaw=0;
  let t=0,said=false; sound('splash');$('#cinema').hidden=false;
  const finish=()=>{if(said)return;said=true;
   $('#cinema').hidden=true;sound('miracle');
   talk('john',[['하늘에서 들린 음성','너는 내 사랑하는 아들이다. 내가 너를 기뻐한다.']],
   ()=>{effectLoop=null;descent.dispose();advance(6)})
  };
  effectLoop=dt=>{
   t+=dt;hero.root.visible=env.avatarShadow.visible=false;
   const dip=Math.sin(Math.PI*clamp((t-.18)/2.12,0,1));
   camera.position.set(p.x,1.51-dip*1.32,p.z+.75);
   camera.rotation.set(.17-.44*dip,0,0,'YXZ');
   $('#cinema').style.opacity=dip*.9;
   descent.draw(t);if(t>3.68)finish()
  }
 })
}
function embark(){
 const replay=state.step===10;
 fade(()=>{
  const voyage=makeVoyage(env.scene);let t=0,castAt=Infinity,pulls=0,success=false;
  const h=$('#actionText'),b=$('#pull'),small=$('#beat'),meter=$('#meter');
  const aided=state.notes.includes('rachel');let cursor=0,center=.5,margin=aided?.25:.18,stumbles=0;
  window.song?.setLocation(3);sound('splash');hero.root.visible=env.avatarShadow.visible=false;
  function label(text,key,stage){
   change('game');h.textContent=text;b.textContent=key;small.textContent=stage;b.hidden=!key;meter.hidden=true
  }
  function tug(){
   label('빛이 금빛 구간에 닿을 때 당겨 보세요','그물 당기기','깊은 데로　·　'+pulls+' / 3');
   center=[.5,.72,.31][pulls];meter.hidden=false;
   meter.innerHTML='<i></i><b></b>';const zone=meter.querySelector('i');
   zone.style.left=(center-margin)*100+'%';zone.style.width=margin*200+'%'
  }
  function landed(){
   if(success)return;success=true;sound('miracle');
   label('그물이 가득 찼습니다','','갈릴리 호수');
   setTimeout(()=>{
    talk('simon',[
     ['simon','그물이 찢어질 것 같습니다! 저쪽 배에도 손짓해서 도와 달라고 하겠습니다!',null,true],
     ['jesus','배를 나란히 대고 함께 끌어올립시다.',null,true]
    ],()=>{
     effectLoop=null;voyage.dispose();
     state.step=replay?10:9;state.pos=[.12,-3.78,-.53];state.zone=2;
     fade(()=>enter())
    })
   },900)
  }
  b.onclick=()=>{
   if(mode!=='game'||b.hidden)return;
   if(!Number.isFinite(castAt)){
    castAt=t;sound('cast');label('그물이 물에 가라앉습니다','','갈릴리 호수')
   }else if(Math.abs(cursor-center)<=margin){
    sound('splash');pulls++;stumbles=0;
    if(pulls>=3)landed();else{sound('success');tug()}
   }else{
    stumbles++;h.textContent='팽팽해지는 순간을 기다려 보세요';sound('tap');
    if(stumbles>=2){margin=Math.min(.28,margin+.055);tug()}
   }
  };
  label('배를 띄워 깊은 데로 갑니다','','갈릴리 호수');
  let arrived=false,inWater=false;
  effectLoop=dt=>{
   t+=dt;const age=t-castAt;
   voyage.draw(camera,t,age,pulls);
   if(!arrived&&t>4.3){arrived=true;label('물결이 잦아들었습니다','그물 던지기','갈릴리 호수')}
   if(!inWater&&age>1.06){sound('splash');inWater=true;tug()}
   if(inWater&&!success){
    cursor=.5+.465*Math.sin(age*2.03);meter.querySelector('b').style.left=(cursor*100)+'%'
   }
  }
 })
}
})();
