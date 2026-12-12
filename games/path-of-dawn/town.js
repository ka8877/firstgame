// Galilean lakeside quarter. Local +Z always goes into the facade.
// Geometry is combined by finish. Only the hems and cloth move in the breeze.
function buildTown(scene, colliders) {
  return galileeQuarter(scene, colliders, null);
}
function galileeQuarter(scene, colliders, interior) {
  const T = THREE, PI = Math.PI, tau = 2 * PI;
  const { sin, cos, sqrt, abs } = Math;
  let state = 145091;
  const rand = () => ((state = (Math.imul(state,1664525)+1013904223)>>>0)/4294967296);
  const pick = items => items[Math.floor(rand()*items.length)];
  const group = new T.Group();
  group.name = 'Houses of the fishing quarter';
  scene.add(group);

  function paper(mode) {
    const library = galileeQuarter.finishes ||= {};
    if (library[mode]) return library[mode];
    const c = document.createElement('canvas'), n = c.width = c.height = 512;
    const p = c.getContext('2d');
    const wrap = (x,y,w,h,tint) => {
      p.fillStyle = tint;
      for (let a=-1;a<=1;a++) for (let b=-1;b<=1;b++) {
        const u=x+a*n,v=y+b*n;
        if (u+w>0 && v+h>0 && u<n && v<n) p.fillRect(u,v,w,h);
      }
    };
    p.fillStyle='#f8f5ee'; p.fillRect(0,0,n,n);
    if (mode==='masonry') {
      for (let r=0;r<8;r++) {
        let x = r%2 ? -58 : 0;
        for (let b=0;b<4;b++) {
          const y=r*64, w=(b===3 ? n + (r%2?-58:0) - x : 99 + rand()*39);
          wrap(x,y,w,64,'rgba(118,92,62,'+(rand()*.25)+')');
          wrap(x,y,w,3,'rgba(105,79,59,.35)');
          wrap(x,y+3,w,3,'rgba(255,254,245,.62)');
          wrap(x,y,3,64,'rgba(102,81,65,.3)');
          wrap(x+4,y+6,4,52,'rgba(255,255,250,.5)');
          for (let j=0;j<8;j++) wrap(x+rand()*w,y+rand()*9-3,rand()*15,2+rand()*4,'rgba(128,86,50,.12)');
          x+=w;
        }
      }
    }
    if (mode==='fabric') {
      for (let b=0;b<4;b++) {
        const x=128*b;
        p.fillStyle=['#b53a2c','#eeab58','#bd4029','#efe0af'][b]; p.fillRect(x,0,128,n);
        for (const k of [3,11,111,119]) {
          p.fillStyle='#842e27'; p.fillRect(x+k,0,3,n);
          p.fillStyle='#fed484'; p.fillRect(x+k+3,0,2,n);
        }
      }
      p.fillStyle='#185766'; p.fillRect(0,386,n,126);
      for(const y of [390,398,410,485,496,504]) { p.fillStyle='#ffd684'; p.fillRect(0,y,n,3); }
      function diamond(x,w,h,colour) {
        p.fillStyle=colour; p.beginPath();
        p.moveTo(x-w,449);p.lineTo(x,449-h);p.lineTo(x+w,449);p.lineTo(x,449+h);p.fill();
      }
      for(let i=0;i<8;i++) {
        diamond(i*64+32,32,32,'#f2c573');diamond(i*64+32,25,26,'#7e3422');
        diamond(i*64+32,14,14,'#ffe4a6');diamond(i*64+32,7,7,'#275e65');
      }
      for(let j=0;j<n;j+=3) {
        wrap(0,j,n,1,'rgba(89,36,15,.13)');wrap(j,0,1,n,'rgba(255,248,207,.13)');
      }
    }
    for(let pass=0;pass<3;pass++) {
      const s = [45,10,2][pass];
      for (let i=0;i<[700,4700,21000][pass];i++) {
        let w=s*(.4+rand()),h=s*(.13+rand()*.37);
        if(mode==='cedar') {w*=.17;h*=11;}
        const alpha = (.05+rand()*.15)*(mode==='fabric'?.28:mode==='lime'?.46:mode==='masonry'?.62:.95);
        wrap(rand()*n,rand()*n,w,h,rand()<.55 ? 'rgba(255,255,255,'+alpha+')':'rgba(104,81,60,'+alpha+')');
      }
    }
    const tex = new T.CanvasTexture(c);
    tex.colorSpace=T.SRGBColorSpace;
    tex.wrapS=tex.wrapT=T.RepeatWrapping; tex.anisotropy=4;
    library[mode]=tex;
    return tex;
  }

  const batches=[], breeze={value:0};
  function batch(name,map,wind=false) {
    const mat = new T.MeshStandardMaterial({map,roughness:.89,vertexColors:true,side:T.DoubleSide});
    mat.shadowSide=T.DoubleSide;
    if (wind) {
      mat.onBeforeCompile = shader => {
        shader.uniforms.harbourTime = breeze;
        shader.vertexShader = 'uniform float harbourTime;\nattribute float flex;\n'+shader.vertexShader.replace(
          '#include <begin_vertex>',
          `#include <begin_vertex>
           float billow = sin(position.x * 3.1 + harbourTime * 1.64 + position.z * .83);
           transformed.y += flex * (.025 * billow + .012 * sin(2.7*harbourTime + position.z * 4.7));
           transformed.z += .042 * flex * sin(harbourTime * 1.12 + position.x * 1.8);`);
      };
    }
    const b={name,mat,wind,p:[],c:[],uv:[],flex:[],indices:[]};
    batches.push(b); return b;
  }
  const limestone=batch('Carved limestone and plaster',paper('lime'));
  const blocks=batch('Hand-set ashlar',paper('masonry'));
  const wood=batch('Cedar and painted shutters',paper('cedar'));
  const pigment=batch('Glaze, citrus and flowering vines',null);
  const linen=batch('Madder, indigo and wheat dyed linen',paper('fabric'),true);
  state = 17661;
  const occlusion=batch('Soft contact shadows',null);
  const ink=document.createElement('canvas'); ink.width=ink.height=64;
  const ctx=ink.getContext('2d'),grad=ctx.createRadialGradient(32,32,1,32,32,32);
  grad.addColorStop(0,'rgba(49,26,34,.52)');
  grad.addColorStop(.45,'rgba(60,35,29,.24)');
  grad.addColorStop(1,'rgba(50,30,44,0)');
  ctx.fillStyle=grad;ctx.fillRect(0,0,64,64);
  occlusion.mat.dispose();
  occlusion.mat=new T.MeshBasicMaterial({map:new T.CanvasTexture(ink),side:T.DoubleSide,
    depthWrite:false,transparent:true,polygonOffset:true,polygonOffsetFactor:-1,polygonOffsetUnits:-1});
  function contact(x,y,z,w,d) {
    y+=.006;
    face(occlusion,0xffffff,[[x-w,y,z-d,0,0],[x+w,y,z-d,1,0],[x+w,y,z+d,1,1],[x-w,y,z+d,0,1]]);
  }
  const gold=0xe4a34f, dark=0x352636, cedar=0x815039, ochre=0xb77d4a;
  const stone=0xddbb8e, pale=0xffebc5, ivory=0xf6d9ac, honey=0xcca374;
  const teal=0x216570, blue=0x254b66, clay=0xbd5d36, green=0x457443;
  const glaze=[0x337778,0x175666,0xb55737,0xdf8a47,0x455883];
  const colorCache=new Map();
  function color(hex) {
    if (!colorCache.has(hex)) colorCache.set(hex,new T.Color(hex));
    return colorCache.get(hex);
  }
  let ox=0, oz=0, ca=1, sa=0;
  function frame(x=0,z=0,a=0) {ox=x; oz=z; ca=cos(a); sa=sin(a);}
  function world(x,z) {return [ox+ca*x-sa*z,oz+sa*x+ca*z];}
  function solid(x,z,w,d) {
    const [a,b]=world(x,z),u=(abs(ca)*w+abs(sa)*d)*.5,v=(abs(sa)*w+abs(ca)*d)*.5;
    contact(x,0,z,u+v>1.54 ? w*.61+.38 : w*.57+.24,d*.7+.45);
    colliders.push([a-u,b-v,a+u,b+v]);
  }
  // Coordinates may carry an explicit (u,v), lightness, and wind weight.
  function face(b,tint,pts,shade=1) {
    const base=b.p.length/3,c=color(tint);
    const e=pts[1],s=pts[0];
    const horiz = pts.every(v=>abs(v[1]-s[1])<.0001);
    const zAxis=abs(e[2]-s[2])>abs(e[0]-s[0]);
    const size = b===blocks ? .44 : b===wood ? 1.28 : .65;
    for(const p of pts) {
      const [x,y,z]=p,l=(p[5]??1)*shade;
      b.p.push(ox+x*ca-z*sa,y,oz+x*sa+z*ca);
      b.c.push(c.r*l,c.g*l,c.b*l);
      b.uv.push(p[3]??((zAxis&&!horiz ? z : x)*size),p[4]??((horiz?z:y)*size));
      if(b.wind)b.flex.push(p[6]??0);
    }
    for(let k=1;k<pts.length-1;k++)b.indices.push(base,base+k,base+k+1);
  }
  function box(x,y,z,w,h,d,tint,b=limestone,bevel=0) {
    const a=x-w*.5,f=x+w*.5,g=z-d*.5,k=z+d*.5,l=y-h*.5,u=y+h*.5;
    const r=Math.min(bevel,w*.23,h*.25,d*.23);
    const ring = (y,m,v) => {
      const xs=[a+m+r,f-m-r,f-m,f-m,f-m-r,a+m+r,a+m,a+m];
      const zs=[g+m,g+m,g+m+r,k-m-r,k-m,k-m,k-m-r,g+m+r];
      return (r ? [0,1,2,3,4,5,6,7] : [0,1,4,5]).map(i=>[xs[i],y,zs[i],null,null,v]);
    };
    const bottom=ring(l,0,.78),top=ring(u-r,0,1),cap=r?ring(u,r*.68,1.15):top;
    for(let i=0;i<top.length;i++) {
      const j=(i+1)%top.length;
      face(b,tint,[bottom[i],bottom[j],top[j],top[i]]);
      if(r)face(b,tint,[top[i],top[j],cap[j],cap[i]]);
    }
    face(b,tint,cap);face(b,tint,bottom,.7);
  }
  function rod(a,b,r,tint,finish=wood,sides=6,tip=r) {
    const v=new T.Vector3(...b).sub(new T.Vector3(...a)).normalize();
    const u=new T.Vector3(abs(v.y)>.9 ? 1 : 0,abs(v.y)>.9 ? 0 : 1,0).cross(v).normalize();
    const w=new T.Vector3().crossVectors(v,u);
    const pt=(origin,r,i)=>{
      const dir=u.clone().multiplyScalar(cos(tau*i/sides)).addScaledVector(w,sin(tau*i/sides));
      return [origin[0]+dir.x*r,origin[1]+dir.y*r,origin[2]+dir.z*r];
    };
    const A=[],B=[];
    for(let i=0;i<sides;i++){A.push(pt(a,r,i));B.push(pt(b,tip,i));}
    for(let i=0;i<sides;i++) {
      const j=(i+1)%sides;
      face(finish,tint,[A[i],A[j],B[j],B[i]]);
    }
    face(finish,tint,A);face(finish,tint,B);
  }
  function vessel(x,y,z,h,tint,shape=0) {
    contact(x,y,z,h*.63,h*.57);
    const rings=[
      [[0,.19],[.055,.23],[.12,.23],[.33,.34],[.57,.36],[.74,.31],[.88,.14],[.94,.14],[.95,.19],[1,.19],[1,.13],[.89,.125]],
      [[0,.22],[.06,.27],[.12,.25],[.33,.42],[.69,.47],[.87,.41],[.91,.48],[1,.48],[1,.415],[.78,.38]]
    ][shape];
    const sides=h>.5?20:12;
    const point=(row,i,dy=0,dr=0)=>{
      const [q,r]=rings[row],a=i*tau/sides;
      return [x+sin(a)*(r+dr)*h,y+(q+dy)*h,z+cos(a)*(r+dr)*h,null,null,.56+.5*q];
    };
    const band=(lo,hi,c) => {
      for(let i=0;i<sides;i++) face(pigment,c,[lo(i),lo(i+1),hi(i+1),hi(i)]);
    };
    for(let j=0;j<rings.length-1;j++)
      band(i=>point(j,i),i=>point(j+1,i),j===1||j===rings.length-4 ? gold : j>rings.length-3? dark:tint);
    face(pigment,dark,Array.from({length:sides},(_,i)=>point(rings.length-1,i)));
    if(!shape && h>.48) {
      band(i=>point(4,i,-.026,.005),i=>point(4,i,.03,.005),ivory);
      for(const s of [-1,1]) {
        const p=(u,v)=>[x+s*h*u,y+v*h,z];
        rod(p(.27,.7),p(.39,.86),h*.026,tint,pigment);
        rod(p(.39,.86),p(.29,.94),h*.026,tint,pigment);
        rod(p(.29,.94),p(.13,.88),h*.026,tint,pigment);
      }
    }
  }
  function leaf(x,y,z,len,angle,up,tint,petal=false) {
    const r=len*(petal?.43:.32),a=cos(angle),b=sin(angle);
    const p=(u,v,f,light)=>[x+u*a-v*b,y+u*up+f,z+u*b+v*a,null,null,light];
    const base=p(0,0,0,.59),mid=p(len*.63,0,len*.26,1.04);
    const tip=p(len,0,petal?len*.18:-len*.15,1.25);
    for(const sign of [-1,1]) {
      const side=p(len*.57,r*sign,.11*len,sign===1?.78:1);
      face(pigment,tint,[base,side,mid]);face(pigment,tint,[side,tip,mid]);
    }
  }
  function sprig(x,y,z,r,flower=true) {
    const angle=rand()*tau;
    for(let i=0;i<6;i++) leaf(x,y,z,r*(.65+rand()*.65),angle+i*2.4,rand()*1.65-.17,
      pick([0x265246,0x3f6837,0x648530,0x91ab49,0x598543]));
    if(flower) {
      const tint=pick([0xe53056,0xf04063,0xe02f79,0xee5575,0xff9655,0xffe9ad]);
      for(let j=0;j<4;j++) {
        const a=angle+j*1.3;
        leaf(x,y+.49*r,z,r*.54,a,.33+rand()*.76,tint,true);
      }
    }
  }
  function planter(x,y,z,h,tint) {
    vessel(x,y,z,h,tint,1);
    for(let i=0;i<6;i++)sprig(x+.29*h*cos(i*1.05),y+h*.93,z+.29*h*sin(i*1.05),h*.43);
  }
  function vine(x,y,z,width,drop) {
    const n=Math.ceil(width*5);
    for(let i=0;i<n;i++) {
      const t=i/n, l=drop*(.14+.25*rand()+Math.pow(abs(cos(t*6.8)),6)*.65);
      const start=x+width*(t-.5),d0=z-.08*rand();
      const count=Math.ceil(l/.135);
      const point=j=>[start+.067*sin(j*.81+i),y-l*j/count,d0-.06*cos(i*4+j*.6)];
      for(let j=0;j<count;j++) {
        rod(point(j),point(j+1),.011,green,pigment,3);
        sprig(...point(j),.128+.084*rand(),rand()>.38);
      }
    }
  }

  // Voussoirs cut as separate wedges with an indigo band on the intrados.
  function arch(x,spring,z,r,t,depth,n=13,accent=true) {
    const at=(a,q,d)=>[x+cos(a)*q,spring+sin(a)*q,z+d];
    for(let i=0;i<n;i++) {
      const a=i*PI/n+.004, e=(i+1)*PI/n-.004;
      const key=i===(n-1)/2, outside=r+t+(key?.09:0),front=key?-.056:0;
      const p=[at(a,r,front),at(a,outside,front),at(e,outside,front),at(e,r,front)];
      const q=p.map(v=>[v[0],v[1],z+depth]);
      const tint=key?pale:pick([stone,ivory,0xf8daaa,0xf2d3a6,0xf1cca2]);
      face(limestone,tint,p);face(limestone,tint,q);
      for(let k=0;k<4;k++) {
        const l=(k+1)%4;
        face(limestone,tint,[p[k],q[k],q[l],p[l]],k===3?.69:.91);
      }
      if(accent) {
        const u=r+t*.2,v=r+t*.5;
        face(pigment,blue,[at(a,u,front-.004),at(a,v,front-.004),at(e,v,front-.004),at(e,u,front-.004)]);
        const m=(a+e)*.5,f=(e-a)*.2,h=front-.007;
        face(pigment,gold,[at(m,u,h),at(m+f,(u+v)/2,h),at(m,v,h),at(m-f,(u+v)/2,h)]);
      }
    }
  }
  function entry(x,y,r,door,finish=teal) {
    const h=door?1.73:.68,top=y+h,t=door?.19:.127;
    const z=-.083;
    const e=(u,d)=>[x+u,top+sqrt(Math.max(0,r*r-u*u)),d];
    const n=door?10:6;
    for(let i=0;i<n;i++) {
      const a=r*(2*i/n-1),b=a+r*2/n;
      face(wood,dark,[[x+a,y,z],[x+b,y,z],e(b,z),e(a,z)]);
      if(door)face(wood,finish,[[x+a+.009,y,z-.015],[x+b-.009,y,z-.015],
        e(b-.009,z-.015),e(a+.009,z-.015)],.76+.32*rand());
    }
    for(const sign of [-1,1]) {
      const side=x+sign*(r+t*.5),count=door?5:2;
      for(let i=0;i<count;i++)
        box(side,y+h*(i+.5)/count,-.104,t,h/count-.009,.24,pick([ivory,stone,pale]),limestone,.013);
      box(side,top,-.133,t+.052,.093,.29,honey);
      if(!door) {
        const xx=x+sign*(r+.25);
        for(let i=0;i<3;i++)box(xx+i*.091-.091,y+h*.5,-.238,.085,h,.045,finish,wood);
        for(const dy of [.14,h-.14])box(xx,y+dy,-.273,.3,.048,.035,blue,wood);
      }
    }
    arch(x,top,-.225,r,t,.24,door?13:9,door);
    if(door) {
      for(let i=0;i<2;i++)for(const sign of [-1,1]) {
        box(x+r*.5*sign,y+.35+i*1.14,-.14,r-.025,.095,.05,cedar,wood);
        for(const k of [.12,.85])box(x+r*k*sign,y+.35+i*1.14,-.17,.045,.045,.012,gold,pigment);
      }
      rod([x+.105,y+.91,-.095],[x+.105,y+.91,-.181],.056,gold,pigment,8);
      box(x,y+.025,-.26,2*r+.51,.125,.58,pale,limestone,.02);
    } else {
      for(const sign of [-1,0,1])box(x+sign*r*.58,y+h*.5,-.123,.04,h,.05,cedar,wood);
      box(x,y+h,-.124,2*r,.055,.05,cedar,wood);
      box(x,y,-.167,2*r+2*t+.23,.121,.436,pale,limestone,.02);
    }
  }

  function roof(x,y,z,w,d,tint) {
    const ridge=y+.31*d, rows=5;
    const count=Math.ceil(w/.295),span=w/count;
    for(const sign of [-1,1]) {
      const point=(u,t,h=0)=>[x+u,y+.31*d*(1-t)+h,z+sign*t*d*.5];
      face(limestone,clay,[point(-w/2,0),point(w/2,0),point(w/2,1),point(-w/2,1)]);
      for(let i=0;i<count;i++) {
        const u=i*span-w/2;
        const col=pick([tint,tint,0xc36138,0xe88b53,0xd47347,0xae5034]);
        for(let j=0;j<rows;j++) {
          const a=j/rows,b=(j+1)/rows;
          face(limestone,col,[point(u,a,.01),point(u+span,a,.01),point(u+span,b,.065),point(u,b,.065)],.82+.24*rand());
        }
        rod(point(u,0,.065),point(u,1,.065),.051,col,limestone,5);
      }
      rod(point(-w/2,1,-.039),point(w/2,1,-.039),.106,cedar);
      const a=x+sign*(w*.5-.21);
      face(limestone,ivory,[[a,y-.05,z-d*.5],[a,y-.05,z+d*.5],[a,ridge,z]]);
    }
    rod([x-w*.515,ridge+.08,z],[x+w*.515,ridge+.08,z],.118,clay,limestone,7);
  }
  function house(sign,start,end,tiers,d,tint,finish,tiles,index) {
    const w=end-start,mid=(start+end)*.5,base=sign*5.55;
    frame(base,mid,-sign*PI*.5);
    const h=3.27*tiers;
    solid(0,d*.5,w,d);
    box(0,h*.5-.07,d*.5,w,h+.14,d,tint,index%3?limestone:blocks,.045);
    box(0,.405,d*.5,w+.09,.87,d+.10,0xc6a276,blocks);
    box(0,.855,d*.5,w+.14,.081,d+.15,stone);
    for(let k=0;k<tiers;k++) {
      const y=3.27*k;
      for(const s of [-1,1]) {
        const end=s*(w*.5-.23);
        for(let j=0;j<8;j++) {
          const wd=j%2?.51:.71;
          box(end+s*(.23-wd/2),y+.21+j*.394,.197,wd,.383,.54,pick([ivory,honey,stone]),limestone,.022);
        }
      }
      box(0,y+3.13,d*.5,w+.19,.18,d+.19,honey);
      box(0,y+3.24,d*.5,w+.34,.105,d+.32,pale,limestone,.018);
      if(!k && index===0) {
        // A recessed landing above the quay stair.
        entry(-w*.36,1.88,.602,true,finish);
        entry(w*.32,1.45,.39,false,finish);
      } else if(!k) {
        entry(0,0,.691,true,finish);
        for(const s of [-1,1])entry(s*w*.298,1.25,.394,false,finish);
        if(index%2===0)planter(w*.305,1.32,-.22,.29,teal);
        if(index%3===0){planter(-w*.31,.01,-.54,.64,clay);solid(-w*.31,-.54,.57,.54);}
      } else {
        for(const s of [-1,0,1]) if(index || s!==-1) entry(s*w*.297,y+.79,.45,false,finish);
      }
    }
    if(tiles) {
      for(let x=-w*.5+.19;x<w*.5;x+=.51)box(x,h-.13,-.21,.112,.15,.63,cedar,wood);
      roof(0,h+.12,d*.5,w+.66,d+.78,0xc15835);
    } else {
      for(const edge of [0,d]) {
        box(0,h+.22,edge,w,.48,.27,tint,blocks);
        box(0,h+.48,edge,w+.04,.107,.34,pale);
      }
      for(const s of [-1,1]) {
        box(w*.5*s,h+.21,d*.5,.27,.48,d,tint);
        box(w*.5*s,h+.48,d*.5,.33,.107,d,pale);
      }
      box(-w*.23,h+.61,d*.69,w*.39,1.25,d*.44,tint,blocks);
      box(-w*.23,h+1.25,d*.69,w*.41,.14,d*.49,pale);
    }
    if(index%2===0)vine(-w*.21,3.32,-.31,2.12,1.18);
  }
  function canopy(w,d,low,rise) {
    // The two poles stand at the lower lip facing the road, with the other
    // edge tied higher against the house. Cloth hangs along its free edge.
    const n=40, rows=10;
    const p=(u,t)=>{
      const a=u/w+.5, bow=sin(PI*a);
      const wave=.031*sin(tau*(a*11+.07*t));
      const y=low+t*rise-.208*sin(t*PI)-.186*bow+wave;
      return [u,y,d*t,a*2,1-.72*t,1-.19*t,sin(PI*t)*.78+bow*.34];
    };
    for(let i=0;i<n;i++) {
      const a=w*(i/n-.5),b=a+w/n;
      for(let j=0;j<rows;j++) {
        const u=j/rows,v=(j+1)/rows;
        face(linen,0xffffff,[p(a,u),p(b,u),p(b,v),p(a,v)]);
      }
      function hem(x,t) {
        const v=p(x,0),a=x/w+.5;
        return [x,v[1]-t*(.30-.037*cos(tau*a*10)),-.026-t*(.079+.018*sin(tau*a*10)),a*2,.26*(1-t),.91+.1*t,v[6]+t*.7];
      }
      face(linen,0xffffff,[hem(a,0),hem(b,0),hem(b,1),hem(a,1)]);
      if(i%2===1) {
        const tail=hem(a,1),side=tail.slice(),tip=tail.slice();
        side[0]+=.031;tip[1]-=.112;tip[0]+=.013;tip[2]-=.041;tip[6]=1.2;
        face(linen,0xffdf84,[tail,side,tip]);
      }
    }
    for(const s of [-1,1]) {
      const x=s*(w*.5-.125),a=low-.028,b=low+rise-.028;
      for(const z of [.098,d-.03]) {
        const top=z<.2?a:b;
        rod([x,-.04,z],[x,top+.102,z],.068,cedar,wood,8,.054);
        rod([x,top+.082,z],[x,top+.146,z],.069,gold,pigment,8,.026);
        for(let j=0;j<4;j++)rod([x,top-.17-.023*j,z],[x,top-.15-.023*j,z],.066,stone,pigment,7);
        rod([x,0,z],[x,.12,z],.096,ochre);
      }
      rod([x,a-.18,0],[x,b-.18,d],.048,cedar);
      rod([x,a-.7,.098],[x,a-.01,.88],.039,cedar);
      rod([x,a-.7,.098],[x-s*.54,a-.075,.098],.037,cedar);
    }
    for(const t of [0,1]) {
      const v=p(0,t);
      for(let j=0;j<8;j++) {
        const a=p(w*(j/8-.5),t),b=p(w*((j+1)/8-.5),t);
        rod([a[0],a[1]-.051,v[2]+.036],[b[0],b[1]-.051,v[2]+.036],.034,cedar);
      }
    }
  }

  function fruitCrate(x,y,z,w,d,palette) {
    box(x,y+.043,z,w,.085,d,ochre,wood);
    for(const s of [-1,1]) {
      for(let j=0;j<2;j++){
        box(x,y+.062+j*.095,z+s*d*.49,w,.082,.047,ochre,wood);
        box(x+s*w*.48,y+.062+j*.095,z,.045,.082,d,cedar,wood);
      }
      for(const t of [-1,1])box(x+s*w*.437,y+.096,z+t*d*.434,.074,.21,.078,cedar,wood);
    }
    for(let row=0;row<3;row++)for(let col=0;col<4;col++) {
      const a=x+w*(col-1.5)*.2+rand()*.024,b=z+d*(row-1)*.28+rand()*.024;
      const h=y+.18+rand()*.039;
      const tint=pick(palette);
      rod([a,h-.087,b],[a,h,b],.041,tint,pigment,7,.081);
      rod([a,h,b],[a,h+.072,b],.081,tint,pigment,7,.042);
      if(rand()<.45)leaf(a,h+.071,b,.096,rand()*tau,.6,green);
    }
  }
  function market() {
    frame(3.821,4.2,PI);
    canopy(3.57,3.8,2.53,.76);
    solid(1.31,-.285,.89,.56);
    solid(-1.115,2.483,.63,2.23);
    solid(0,.55,3.56,.97);
    solid(-1.74,3.62,.17,.25);
    solid(1.74,3.62,.17,.25);
    for(const x of [-1.4,0,1.4])for(const z of [.38,.95])
      box(x,.388,z,.12,.78,.14,cedar,wood);
    for(const z of [.315,.947])box(0,.66,z,3.1,.22,.081,ochre,wood);
    box(0,.8,.633,3.18,.093,.82,ochre,wood,.015);
    const citrus=[0xee9823,0xffc345,0xffc752,0xd8b33e,0xf27e2b],fruit=[0xd43927,0xb33528,0xec623e,0xc83424];
    fruitCrate(-1.08,.845,.633,.811,.623,citrus);
    fruitCrate(-.218,.845,.633,.811,.623,fruit);
    face(linen,0xffffff,[
      [.38,.867,.215,0,.97],[1.35,.867,.215,1,.97],[1.35,.36,.171,1,0,1,.52],[.38,.36,.171,0,0,1,.52]
    ],.97);
    vessel(.591,.846,.54,.58,teal);vessel(1,.846,.69,.75,clay);vessel(1.29,.846,.43,.39,blue);
    planter(1.48,0,-.285,.575,clay); vessel(.993,.015,-.195,.55,ivory);
    for(let j=0;j<4;j++)vessel(-1.12,.01,1.63+j*.55,.55+.47*rand(),pick(glaze));
    // Weights of the hanging oil lamp.
    rod([1.57,2.49,.18],[1.57,1.97,.18],.01,ochre,wood,4);
    rod([1.57,2.04,.18],[1.57,1.92,.18],.018,ochre,pigment,8,.126);
    rod([1.57,1.92,.18],[1.57,1.73,.18],.113,0xffbd47,pigment,8,.081);
    rod([1.57,1.73,.18],[1.57,1.661,.18],.101,cedar,pigment,8,.025);
  }
  function stairs() {
    frame();
    solid(-4.455,2.4,2.45,5.04);
    solid(-6.12,-.906,5.82,1.95);
    box(-6.12,.884,-.91,5.82,1.812,1.951,stone,blocks);
    box(-6.12,1.815,-.91,5.96,.13,2,pale,limestone,.027);
    for(let i=0;i<11;i++){
      const h=1.88*(i+1)/11,z=4.91-(i+.5)*.444;
      box(-4.45,h*.5-.039,z,2.21,h+.01,.46,honey,blocks);
      box(-4.45,h-.035,z,2.27,.073,.485,pick([ivory,pale,stone]),limestone,.016);
      box(-3.375,h*.5+.101,z,.29,h+.224,.448,stone,blocks);
      box(-3.375,h+.236,z,.33,.094,.466,pale,limestone,.024);
    }
    for(const z of [-1.642,4.69]) {
      const y=z<0 ? 1.88 : .164;
      box(-3.376,y+.335,z,.412,.674,.423,stone,blocks,.022);
      box(-3.376,y+.706,z,.467,.094,.484,pale,limestone,.013);
      planter(-3.376,y+.753,z,.34,teal);
    }
    planter(-4.989,1.88,-1.345,.553,clay);
    planter(-4.948,0,5.27,.62,teal);
    vessel(-4.421,0,5.213,.55,ochre);
    solid(-4.76,5.219,1.19,.636);
    // Flowering vine spilling over the landing.
    frame(-3.184,-.935,-PI/2);
    vine(0,1.956,-.054,1.51,1.32);
  }
  function porch() {
    frame(-5.55,8.01,PI*.5);
    for(let i=0;i<3;i++) {
      const x=(i-1)*2.18;
      box(x,.17,-2.54,.476,.36,.48,stone,blocks,.018);
      box(x,.38,-2.54,.397,.119,.41,pale,limestone,.01);
      rod([x,.42,-2.54],[x,2.385,-2.54],.18,ivory,limestone,12,.147);
      rod([x,2.275,-2.54],[x,2.4,-2.54],.169,honey,limestone,12,.203);
      box(x,2.427,-2.54,.471,.088,.478,pale,limestone,.008);
      box(x,2.482,-2.54,.425,.046,.43,teal);
      solid(x,-2.54,.5,.5);
    }
    for(const s of [-1,1])arch(1.09*s,2.493,-2.71,.89,.223,.343,13);
    box(0,3.576,-2.54,4.81,.166,.45,ivory);
    for(let i=0;i<12;i++) {
      const x=-2.383+i*.432;
      box(x,3.633,-1.584,.117,.152,3.245,cedar,wood);
    }
    box(0,3.762,-1.51,5.064,.137,3.171,ochre,wood);
    box(0,3.853,-1.49,5.151,.085,3.283,stone,blocks);
    rod([-2.6,3.93,-3.067],[2.6,3.93,-3.067],.069,clay,limestone,7);
    vine(1.383,3.959,-3.147,2.221,1.495);
    vine(-1.77,3.959,-3.124,1.352,1.013);
    planter(2.23,.01,-1.747,.701,teal);
    vessel(1.702,.01,-1.481,.68,clay);
    solid(2.022,-1.64,.982,.78);
  }
  function gateway() {
    frame(0,17);
    for(const sign of [-1,1]) {
      const x=4.76*sign;
      solid(x,0,1.47,1.513);
      box(x,2.53,0,1.47,5.18,1.5,stone,blocks,.033);
      for(const y of [.33,2.61,4.96,5.24])box(x,y,0,1.68,.17,1.71,ivory,limestone,.025);
      box(x,5.49,0,1.31,.439,1.3,honey,blocks);
      box(x,5.758,0,1.56,.122,1.56,pale,limestone,.023);
      for(let i=0;i<4;i++)box(x,5.88+i*.112,0,1.49-i*.256,.131,1.49-i*.256,clay,limestone);
    }
    arch(0,1.46,-.61,4.042,.535,1.22,27,true);
    arch(0,1.46,.598,4.042,.535,.056,27,true);
    vine(3.26,5.327,-.714,2.322,1.338);
    vine(-3.19,5.219,-.714,1.87,1.252);
  }

  function prayerRug(x,z,a,y,w,h) {
    frame(x,z,a);
    const n=24;
    for(let i=0;i<n;i++) {
      const p=(u,v)=>{
        const offset=.028*sin(u*6*PI);
        return [(u-.5)*w,y-h*v-.058*v*sin(PI*u),-.013-v*.086+offset,u,1-v,.9+.09*cos(u*6*PI),v*v];
      };
      const s=i/n,t=(i+1)/n;
      face(linen,0xffffff,[p(s,0),p(t,0),p(t,1),p(s,1)]);
    }
    rod([-w*.58,y,0],[w*.58,y,0],.037,cedar);
    for(const sign of [-1,1]) rod([sign*w*.535,y,0],[sign*w*.535,y,.482],.031,cedar);
  }

  if (interior) {
    group.name='Workshop courtyard';
    interior({T,group,PI,tau,rand,pick,frame,solid,contact,face,box,rod,
      limestone,blocks,wood,pigment,linen,batch,gold,dark,cedar,ochre,stone,pale,ivory,honey,
      teal,blue,clay,green,glaze,vessel,leaf,sprig,planter,vine,arch,entry,roof,canopy,prayerRug});
  } else {
  house(-1,-1.575,4.964,2,5.328,0xe1bd88,teal,true,0);
  house(-1,5.259,10.781,2,4.447,0xf2dcb9,blue,false,1);
  house(-1,11.006,16.289,1,5.353,0xe9bc89,teal,false,2);
  house(-1,16.414,22.181,2,4.21,0xf2d9ab,cedar,true,3);
  house(1,-1.318,4.646,1,4.761,0xe9cc9e,teal,false,4);
  house(1,4.878,10.882,2,4.412,0xf6dcb7,teal,true,5);
  house(1,11.16,16.789,1,6.318,0xe1b47e,blue,true,6);
  house(1,17.071,23.092,2,5.049,0xf5d8a1,cedar,false,7);
  market(); stairs(); porch(); gateway();
  prayerRug(5.082,8.025,-PI*.5,4.141,1.63,1.572);
  prayerRug(-5.11,1.624,PI*.5,4.133,1.28,1.57);

  }

  for(const batch of batches) {
    const geom=new T.BufferGeometry();
    const attr=(values,width)=>new T.Float32BufferAttribute(values,width);
    geom.setAttribute('position',attr(batch.p,3));
    geom.setAttribute('color',attr(batch.c,3));
    geom.setAttribute('uv',attr(batch.uv,2));
    if(batch.wind)geom.setAttribute('flex',attr(batch.flex,1));
    geom.setIndex(batch.indices);geom.computeVertexNormals();geom.computeBoundingSphere();
    const mesh=new T.Mesh(geom,batch.mat);
    mesh.name=batch.name;mesh.castShadow=!batch.mat.transparent;mesh.receiveShadow=!batch.mat.transparent;
    group.add(mesh);
    batch.p.length=batch.c.length=batch.uv.length=batch.flex.length=batch.indices.length=0;
  }
  batches.length=0;
  return time=>{breeze.value=time;};
}
