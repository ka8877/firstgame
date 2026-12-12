/* Galilee landing. World-space metres, Y up. All cloth, plank and net maps
 * are drawn locally. No loaders or requests are needed for this scene. */
(function(global) {
  'use strict';
  let yard;
  global.buildShore = function buildShore(scene,colliders) {
    if(!yard) yard=makeYard();
    return yard.build(scene,colliders);
  };
  global.createSkiff = function createSkiff() {
    if(!yard) yard=makeYard();
    return yard.skiff();
  };
  function makeYard() {
  let scene,colliders;
  const T = THREE, PI = Math.PI, TAU = PI*2, {sin, cos, abs, pow} = Math;
  const V = (x,y,z) => new T.Vector3(x,y,z);
  let seed = 822071;
  function rand() {
    seed = (Math.imul(seed,1664525)+1013904223)>>>0;
    return seed/4294967296;
  }
  const jitter = a => a*(2*rand()-1);
  const pick = a => a[Math.floor(rand()*a.length)];
  const oak = [0xc87940,0xd79458,0xecac6c,0xcb8650,0xd28c55,0xdd9352];
  const boards = [0xdca673,0xd8a479,0xe6b580,0xe2b18b,0xc69267,0xedc18c];
  const cedar=0xad562e, ash=0xe2ac72, pitch=0x603033, brass=0xffc267, rope=0xe2aa68;
  const flax=0xfff2d0, marine=0x10506c, lagoon=0x189a9c, foam=0xa4e3d6, madder=0xc94f3c;
  const colors = new Map();
  function paint(hex,light=1) {
    if (!colors.has(hex)) colors.set(hex,new T.Color(hex));
    const c=colors.get(hex);
    return [c.r*light,c.g*light,c.b*light];
  }
  function canvas(w,h,draw,repeat=true) {
    const cnv=document.createElement('canvas');
    cnv.width=w; cnv.height=h;
    draw(cnv.getContext('2d'),w,h);
    const t=new T.CanvasTexture(cnv);
    t.colorSpace=T.SRGBColorSpace;
    if (repeat) t.wrapS=t.wrapT=T.RepeatWrapping;
    t.anisotropy=4;
    return t;
  }
  function stroke(g,color,w,pts) {
    g.beginPath();
    pts.forEach(([x,y],i)=>i ? g.lineTo(x,y) : g.moveTo(x,y));
    g.lineWidth=w; g.strokeStyle=color; g.stroke();
  }
  const timber=canvas(1024,256,(g,w,h)=>{
    g.fillStyle='#f8f2e7'; g.fillRect(0,0,w,h);
    const knots=[[187,68,55,14],[736,179,72,18]];
    for (let j=0;j<172;j++) {
      const y=rand()*h, phase=jitter(7);
      const path=[];
      for(let i=0;i<=128;i++) {
        const x=i*8;
        let v=y+3*sin(phase+TAU*i/128)+1.8*sin(TAU*i/32+phase);
        for(const [u,t,a,b] of knots) {
          v+=(v-t)*1.7*Math.exp(-((x-u)**2/(a*a)+(v-t)**2/(b*b*3)));
        }
        path.push([x,v]);
      }
      stroke(g,j%3?'rgba(119,61,31,.15)':'rgba(255,255,247,.58)',.5+rand()*3.7,path);
    }
    for(const [u,t,a,b] of knots) for(let i=1;i<7;i++) {
      g.beginPath(); g.ellipse(u,t,a*i/7,b*i/7,.018,0,TAU);
      g.strokeStyle=i%2?'rgba(112,53,26,.34)':'rgba(255,244,213,.5)';
      g.lineWidth=1.7; g.stroke();
    }
    for (let i=0;i<260;i++) {
      const x=rand()*w,y=rand()*h;
      g.fillStyle=i%2?'rgba(255,250,240,.65)':'rgba(91,53,41,.13)';
      g.fillRect(x,y,2+rand()*78,rand()*1.7+.3);
    }
  });
  const weave=canvas(256,256,(g,w,h)=>{
    g.fillStyle='#fff8ec';g.fillRect(0,0,w,h);
    for(let k=0;k<128;k++) {
      g.fillStyle='rgba(126,85,53,'+(.03+rand()*.12)+')';
      g.fillRect(k*2,0,1,h); g.fillRect(0,k*2,w,1);
    }
    for(let k=0;k<80;k++) {
      g.fillStyle='rgba(255,255,248,.47)';
      g.fillRect(rand()*256,rand()*256,3+rand()*25,1);
    }
  });
  const netMap=canvas(128,128,(g)=>{
    for(const [c,w] of [['#754121',11],['#d99854',8],['#ffeeaa',3]]) {
      stroke(g,c,w,[[-3,-3],[131,131]]);
      stroke(g,c,w,[[-3,131],[131,-3]]);
    }
    g.fillStyle='#ad682d'; g.fillRect(56,58,16,12);
    g.fillStyle='#ffdc85'; g.fillRect(57,60,14,4);
  });
  const braid=canvas(128,128,(g)=>{
    g.fillStyle='#fff2d7';g.fillRect(0,0,128,128);
    for(let i=-4;i<6;i++) {
      const x=i*32;
      stroke(g,'#bf8549',8,[[x,0],[x+64,128]]);
      stroke(g,'#ffeabb',4,[[x+6,0],[x+70,128]]);
    }
  });
  const willow=canvas(256,256,(g)=>{
    g.fillStyle='#ab683b';g.fillRect(0,0,256,256);
    for(let i=0;i<8;i++) {
      g.fillStyle='#ffdda3';g.fillRect(i*32+5,0,7,256);
      for(let j=0;j<16;j++) {
        const x=i*32+(j%2?12:-4), y=j*16;
        for(const dx of [-256,0]) {
          g.fillStyle='#edbb7c';g.fillRect(x+dx,y,34,13);
          g.fillStyle='#ffedb1';g.fillRect(x+dx,y,34,4);
          g.fillStyle='#ba8053';g.fillRect(x+dx,y+11,34,2);
        }
      }
    }
  });
  const sailMap=canvas(768,768,(g,w,h)=>{
    const gradient=g.createLinearGradient(0,0,0,h);
    gradient.addColorStop(0,'#fff7d9'); gradient.addColorStop(.63,'#fff3d2'); gradient.addColorStop(1,'#dcb681');
    g.fillStyle=gradient; g.fillRect(0,0,w,h);
    for(let i=0;i<8;i++) {
      const x=i*96;
      const seam=g.createLinearGradient(x,0,x+96,0);
      seam.addColorStop(0,'rgba(117,61,12,.23)'); seam.addColorStop(.07,'rgba(76,52,22,.07)');
      seam.addColorStop(.48,'rgba(255,255,255,.22)'); seam.addColorStop(1,'rgba(255,255,255,.05)');
      g.fillStyle=seam; g.fillRect(x,0,96,h);
      stroke(g,'rgba(132,74,29,.24)',2,[[x+4,0],[x+4,h]]);
    }
    g.fillStyle='#1f8086'; g.fillRect(0,636,w,78);
    for(const y of [20,613,728]) {
      g.fillStyle='#19677b';g.fillRect(0,y,w,10);
      g.fillStyle='#de9a47';g.fillRect(0,y+12,w,5);
    }
    for(let x=0;x<w;x+=64) {
      stroke(g,'#f8ce75',5,[[x,675],[x+32,647],[x+64,675],[x+32,703],[x,675]]);
      stroke(g,'#fff1c6',8,[[x+22,675],[x+32,665],[x+42,675],[x+32,685],[x+22,675]]);
    }
    // A hand-painted sign of a rising sun between two olive boughs.
    g.save();g.translate(384,337);
    for(const side of [-1,1]) {
      g.save(); g.scale(side,1);
      g.strokeStyle='#236875'; g.lineWidth=6;
      g.beginPath();g.moveTo(-16,202);g.quadraticCurveTo(222,129,170,-117);g.stroke();
      for(let i=0;i<7;i++) {
        const t=.17+i*.126, a=1-t;
        const x=-16*a*a+444*t*a+170*t*t,y=202*a*a+258*t*a-117*t*t;
        for(const s of [-1,1]) {
          g.save();g.translate(x,y);g.rotate(Math.atan2((238*a-52*t),(73*a+246*t))+.62*s);
          g.fillStyle=s===1?'#267b79':'#125669';
          g.beginPath();g.moveTo(0,0);g.quadraticCurveTo(-18,-27,0,-52);
          g.quadraticCurveTo(18,-23,0,0);g.fill();g.restore();
        }
      }
      g.restore();
    }
    g.fillStyle='#d98435';g.beginPath();g.arc(0,-20,65,Math.PI,TAU);g.fill();
    for(let i=-4;i<=4;i++) {
      const a=i*.34;
      stroke(g,'#d98435',8,[[81*sin(a),-20-81*cos(a)],[(i%2?98:126)*sin(a),-20-(i%2?98:126)*cos(a)]]);
    }
    for(let i=0;i<3;i++) {
      const s=110-17*i;
      g.beginPath();g.moveTo(-s,i*28);
      g.bezierCurveTo(-s*.33,i*28+34,s*.33,i*28-34,s,i*28);
      g.lineWidth=12-i*2;g.strokeStyle='#20818a';g.stroke();
    }
    g.restore();
    for(let j=0;j<7200;j++) {
      g.fillStyle=j%2?'rgba(101,78,34,.09)':'rgba(255,255,246,.25)';
      g.fillRect(rand()*768,rand()*768,1,1+rand()*12);
    }
  },false);
  const textures={wood:timber, linen:weave, reed:willow, cord:braid, net:netMap, sail:sailMap, solid:null};
  const materials={};
  for(const [type,map] of Object.entries(textures)) {
    materials[type]=new T.MeshLambertMaterial({map,side:T.DoubleSide,vertexColors:true,alphaTest:type==='net'?.33:0});
  }
  const shadeMap=canvas(128,128,(g)=>{
    const gradient=g.createRadialGradient(64,64,0,64,64,64);
    gradient.addColorStop(0,'rgba(32,16,32,.63)');
    gradient.addColorStop(.48,'rgba(39,20,43,.46)');
    gradient.addColorStop(.78,'rgba(41,21,45,.19)');
    gradient.addColorStop(1,'rgba(42,20,52,0)');
    g.fillStyle=gradient;g.fillRect(0,0,128,128);
  },false);
  materials.shade=new T.MeshBasicMaterial({map:shadeMap,transparent:true,depthWrite:false,side:T.DoubleSide,
    polygonOffset:true,polygonOffsetFactor:-1,polygonOffsetUnits:-2});
  function shade(x,y,z,w,d) {
    face('shade',V(x-w,y,z-d),V(x+w,y,z-d),V(x+w,y,z+d),V(x-w,y,z+d),0xffffff);
  }
  // Batch stationary decorations into one draw per material on each assembly.
  let batches;
  function begin() { batches={}; }
  function emit(type,a,b,c,ca,cb,cc,ua,ub,uc) {
    const batch=batches[type]||(batches[type]={p:[],c:[],t:[]});
    batch.p.push(a.x,a.y,a.z,b.x,b.y,b.z,c.x,c.y,c.z);
    batch.c.push(...ca,...cb,...cc);batch.t.push(...ua,...ub,...uc);
  }
  function face(type,a,b,c,d,color,light=1,u0=0,u1=1,v0=0,v1=1) {
    const tone=paint(color,light);
    emit(type,a,b,d,tone,tone,tone,[u0,v0],[u1,v0],[u0,v1]);
    emit(type,b,c,d,tone,tone,tone,[u1,v0],[u1,v1],[u0,v1]);
  }
  function grid(type,n,m,point,color,u=1,v=1,tone=()=>1) {
    const table=[];
    for(let j=0;j<=m;j++) for(let i=0;i<=n;i++) {
      const x=i/n,y=j/m;
      table.push({p:point(x,y),c:paint(color,tone(x,y)),t:[x*u,y*v]});
    }
    const tri=(a,b,c)=>emit(type,a.p,b.p,c.p,a.c,b.c,c.c,a.t,b.t,c.t);
    for(let j=0;j<m;j++) for(let i=0;i<n;i++) {
      const k=i+j*(n+1), a=table[k], b=table[k+1], c=table[k+n+2], d=table[k+n+1];
      tri(a,b,d); tri(b,c,d);
    }
  }
  function finish(name,x=0,y=0,z=0,yaw=0) {
    const group=new T.Group();group.name=name;
    for(const [type,data] of Object.entries(batches)) {
      const geom=new T.BufferGeometry();
      geom.setAttribute('position',new T.Float32BufferAttribute(data.p,3));
      geom.setAttribute('uv',new T.Float32BufferAttribute(data.t,2));
      geom.setAttribute('color',new T.Float32BufferAttribute(data.c,3));
      geom.computeVertexNormals();geom.computeBoundingSphere();
      const piece=new T.Mesh(geom,materials[type]);
      piece.name=name+' / '+type;piece.castShadow=type!=='net'&&type!=='shade';piece.receiveShadow=type!=='shade';
      group.add(piece);
    }
    group.position.set(x,y,z);group.rotation.y=yaw;if(scene)scene.add(group);
    batches=null;
    return group;
  }
  const ref=(axis)=>abs(axis.y)>.98?V(1,0,0):V(0,1,0);
  const move=(p,x,y,z)=>V(p.x+x,p.y+y,p.z+z);
  const along=(p,dir,s)=>p.clone().addScaledVector(dir,s);
  function beam(a,b,width,height,color,type='wood',bevel=.12) {
    const axis=b.clone().sub(a).normalize(), side=axis.clone().cross(ref(axis)).normalize(), up=side.clone().cross(axis);
    const h=height*.5,w=width*.5,d=Math.min(w,h)*bevel;
    const profile=bevel>0?[[-w+d,h],[w-d,h],[w,h-d],[w,-h+d],[w-d,-h],[-w+d,-h],[-w,-h+d],[-w,h-d]]:
      [[-w,h],[w,h],[w,-h],[-w,-h]];
    const end=p=>profile.map(([u,v])=>along(along(p,up,v),side,u));
    const A=end(a), B=end(b), n=A.length, offset=rand();
    for(let i=0;i<n;i++) {
      const j=(i+1)%n;
      const shade=n===8?[1,1.18,.87,.66,.59,.68,.87,1.14][i]:[1,.86,.58,.86][i];
      face(type,A[i],B[i],B[j],A[j],color,shade,offset,offset+1,.08,.93);
    }
    for(const ring of [A,B]) for(let j=1;j<n-1;j++) {
      const c=paint(color,.68);
      emit(type,ring[0],ring[j],ring[j+1],c,c,c,[0,0],[.45,1],[1,.65]);
    }
  }
  function box(x,y,z,l,h,w,color,type='wood',bevel=.14) {
    beam(V(x-l/2,y,z),V(x+l/2,y,z),w,h,color,type,bevel);
  }
  function tube(pts,r,color,type='cord',sides=5,closed=false) {
    let previous=null, tangent=null, normal=null;
    const count=pts.length, loops=closed?count+1:count;
    let u=0;
    for(let i=0;i<loops;i++) {
      const p=pts[i%count];
      const prior=closed?pts[(i+count-1)%count]:pts[Math.max(0,i-1)];
      const following=closed?pts[(i+1)%count]:pts[Math.min(count-1,i+1)];
      const f=following.clone().sub(prior).normalize();
      normal=f.clone().cross(tangent||ref(f)).normalize();
      tangent=normal.clone().cross(f).normalize();
      const ring=[];
      for(let j=0;j<sides;j++) {
        const angle=j*TAU/sides;
        ring.push(along(along(p,normal,r*cos(angle)),tangent,r*sin(angle)));
      }
      if(previous) {
        const end=u+p.distanceTo(prior)/(r*8);
        for(let j=0;j<sides;j++) {
          const k=(j+1)%sides;
          face(type,previous[j],ring[j],ring[k],previous[k],color,1,u,end,j/sides,(j+1)/sides);
        }
        u=end;
      }
      previous=ring;
    }
  }
  function rod(a,b,r,color,type='wood',n=9) {
    const f=b.clone().sub(a).normalize(),u=f.clone().cross(ref(f)).normalize(),v=u.clone().cross(f);
    const ring=p=>Array.from({length:n},(_,i)=>along(along(p,u,r*cos(TAU*i/n)),v,r*sin(TAU*i/n)));
    const A=ring(a),B=ring(b),base=paint(color,.73),top=paint(color,1.13);
    for(let i=0;i<n;i++) {
      const j=(i+1)%n;
      face(type,A[i],B[i],B[j],A[j],color,1,0,1,i/n,(i+1)/n);
      emit(type,a,A[j],A[i],base,base,base,[.5,.5],[.8,1],[.2,.2]);
      emit(type,b,B[i],B[j],top,top,top,[.5,.5],[.8,1],[.2,.2]);
    }
  }
  const ring=(x,y,z,r,t,c,n=17,type='cord')=>tube(Array.from({length:n},(_,i)=>V(x+r*cos(TAU*i/n),y,z+r*sin(TAU*i/n))),t,c,type,5,true);
  function bind(x,y,z,r,n=3) {
    for(let i=0;i<n;i++) ring(x,y+.023*i,z,r+.005,.013,i===0?0xbb7642:rope,12);
  }
  function loop(x,y,z,r=.22) {
    const pts=[];
    for(let i=0;i<=63;i++) {
      const t=i/63,a=t*TAU*4.5;
      pts.push(V(x+cos(a)*r*(.31+.7*t),y+.022+.013*sin(a*.25),z+r*sin(a)*(.34+.5*t)));
    }
    pts.push(V(x-r*.74,y+.015,z+r)); tube(pts,.018,rope);
  }
  function sag(a,b,drop,r=.014,c=rope,n=10) {
    const f=t=>move(a.clone().lerp(b,t),0,-4*drop*t*(1-t),0);
    tube(Array.from({length:n+1},(_,i)=>f(i/n)),r,c);
    return f;
  }
  function lathe(x,y,z,profile,color,type='solid',n=14,repeats=1) {
    for(let k=1;k<profile.length;k++) {
      const [a,r,light]=profile[k-1], [b,s]=profile[k];
      const vertex=(i,h,rad)=>V(x+rad*cos(TAU*i/n),y+h,z+rad*sin(TAU*i/n));
      for(let i=0;i<n;i++) {
        face(type,vertex(i,a,r),vertex(i+1,a,r),vertex(i+1,b,s),vertex(i,b,s),color,light||1,
          repeats*i/n,repeats*(i+1)/n,a*4,b*4);
      }
    }
  }
  function jar(x,y,z,h=.5,c=0xc76e4d) {
    const radii=[[0,.17,.65],[.14,.24,.80],[.55,.31],[.76,.265],[.87,.124,.77],[.96,.124],[.96,.16],
      [1,.16],[1,.102,.42],[.83,.081,.18],[.83,.001]];
    lathe(x,y,z,radii.map(([u,v,l])=>[u*h,v*h,l]),c);
    ring(x,y+.64*h,z,.298*h,h*.019,0xf2ae71,14,'solid');
    ring(x,y+.69*h,z,.286*h,h*.014,marine,14,'solid');
    for(const s of [-1,1]) {
      const path=Array.from({length:12},(_,j)=>{
        const a=j*PI/11;
        return V(x+s*(.145+.193*sin(a)+.044*(1-cos(a)))*h,y+h*(.759+.164*cos(a)),z);
      });
      tube(path,.03*h,c,'solid');
    }
  }
  function crate(x,y,z,w=.82,h=.62,d=.65) {
    const strip=h/4;
    for(let i=0;i<4;i++) for(const side of [-1,1]) {
      box(x,y+(i+.5)*strip,z+side*(d/2-.025),w,strip*.95,.046,pick(oak),'wood',0);
      beam(V(x+side*(w/2-.025),y+(i+.5)*strip,z-d/2),V(x+side*(w/2-.025),y+(i+.5)*strip,z+d/2),.045,strip*.95,pick(oak),'wood',0);
    }
    box(x,y+.039,z,w-.06,.07,d-.04,pitch,'wood',0);
    for(const side of [-1,1]) {
      for(const end of [-1,1]) {
        box(x+side*(w/2-.048),y+h*.49,z+end*(d/2),.074,h,.092,ash,'wood',0);
        const front=z+end*(d/2+.049);
        for(const sy of [.15,.85])
          rod(V(x+side*(w/2-.045),y+h*sy,front),V(x+side*(w/2-.045),y+h*sy,front+.008*end),.012,pitch,'solid',5);
      }
      box(x,y+h-.02,z+side*d*.5,w+.02,.079,.071,0xe8ad6b,'wood',0);
      beam(V(x-w/2+.09,y+.032,z+side*(d/2+.02)),V(x+w/2-.09,y+h-.055,z+side*(d/2+.02)),.038,.089,0xe5ad6a,'wood',0);
    }
    for(let j=0;j<4;j++)box(x,y+h-.021,z+d*((j+.5)/4-.5),w-.09,.04,d*.22,pick(boards),'wood',0);
    shade(x,y+.005,z,w*.96,d*.96);
  }
  function fish(p,size,angle=0,hanging=false) {
    const axis=hanging?V(.08,-.997,0):V(cos(angle),0,sin(angle));
    const up=hanging?V(1,.08,0):V(-sin(angle),0,cos(angle));
    const side=axis.clone().cross(up).normalize();
    const pt=(u,v,t=0)=>along(along(along(p,axis,u*size),up,v*size),side,t*size);
    const skin=pick([0x81bfbf,0x7cabb8,0x558b9e,0xb3b58a]);
    const tips=[[-.38,.044],[-.18,.148],[.08,.136],[.32,.042]];
    for(const s of [-1,1]) {
      for(let i=0;i<tips.length-1;i++) {
        const [x,r]=tips[i],[q,w]=tips[i+1];
        face('solid',pt(x,r),pt(q,w),pt(q,.02,w*s*.62),pt(x,.02,r*s*.62),skin,1.05);
        face('solid',pt(x,.02,r*s*.62),pt(q,.02,w*s*.62),pt(q,-w),pt(x,-r),0xe9e3c0,.97);
      }
      const eye=pt(-.27,.039,.069*s);
      rod(eye,along(eye,side,s*.012*size),.029*size,0x142d3c,'solid',6);
    }
    face('solid',pt(.29,.035),pt(.505,.128),pt(.46,0),pt(.505,-.128),skin,.76);
    face('solid',pt(.29,-.035),pt(.47,-.09),pt(.46,.04),pt(.29,.035),skin);
  }
  function basket(x,y,z,r=.31,h=.36,full=false) {
    shade(x,y+.006,z,1.38*r,1.25*r);
    const profile=[[0,.71,.73],[.21,.79],[.75,.988],[1,1],[1,.94,.61],[.67,.901,.43],[.14,.70,.22],[.14,.001]];
    lathe(x,y,z,profile.map(([u,v,l])=>[u*h,v*r,l]),0xffe1a4,'reed',14,3);
    ring(x,y+h,z,r,.021,0xffd784);
    ring(x,y+h*.82,z,r,.014,pick([marine,cedar,lagoon]),14,'linen');
    ring(x,y+.03,z,r*.75,.016,0xc58742);
    if(full) {
      rod(V(x,y+h-.061,z),V(x,y+h-.044,z),r*.90,0x527373,'solid',14);
      for(let j=0;j<5;j++)fish(V(x+jitter(.19*r),y+h-.021+j*.012,z+(j-2)*r*.279),r*(1.24+rand()*.33),jitter(.45));
    }
  }
  function drape(a,b,drop,height,depth,slant=0) {
    const point=(u,v)=>{
      const t=1-v, belly=sin(u*PI);
      return move(a.clone().lerp(b,u),.031*sin(u*13)*t,-belly*drop-height*t*(.83+.17*belly)+slant*u*t,
          depth*(.12*t+.92*belly*sin(t*PI))+.046*sin(u*23+t*2));
    };
    grid('net',24,8,point,0xfff5d8,a.distanceTo(b)*5.4,height*5.4);
    for(const v of [0,1]) tube(Array.from({length:22},(_,i)=>point(i/21,v)),.013,rope);
    for(let i=1;i<12;i++) {
      const p=point(i/12,1);
      rod(move(p,0,-.038,0),move(p,0,.041,0),.042,i%3?0xffc37e:lagoon,'wood',7);
    }
  }
  function bollard(x,z,h) {
    const r=.116+jitter(.011);
    rod(V(x,-.65,z),V(x,h,z),r,0xbc7042,'wood',10);
    rod(V(x,h-.14,z),V(x,h-.014,z),r+.002,marine,'wood',10);
    rod(V(x,h-.04,z),V(x,h-.015,z),r+.004,brass,'solid',10);
    ring(x,h+.002,z,r*.71,.005,cedar,11,'solid');
    bind(x,h-.28,z,r,4);
    ring(x,.097,z,r,.018,pitch,12,'solid');
  }
  function landing() {
    begin();
    for(const x of [-1.25,0,1.25])
      beam(V(x,-.126,-6.98),V(x,-.126,-15.03),.18,.22,cedar);
    const count=29, step=8/count;
    for(let i=0;i<count;i++) {
      const z=-7-(i+.5)*step,y=.003+jitter(.003),d=step-.014;
      const left=V(-1.49+jitter(.021),y,z+jitter(.004)),right=V(1.49+jitter(.021),y,z+jitter(.004));
      beam(left,right,d,.096,pick(boards), 'wood', .28);
      for(const x of [-1.24,1.24]) {
        rod(V(x,.049,z),V(x,.057,z),.022,0x624032,'solid',6);
        if(i%3===1) rod(V(x,.044,z+.051),V(x,.057,z+.051),.012,pitch,'solid',5);
      }
      if(i%2===0) {
        const x=jitter(1);
        tube([V(x-.22,y+.049,z-.085),V(x+.09,y+.049,z-.092),V(x+.28,y+.049,z-.077)],.004,0xaa683e,'solid',3);
      }
    }
    for(const sign of [-1,1]) {
      const x=sign*1.414,zs=[-7.67,-9.81,-12.39,-14.77], hs=[.97,.82,.95,.86];
      for(let j=0;j<zs.length;j++) {
        bollard(x,zs[j],hs[j]);
        shade(x-sign*.08,.058,zs[j],.34,.3);
        if(j>0&&j!==2) {
          const a=V(x,hs[j]-.227,zs[j]),b=V(x,hs[j-1]-.219,zs[j-1]);
          sag(a,b,.22,.028,rope,14);
          if(j===1)sag(move(a,0,-.057,0),move(b,0,-.052,0),.27,.014,0xf3c382,14);
        }
      }
    }
    box(0,-.073,-14.995,3.04,.182,.09,0xa45a31);
    loop(-1.015,.058,-8.37,.243);
    basket(-1.045,.057,-9.16,.255,.31,true);
    crate(1.012,.055,-13.48,.655,.435,.67);
    jar(1.035,.50,-13.55,.356);
    loop(.977,.065,-14.22,.253);
    basket(-1.087,.056,-12.98,.286,.38);
    finish('Lake landing • cedar jetty');
  }
  function stall() {
    begin();
    const corners=[];
    for (const x of [-1.57,1.57]) for(const z of [-.77,.77]) {
      const h=z<0?2.62:2.26;
      rod(V(x,-.04,z),V(x,h+.13,z),.076,cedar,'wood');
      bind(x,h-.056,z,.077,4);
      shade(x,.009,z,.32,.35);
      corners.push(V(x,h,z));
    }
    beam(corners[0],corners[1],.079,.091,ash);
    beam(corners[2],corners[3],.079,.091,ash);
    for (const z of [-.77,.77]) {
      const y=z<0?2.62:2.26;
      beam(V(-1.793,y,z),V(1.79,y,z),.11,.123,ash);
    }
    const canopy=(x,v)=>V((x-.5)*3.64,2.861-.448*v-.059*sin(PI*x)-.074*sin(v*PI)+.018*cos(14*PI*x),-1+1.972*v);
    for(let i=0;i<9;i++) {
      const c=i%2?0x29b0a5:flax;
      grid('linen',5,10,(u,v)=>canopy((i+u)/9,v),c,1.8,3,(u,v)=>.82+.145*sin(u*PI)+.073*v);
      grid('linen',7,2,(u,v)=>move(canopy((i+u)/9,1),.014*(1-v),-(1-v)*(.137+.097*sin(u*PI)),.039*(1-v)),
        c,1,.54,(u,v)=>.68+.23*(1-v));
      tube(Array.from({length:8},(_,j)=>move(canopy((i+j/7)/9,1),.016,-.131-.095*sin(j*PI/7),.039)),.009,
        i%2?brass:marine,'cord',4);
    }
    // Market trestle, woven counter cloth and the day's catch.
    for(const x of [-1.2,1.2]) for(const z of [0,.73])
      box(x,.38,z,.093,.78,.111,cedar);
    for(const z of [.07,.32,.57,.82]) box(0,.784,z,2.861,.087,.249,pick(boards));
    box(0,.616,.768,2.7,.16,.114,0x9e522a);
    box(-.265,.842,.505,1.01,.024,.996,lagoon,'linen');
    grid('linen',16,6,(u,v)=>V(-.768+u, .855-(1-v)*(.297+.042*sin(PI*u)),.992+.019*sin(u*18+.131*v)),
      marine,3,1.6,(u)=>.92+.13*cos(u*18));
    for(const d of [.59,.626]) tube(Array.from({length:17},(_,i)=>V(-.768+i/16,d-.033*sin(i*PI/16),1.004+.019*sin(i*18/16))),.011,brass);
    basket(-.922,.842,.43,.331,.113,true);
    basket(-.172,.856,.512,.31,.153,true);
    basket(.624,.842,.43,.308,.137,true);
    jar(1.124,.837,.496,.497);
    loop(.635,.866,.81,.181);
    jar(-1.896,0,.311,.685);
    basket(-1.83,0,.89,.29,.379);
    crate(1.813,0,.704,.748,.541,.73);
    basket(1.828,.55,.743,.31,.281,true);
    crate(1.694,0,-.13,.699,.567,.652);
    jar(1.67,.572,-.128,.417,0x309e9a);
    const line=sag(V(-1.57,1.983,.77),V(1.57,1.993,.77),.094,.015);
    for(let k=0;k<9;k++) {
      const p=line(.063+.108*k),top=move(p,0,-.082-rand()*.091,0);
      const len=.36+rand()*.143;
      tube([p,move(top,0,-.043,0)],.007,rope,'cord',4);
      fish(move(top,0,-len*.38,0),len,0,true);
    }
    const backing=(u,v)=>V(-1.567+3.136*u,.693+1.918*v-.094*sin(u*PI),-.735+.071*sin(u*31+v*.43));
    grid('linen',38,6,backing,marine,8,4,(u,v)=>.63+.17*sin(u*31+v*.43)+.11*v);
    for(const v of [.163,.197,.883]) tube(Array.from({length:39},(_,j)=>move(backing(j/38,v),0,0,.011)),.016,v<.18?brass:lagoon,'cord',4);
    for(const x of [-1.57,1.57])bind(x,1.947,.77,.076,3);
    shade(.097,.004,.22,2.325,1.27);
    shade(.23,.006,.51,1.914,.72);
    finish('Salting stall • catch of the morning',-7.67,0,-5.81,.267);
    colliders.push([-9.83,-6.90,-5.49,-4.373]);
    begin();
    const A=V(-5.66,2.10,-6.52),B=V(-3.392,1.814,-5.416);
    for(const p of [A,B]) {
      rod(V(p.x,-.05,p.z),move(p,0,.12,0),.053,cedar);
      bind(p.x,p.y-.033,p.z,.053);
      shade(p.x,.007,p.z,.35,.255);
    }
    drape(A,B,.267,1.527,.275,.14);
    loop(-4.437,.026,-5.374,.317);
    basket(-3.884,0,-5.218,.263,.331);
    shade(-4.584,.009,-5.704,1.32,.549);
    colliders.push([-5.76,-6.69,-3.303,-5.087]);
    finish('Drying lines • cork floats');
  }
  function boat(full,x,z,yaw,player=false) {
    begin();
    const L=player?2.713:(full?3.33:2.956), W=player?1.152:(full?1.033:.899);
    const lip=t=>.489+.355*pow(abs(t),3)+.089*t;
    const span=t=>W*pow(Math.max(.0001,1-t*t),.70)*(.972-.12*t);
    // Wide centre, shallow rounded bilge, upswept stem and stern.
    function hull(t,h,side,offset=0) {
      const fullness=.212+.788*pow(Math.max(0,h),.411);
      return V(L*t*(.949+.051*h),-.526+(lip(t)+.526)*h+.22*(1-h)*t*t,
        side*(span(t)*fullness+.019+offset));
    }
    const steps=24;
    for(const s of [-1,1]) {
      const strakes=[0x693635,0x94472c,0xa95935,0xc8773a,0xdb8949,0xe8a95b,marine,(full||player)?lagoon:madder];
      for(let row=0;row<strakes.length;row++) {
        for(let i=0;i<steps;i++) {
          const a=-1+i*2/steps,b=a+2/steps, h=row/8,k=(row+1)/8;
          face('wood',hull(a,h,s,.025),hull(b,h,s,.025),hull(b,k,s),hull(a,k,s),strakes[row],
            .84+.14*sin(PI*(a+1)/2),i/6,(i+1)/6,.06,.93);
        }
      }
      const rail=(h,d)=>Array.from({length:steps+1},(_,i)=>hull(i*2/steps-1,h,s,d));
      tube(rail(1,.011),.048,0xffc276,'wood',7);
      tube(rail(.773,.023),.021,brass,'solid',6);
      tube(rail(.684,.027),.019,marine,'solid',5);
      tube(rail(.9,.021),.011,flax,'solid',5);
      for(let i=1;i<steps;i++) {
        const t=i*2/steps-1,p=hull(t,.837,s,.033);
        rod(p,move(p,0,0,s*.012),.022,brass,'solid',6);
      }
      grid('wood',steps,5,(u,v)=>hull(2*u-1,.28+.72*v,s,-.044),0xb96a38,4,3,(u,v)=>.50+.44*v);
      for(let i=1;i<12;i++) {
        const r=i/6-1;
        tube(Array.from({length:6},(_,j)=>hull(r,.34+.65*j/5,s,-.086)),.029,ash,'wood',5);
      }
    }
    for(const s of [-1,1]) {
      const a=V(s*(L-.144),-.294,0), b=V(s*(L+.087),lip(s)+.219,0);
      beam(a,b,.143,.106,cedar);
      rod(move(b,-s*.014,-.09,0),b,.102,0xeca752,'wood');
    }
    for(let i=0;i<9;i++) {
      const t=(i-4)/5,l=L*(.932-.623*t*t);
      box(.02,-.017,W*.179*(i-4),l*2,.068,W*.177,i%2?0x955337:0xa85d35);
    }
    for(const t of [-.717,-.392,.018,.493,.755]) {
      const h=lip(t)-.159, w=span(t)*.88;
      beam(V(t*L,h,-w),V(t*L,h,w),.265,.073,ash);
    }
    if(player) {
      // A low working hull. Its only upright is the decorated stem at the bow.
      for(const s of [-1,1]) {
        const a=V(-1.597,.474,s*.599), b=V(1.419,.521,s*.655);
        rod(a,b,.029,0xeead64);
        beam(move(a,-.319,0,0),move(a,.177,0,0),.165,.066,lagoon);
        rod(move(b,-.238,0,0),b,.033,marine,'linen');
        const fore=V(2.697,1.067,0);
        sag(V(.68,.472,s*1.017),fore,.083,.016,rope);
        rod(V(.68,.411,s*1.016),V(.68,.637,s*1.016),.039,cedar);
        bind(.68,.501,s*1.016,.041,3);
        tube([V(1.282,.46,s*.473),V(1.317,.57,s*.605),V(1.353,.45,s*.759)],.017,rope);
      }
      const top=lip(1)+.219;
      const tip=L+.087;
      rod(V(tip-.021,top-.188,0),V(tip,top-.022,0),.088,lagoon);
      bind(tip-.028,top-.261,0,.091,4);
      const panel=(u,v)=>V(1.734+.942*v,.559+.413*v,(2*u-1)*(.71-.674*v));
      grid('wood',8,4,panel,marine,2,1);
      for(const side of [0,1]) {
        tube([move(panel(side,0),0,.022,0),move(panel(side,1),0,.022,0)],.021,brass,'wood');
      }
      // Gilded eight-pointed inlay in the forward deck.
      const centre=V(1.996,.691,0);
      for(let i=0;i<8;i++) {
        const point=(a,r)=>move(centre,r*cos(a),.439*r*cos(a),r*sin(a));
        const a=i*PI/4;
        face('solid',centre,point(a-.38,.101),point(a,i%2?.159:.224),point(a+.38,.101),i%2?foam:brass);
      }
      const cloth=(u,v)=>V(1.161+.342*v,.413+.012*cos(u*21),-.53+u*.849);
      grid('linen',18,2,cloth,lagoon,3,1,(u)=>.882+.108*cos(u*21));
      grid('linen',18,4,(u,v)=>move(cloth(u,0),-.013*(1-v),-(1-v)*(.199+.057*sin(u*PI)),0),
        marine,3,1,(u)=>.84+.132*cos(u*21));
      for(const x of [.104,.149]) {
        tube(Array.from({length:19},(_,i)=>move(cloth(i/18,0),-.022,-x-.031*sin(i*PI/18),0)),.009,brass,'solid');
      }
      loop(.867,.083,-.395,.241);
      basket(.823,.067,.397,.223,.267);
      crate(-.875,.072,.198,.646,.336,.558);
      jar(-.796,.084,-.42,.482);
      shade(0,.019,0,L*.84,W*.89);
      return finish('Fisher’s skiff • morning star',x,0,z,yaw);
    }
    const mastX=.129, high=full?5.48:4.35;
    const mast=V(mastX,high,0);
    rod(V(mastX,.018,0),mast,.075,0xbd6935,'wood',10);
    rod(move(mast,0,-.244,0),move(mast,0,.038,0),.078,marine,'wood');
    bind(mastX,high-.25,0,.08);
    bind(mastX,.414,0,.077);
    const rig=(u,h,v)=>V(mastX+u*cos(.35)-v*sin(.35),h,u*sin(.35)+v*cos(.35));
    const yardH=high-.713;
    const yard=t=>rig((t-.5)*(full?4.37:3.654),yardH+.49*(t-.5),.106);
    beam(yard(-.072),yard(1.072),.093,.105,cedar);
    for(const s of [-1,1]) {
      const foot=V(s*(L+.042),lip(s)+.18,0);
      sag(move(mast,0,-.196,0),foot,.088,.018);
      sag(yard(s<0?-.068:1.068),foot,.108,.014);
      sag(yard(s<0?.036:.964),move(mast,0,-.203,0),.048,.011,rope,7);
      sag(move(mast,0,-.356,0),hull(s*.385,.98,-1),.077,.013);
    }
    if(full) {
      function cloth(u,v) {
        const side=u-.5, belly=sin(PI*v)*sin(PI*u);
        const y=yardH-.086+side*.48-(1-v)*(3.054+.142*side+.226*cos(PI*side));
        const wind=.701*belly+.037*sin(u*PI*17+v*1.7)*(1-v*.66)+.112*sin(v*PI);
        return rig(side*(4.294-.467*(1-v)+.095*sin(v*TAU))-.224*(1-v),y,.116+wind);
      }
      grid('sail',39,17,cloth,0xffffff,1,1,(u,v)=>.889+.083*sin(u*PI)+.041*sin(u*17*PI+v*1.61));
      for(const side of [0,1]) {
        tube(Array.from({length:18},(_,i)=>cloth(side,i/17)),.024,0xecc28c);
        tube(Array.from({length:38},(_,i)=>cloth(i/37,side)),.017,0xf0c883);
        sag(cloth(side,0),hull(side?.74:-.72,1,1),.091,.016);
      }
      for(let i=0;i<=12;i++)tube([cloth(i/12,1),move(yard(i/12),0,.085,.085)],.015,rope);
      const sideRopes=[[0,.08],[1,.08],[.39,.04],[.27,.036]];
      for(const [u,slack] of sideRopes) {
        const p=cloth(u,0);
        sag(p,move(p,.064,-.28-slack,.08),.069,.009,0xefbc73,5);
      }
    } else {
      // Cloth rolled up along the yard, with independent reefing ties.
      const folded=(u,v)=>{
        const t=TAU*v,p=yard(u),r=.135+.048*(.5+.5*cos(TAU*u*6))+.014*sin(t*7+u*13);
        return move(p,-sin(.35)*r*cos(t),-.129+r*sin(t),cos(.35)*r*cos(t));
      };
      grid('linen',42,14,folded,0xffedc0,7,3,(u,v)=>.86+.13*cos(u*TAU*6)+.05*sin(17*v));
      for(let i=0;i<6;i++) {
        const u=(i+.5)/6;
        tube(Array.from({length:18},(_,j)=>move(folded(u,j/18),0,.007*sin(TAU*j/18),.012*cos(TAU*j/18))),
          .017,i%2?marine:madder,'cord',6,true);
      }
    }
    const pennant=(u,v)=>move(mast,u*1.125,-.067-.137*u-.051*sin(TAU*u)-(.321+.083*sin(PI*u))*(1-v)*(1-.78*u),
      .15*sin(8*u)+.081*u);
    grid('linen',15,3,pennant,full?lagoon:madder,2,1,(u)=>.77+.18*cos(u*9));
    tube(Array.from({length:13},(_,i)=>pennant(i/12,.235)),.012,brass,'solid',4);
    sag(move(mast,0,-.58,0),V(-.67,.53,-.608),.116,.012);
    loop(-.665,.032,.276,.287);
    jar(-1.70,.036,.107,.587,0xc66e47);
    basket(-1.74,.035,-.28,.225,.352,true);
    basket(.783,.022,.266,.256,.442,true);
    crate(.922,.025,-.264,.631,.412,.482);
    // Steering oar, spare sweep and transverse wooden thole pins.
    for(const s of [-1,1]) {
      const mid=hull(-.4,1,s,.033);
      const inboard=move(mid,.74,.314,-s*.58);
      const blade=move(mid,-1.349,-.763,s*1.141);
      rod(inboard,blade,.031,0xe8a86b,'wood',7);
      beam(blade.clone().lerp(mid,.36),move(blade,-.231,-.08,s*.121),.153,.052,0xbc6237);
      rod(move(mid,0,-.064,0),move(mid,0,.139,0),.033,0xaf6931);
    }
    drape(hull(.123,1,1,.062),hull(.601,1,1,.082),.056,.579,.076,.084);
    return finish(full?'Galilee • sun and olive sail':'Galilee • reefed fishing boat',x,0,z,yaw);
  }
  function wake(l,w,x,z,yaw) {
    begin();
    shade(.088,-.168,.15,l*1.17,w*1.47);
    shade(0,-.167,0,l*.984,w*1.129);
    for(const s of [-1,1]) {
      for(let j=0;j<6;j++) {
        const a=-.97+.34*j+jitter(.045), len=.22+jitter(.079);
        grid('solid',7,1,(u,v)=>{
          const t=a+u*len;
          return V(l*t,-.164,s*(w*(.804*pow(Math.max(.001,1-t*t),.64)+.165+.024*sin(u*9))+
            .028*v*sin(u*PI)));
        },j%2?foam:0xc2fff6);
      }
    }
    return finish('Still water • hull contact',x,0,z,yaw);
  }
  function skiff() {
    const group=new T.Group();
    group.name='Fisher’s skiff';
    group.add(boat(false,0,0,PI/2,true));
    return group;
  }
  function build(world,boxes) {
  scene=world;colliders=boxes;
  const sunrise=boat(true,4.546,-11.402,.708);
  const moored=boat(false,-6.117,-14.048,-.475);
  wake(3.33,1.033,4.546,-11.402,.708);
  wake(2.956,.899,-6.117,-14.048,-.475);
  landing();stall();
  begin();
  const tie=(craft,p,post,slack)=>{
    const end=p.applyAxisAngle(V(0,1,0),craft.rotation.y).add(craft.position);
    sag(post,end,slack,.025);
  };
  tie(sunrise,V(-3.336,.905,0),V(1.414,.592,-9.81),.25);
  tie(moored,V(2.932,1.034,0),V(-1.414,.683,-12.39),.427);
  finish('Hawser lines');
  scene=null;colliders=null;
  return function animateLanding(timeSeconds) {
    const t=timeSeconds;
    sunrise.position.y=.024*sin(.975*t+.37);
    sunrise.rotation.x=.009*sin(t*1.13);
    sunrise.rotation.z=.008*cos(t*.907);
    moored.position.y=.019*sin(.83*t+2.2);
    moored.rotation.x=.017*sin(.709*t+1.8);
    moored.rotation.z=.008*sin(.858*t);
  };
  }
  return {build,skiff};
  }
})(globalThis);
