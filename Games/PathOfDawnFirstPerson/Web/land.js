/* The shore east of the village. All vegetation, stonework and water maps are
 * drawn at load time. Coordinates in the artwork are in metres. */
(function () {
  'use strict';

  window.buildLand = function buildLand(scene, colliders, riverBank) {
    const T = window.THREE, tau = 2 * Math.PI;
    const { sin, cos, max, min, floor, abs, sqrt, PI } = Math;
    const group = new T.Group();
    group.name = 'Galilee · lake and orchards';
    scene.add(group);
    let state = 2792068;
    function random() {
      state = (Math.imul(state, 1664525) + 1013904223) >>> 0;
      return state / 4294967296;
    }
    const between = (a,b) => a + (b-a)*random();
    const pick = list => list[floor(random()*list.length)];
    const clamp = x => max(0,min(1,x));
    const pt = (x,y,z) => new T.Vector3(x,y,z);
    const add = (a,x,y,z) => pt(a.x+x,a.y+y,a.z+z);
    const radial = (a,r,h,t) => add(a,r*cos(t),h,r*sin(t));
    const mix = (a,b,u) => a + (b-a)*u;
    const rgb = n => [n>>16, n>>8 & 255, n & 255];
    const tint = (a,l) => [a[0]*l,a[1]*l,a[2]*l];
    const blend = (a,b,t) => [mix(a[0],b[0],t),mix(a[1],b[1],t),mix(a[2],b[2],t)];
    const time = { value: 0 };
    const skyMist = scene.fog ? scene.fog.color.clone() : new T.Color(0xc6e0f1);
    const mist = { value: skyMist.convertLinearToSRGB() };
    const compact = window.matchMedia('(pointer:coarse)').matches || navigator.hardwareConcurrency <= 4;
    const byte = n => min(255,max(0,n+.5));
    function surface(n) {
      const canvas = document.createElement('canvas');
      canvas.width = n; canvas.height = n;
      return canvas.getContext('2d',{willReadFrequently:n>1024});
    }
    function imageMap(ctx) {
      const map = new T.CanvasTexture(ctx.canvas);
      map.anisotropy = compact ? 2 : 4;
      return map;
    }

    // Shared indexed streams. Bend only outer leaves and grass, never trunks or stone.
    class Paint {
      constructor() {
        this.xyz = []; this.col = []; this.bend = []; this.uv = []; this.ids = [];
      }
      vertex(p,c,w=0,u=0,v=0) {
        this.xyz.push(p.x,p.y,p.z);
        this.col.push(byte(c[0]),byte(c[1]),byte(c[2]));
        this.bend.push(w); this.uv.push(u,v);
        return this.bend.length-1;
      }
      link(a,b,c,d) {
        this.ids.push(a,b,c);
        if (d !== undefined) this.ids.push(a,c,d);
      }
      tri(a,b,c,col,w=0,tip=col) {
        this.link(this.vertex(a,col), this.vertex(b,col), this.vertex(c,tip,w));
      }
      quad(a,b,c,d,col,edge=col,w=0,base=0) {
        this.link(this.vertex(a,col,base),this.vertex(b,col,base),
          this.vertex(c,edge,w),this.vertex(d,edge,w));
      }
      draw(name, map) {
        if (!this.ids.length) return;
        const geo = new T.BufferGeometry();
        geo.setAttribute('position',new T.Float32BufferAttribute(this.xyz,3));
        geo.setAttribute('paint',new T.Uint8BufferAttribute(this.col,3,true));
        geo.setAttribute('bend',new T.Float32BufferAttribute(this.bend,1));
        if (map) geo.setAttribute('uv',new T.Float32BufferAttribute(this.uv,2));
        geo.setIndex(this.ids);
        const mat = new T.ShaderMaterial({
          side:T.DoubleSide,
          uniforms: { clock:time, atmosphere:mist, atlas:{value:map||null} },
          defines: map ? { CARDS:1 } : {},
          vertexShader:`
            attribute vec3 paint;
            attribute float bend;
            varying vec3 color;
            varying vec2 st;
            varying float haze;
            uniform float clock;
            void main() {
              vec3 p = position;
              if (bend > 0.) {
                float wave=sin(clock*1.8+p.x*.71+p.z*.93)+.42*sin(clock*3.1-p.z*1.3+p.y*.8);
                p.xz+=bend*vec2(wave, .35*wave);
                p.y+=bend*.18*wave;
              }
              vec4 eye = modelViewMatrix*vec4(p,1.);
              st=uv;
              color=paint;
              float depth=max(0.,-eye.z);
              haze=1.-exp(-depth*depth*.000144);
              gl_Position=projectionMatrix*eye;
            }`,
          fragmentShader:`
            varying vec3 color;
            varying vec2 st;
            varying float haze;
            uniform vec3 atmosphere;
            #ifdef CARDS
              uniform sampler2D atlas;
            #endif
            void main() {
              vec3 c=color;
              #ifdef CARDS
                vec4 sampleColor=texture2D(atlas,st);
                if(sampleColor.a<.40) discard;
                c*=min(vec3(1.),sampleColor.rgb/max(.4,sampleColor.a));
              #endif
              c=mix(c,atmosphere,haze);
              gl_FragColor=vec4(pow(c,vec3(2.2)),1.);
              #include <colorspace_fragment>
            }`
        });
        const model = new T.Mesh(geo,mat);
        model.name=name; group.add(model);
        this.xyz = this.col = this.bend = this.uv = this.ids = null;
      }
    }
    const ridge = new Paint(), trees = new Paint(), sprays = new Paint(), flowers = new Paint();

    // A warm, uneven limestone causeway. A matched seam grid keeps the joints
    // continuous as the path widens at the steps and softens into beach sand.
    const road = surface(2048);
    road.scale(64,64); road.translate(16,8);
    const wash = (g,x,z,w,h,c,opacity=1) => {
      g.save(); g.translate(x,z); g.scale(w,h);
      const gradient=g.createRadialGradient(0,0,0,0,0,1);
      gradient.addColorStop(0,c); gradient.addColorStop(1,c+'00');
      g.globalAlpha=opacity; g.fillStyle=gradient; g.fillRect(-1,-1,2,2); g.restore();
    };
    function lawn(x,z,w,h) {
      wash(road,x,z,w,h,'#839b57',.96);
      for (let i=0;i<40;i++) {
        const t=random()*tau,r=sqrt(random());
        wash(road,x+w*r*cos(t)*.77,z+h*r*sin(t)*.77,w*between(.08,.34),h*between(.08,.26),
          pick(['#bdc266','#b9ba61','#91a857','#849d52','#82a560','#637f49']),.75);
      }
    }
    function strokedRock(nodes,c) {
      const g=road;
      g.beginPath();
      for(let i=0;i<nodes.length;i++) {
        const a=nodes[i],b=nodes[(i+1)%nodes.length];
        const x=mix(a[0],b[0],.14),z=mix(a[1],b[1],.14);
        if(!i)g.moveTo(x,z);else g.lineTo(x,z);
        g.lineTo(mix(a[0],b[0],.87),mix(a[1],b[1],.87));
      }
      g.closePath(); g.fillStyle=c; g.fill();
    }
    function paving() {
      const g=road;
      const base=g.createLinearGradient(0,-8,0,22);
      base.addColorStop(0,'#f3d594'); base.addColorStop(.21,'#dab777');
      base.addColorStop(.6,'#d4af78'); base.addColorStop(1,'#cfa869');
      g.fillStyle=base; g.fillRect(-16,-8,32,32);
      for(let i=0;i<560;i++)wash(g,between(-16,16),between(-8,24),between(.15,2.2),between(.23,1.35),
        pick(['#a36442','#f7e8ae','#fceaaf','#b17757']),.33);
      for (const s of [-1,1]) {
        for (let n=0;n<12;n++) lawn(s*between(4.3,5.5),-6.6+2.7*n,between(1.45,2.95),between(1.4,2.7));
        for (let n=0;n<6;n++) lawn(s*between(9,14),-5.7+n*5.5,4.7,3.4);
      }
      const stones=['#e4c48e','#dbb785','#dfbc87','#e9cd97','#d6ae78','#e5c594','#eccd9f','#dab57e','#ebc990','#edd4a8'];
      const hz = (x,z) => z+.033*sin(3*x+.61*z)+.055*sin(x+z*.9);
      for(let z=-7.8;z<24;) {
        const next=z+between(.31,.62);
        const middle=.30*sin(z*.66)+.14*cos(z*.9);
        const width=1.63+.44*sin(.45*z+.22)+.82*clamp((z+7)*.49)+.32*cos(.78*z);
        let x=-width-random()-.5;
        while(x<width+1.4) {
          const w=between(.38,1.12), cx=x+w*.5, cz=(z+next)*.5;
          const path=width-abs(cx-middle), side=abs(cz+4.5)<.8 && cx<0;
          const visible=(random()<clamp(.82+path*1.7) || side) && random()<clamp((z+7.8)*.59+.13);
          if(visible) {
            const j=between(-.10,.10),k=between(-.10,.10),inset=between(.008,.023);
            const a=x+inset, b=x+w-inset;
            const p=[[a,hz(a,z)+inset],[b,hz(b,z)+inset],[b+j,hz(b,next)-inset],[a+k,hz(a,next)-inset]];
            g.save(); g.globalAlpha=clamp(.78+path*.52)*between(.78,.98);
            g.translate(.018,.035); strokedRock(p,'#a77e57'); g.translate(-.025,-.044);
            strokedRock(p,'#ffedb5'); g.translate(.01,.024);
            const tone=pick(stones);
            strokedRock(p,tone); g.clip();
            g.globalAlpha=.24;
            for(let l=0;l<4;l++){
              const px=between(a,b),pz=between(z,next);
              strokedRock([[px,pz],[px+between(.045,.42),pz+.025],[px+.06,pz+between(.04,.22)],[px-.07,pz+.048]],
                pick(['#fce8bc','#b48b65','#ead49e']));
            }
            if(random()<.29){
              g.strokeStyle='#97694b'; g.lineWidth=.012; g.beginPath();
              g.moveTo(a,cz);g.lineTo(cx-.09,cz-.037);g.lineTo(cx+.009,cz+.014);g.lineTo(cx+.08,cz-.016);g.stroke();
            }
            g.restore();
          }
          x+=w;
        }
        z=next;
      }
      for (let i=0;i<4200;i++) {
        const x=between(-14,14),z=between(-8,24),r=between(.007,.044);
        g.fillStyle=pick(['#fbeac895','#f0dab086','#875e434a','#9c693c4a']);
        g.beginPath();g.ellipse(x,z,r*1.7,r,random(),0,tau);g.fill();
      }
      for (const side of [-1,1]) {
        for(let i=0;i<18;i++) wash(g,side*between(5.2,7),i*1.43-1,between(2.9,4.3),3.6,'#544355',.20);
      }
      for(let i=0;i<45;i++)wash(g,between(-16,16),-8,between(.5,2.9),between(.15,.62),'#b58761',.34);
    }
    if (!riverBank) paving();
    const shadow=(x,z,w,h,strength=.54)=>wash(road,x,z,w,h,'#302a47',strength);
    function treeShadow(x,z,s) {
      shadow(x,z,.84*s,.65*s,.77);
      shadow(x+.62*s,z+.26*s,1.25*s,.55*s,.40);
      const cx=x+s*1.87,cz=z+s*1.03;
      shadow(cx,cz,2.39*s,1.65*s,.38);
      for(let i=0;i<51;i++) {
        const angle=random()*tau,r=s*sqrt(random());
        shadow(cx+1.85*r*cos(angle),cz+1.36*r*sin(angle),between(.17,.73)*s,between(.14,.64)*s,between(.14,.46));
      }
    }
    // Slopes wrap the lake in a broad arc. Thin sunlit strata and pointed
    // trees provide a scale cue beyond the surface ripples.
    function peak(layer, angle) {
      const a=angle;
      const h1=.5+.23*sin(4*a+1.7*layer)+.14*sin(9*a-.92*layer)+.09*cos(17*a+layer)+.06*sin(33*a+.7);
      const h2=.5+.27*sin(6*a+layer)+.13*sin(14*a+.79*layer)+.08*cos(24*a+layer);
      const gate=1-Math.exp(-((a-.09)**2)*8)*.49;
      if(layer===0)return (8.9+h1*23)*gate;
      if(layer===1)return (5.8+h2*11.9)*gate;
      return (1.3+h1*7.9)*gate;
    }
    function distantTree(base,h,col,pointed) {
      const w=h*(pointed?.12:.31);
      const foot=pt(base.x,base.y-h*.16-.07,base.z);
      const top=add(foot,h*.026,h,0);
      const a=add(foot,-w,h*.27,0), b=add(foot,w,h*.27,0);
      const c=add(foot,w*.12,.12*h,0);
      const dark=tint(col,.8);
      ridge.tri(a,b,foot,dark);
      ridge.tri(a,c,top,col,0,tint(col,1.19));
      ridge.tri(c,b,top,dark,0,col);
      if (!pointed) {
        const highA=add(foot,-w*1.24,.70*h,0),highB=add(foot,w*.94,.76*h,0);
        ridge.tri(a,top,highA,col);
        ridge.tri(b,top,highB,dark);
        ridge.tri(highA,top,add(foot,-w*.66,.92*h,0),tint(col,1.1));
        ridge.tri(highB,top,add(foot,w*.59,.91*h,0),col);
      } else {
        ridge.tri(a,b,add(foot,0,-h*.061,0),dark);
        ridge.tri(add(foot,-w,.58*h,0),add(foot,w,.58*h,0),top,col);
      }
    }
    function mountains() {
      const layers=[
        [90,0x80a8bf,0x99bcca,0x779eb9],
        [65,0x6595a9,0x8eabb2,0x638ca6],
        [49,0x5d8990,0x9eae89,0x497d85]
      ];
      for(let j=0;j<3;j++) {
        const [radius,shade,light,pool]=layers[j];
        let previous;
        const n=210;
        for(let i=0;i<=n;i++) {
          const t=-PI+tau*i/n;
          const radiusAt=radius+3.9*sin(t*4+.7*j)+2.2*cos(t*9+j);
          const high=peak(j,t)+between(-.4,.36);
          const normal=peak(j,t+.032)-peak(j,t-.032);
          const edge=blend(rgb(shade),rgb(light),clamp(.45+normal*.27));
          const row=[];
          for(let k=0;k<=6;k++){
            const r=k/6;
            const u=t+(k===6?0:.022*sin(23*t+r*4))*(1-r);
            const d=radiusAt-(1-r)*(7+3*sin(7*u+j))+between(-.6,.6);
            const h=k===0?-1.5:high*r+between(-.16,.16);
            const p=pt(d*sin(u),h,-d*cos(u)-2);
            const c=blend(rgb(pool),edge,sqrt(r)*between(.67,1.02));
            row.push(ridge.vertex(p,tint(c,between(.94,1.045))));
            if(previous && k>0)ridge.link(previous[k-1],previous[k],row[k],row[k-1]);
          }
          previous=row;
        }
      }
      if (riverBank) return;
      for(const sign of [-1,1]) {
        let last;
        for(let i=0;i<=94;i++) {
          const t=i/94;
          const root=sign*(sign===1?7.5:13);
          const x=root+sign*40*t;
          const z=-38+t*31+6.3*sin(t*6.4+sign*.7)+sin(t*22.6)*1.56;
          const high=(.19+4.4*sin(t*PI)**.56+1.1*sin(t*14)+.44*sin(t*37))*clamp(t*10+.20);
          const p=pt(x,high,z-3.3);
          const color=blend(rgb(0x70915d),rgb(0x456f68),clamp(.55+sin(t*14)*.34));
          const row=[
            ridge.vertex(pt(x,-.4,z),rgb(0x607e79)),
            ridge.vertex(pt(x,.08,z-.12),rgb(0xe5cb9d)),
            ridge.vertex(pt(x,.27+random()*.17,z-.46),rgb(0xc2b28c)),
            ridge.vertex(pt(x,.41+high*.31,z-1.01),rgb(0x8c9d67)),
            ridge.vertex(pt(x,high*.71,z-2.4),tint(color,.87)),
            ridge.vertex(p,tint(color,1.19)),
            ridge.vertex(add(p,0,-high-.35,-12),rgb(0x5b7e6b))
          ];
          if(last)for(let j=1;j<row.length;j++)ridge.link(last[j-1],last[j],row[j],row[j-1]);
          last=row;
          if(t>.018 && random()<.89) {
            distantTree(p,between(.51,2.24),pick([rgb(0x265954),rgb(0x356756),rgb(0x607a4e)]),random()<.49);
            if(random()<.43)distantTree(pt(x,high*.56,z-2.08),between(.46,2.75),rgb(0x396c5d),true);
            for(let k=0;k<4;k++){
              const q=pt(x+between(-.29,.29),.29+high*.29,z-1.02);
              distantTree(q,between(.19,.91),tint(rgb(0x63834c),between(.71,1.11)),false);
            }
          }
        }
      }
    }
    mountains();

    // Crossed brush stamps break up the silhouette of the solid canopies.
    // The lower half of the atlas is painted with groundcover and wild oat tips.
    const stamp=surface(512);
    function leaf(ctx,x,y,u,v,r,c) {
      const dx=u-x,dy=v-y,d=max(.0001,sqrt(dx*dx+dy*dy));
      const a=dy*r/d, b=-dx*r/d;
      ctx.fillStyle=c; ctx.beginPath();ctx.moveTo(x,y);
      ctx.quadraticCurveTo(x+dx*.54+a,y+dy*.54+b,u,v);
      ctx.quadraticCurveTo(x+dx*.46-a,y+dy*.46-b,x,y);ctx.fill();
    }
    const whites=['#ffffff','#f0f0f0','#e0e0e0','#c7c7c7','#b6b6b6'];
    for(let j=0;j<4;j++) {
      stamp.save();
      stamp.translate(256*(j%2),j<2?0:256);
      if(j===1 && riverBank) {
        // Hanging willow sprays, with narrower lanceolate leaves at the tips.
        for(let n=0;n<5;n++) {
          const x=54+n*37, length=between(131,211), drift=between(-15,15);
          stamp.strokeStyle='#bfbfbf';stamp.lineWidth=2.5;
          stamp.beginPath();stamp.moveTo(x,0);
          for(let k=1;k<=12;k++)stamp.lineTo(x+drift*(k/12)+4*sin(k*.6),length*k/12);
          stamp.stroke();
          for(let k=0;k<25;k++) {
            const r=k/25, u=x+drift*r+4*sin(7.2*r), v=r*length;
            const dx=(k%2?1:-1)*between(12,31)*(1-r*.52);
            leaf(stamp,u,v,u+dx,v+between(21,43),between(6,14),pick(whites));
          }
        }
        stamp.restore();
        continue;
      }
      const foliage=j<2;
      const count=foliage?200:55;
      for(let i=0;i<count;i++) {
        const t=random()*tau,r=sqrt(random());
        const x=foliage?128+83*r*cos(t):between(43,214);
        const y=foliage?142+78*r*sin(t):249;
        const u=foliage?x+between(-25,25):x+between(-39,40);
        const v=foliage?y+between(-46,13):between(9,205);
        leaf(stamp,x,y,u,v,foliage?between(6,24):between(4,18),pick(whites));
        if(j===3&&random()<.18){
          stamp.strokeStyle='#fdfdfd';stamp.lineWidth=2;stamp.beginPath();
          stamp.moveTo(x,y);stamp.lineTo(u,v);stamp.stroke();
          stamp.fillStyle='#fff';stamp.beginPath();stamp.ellipse(u,v+8,3,11,0,0,tau);stamp.fill();
        }
      }
      stamp.restore();
    }
    const leaves=imageMap(stamp);
    let spraySequence=0;
    function spray(center,angle,width,height,bottom,top,index,w=.045) {
      const x=cos(angle)*width*.5,z=sin(angle)*width*.5;
      const pendant=index===-1;
      if (riverBank && index===1)index=0;
      if (pendant)index=1;
      const u=(index%2)*.5+.003,v=index<2?.503:.003;
      const v0=add(center,-x,0,-z),v1=add(center,x,0,z);
      const lean=between(-.12,.12);
      // Keep the same seed stream and tree footprints when a save moves
      // between desktop and touch. Thin only the emitted outer foliage.
      if(compact && ++spraySequence%3===0 && !pendant &&
        (index<2 || abs(center.x)>7 || center.z>11)) return;
      const foot=pendant?w:w*.13, head=pendant?w*.16:w;
      const a=sprays.vertex(v0,bottom,foot,u,v);
      const b=sprays.vertex(v1,bottom,foot,u+.494,v);
      const c=sprays.vertex(add(v1,lean,height,0),top,head,u+.494,v+.494);
      const d=sprays.vertex(add(v0,lean,height,0),top,head,u,v+.494);
      sprays.link(a,b,c,d);
    }
    function bark(a,b,r0,r1,light,dark,count=7) {
      const axis=b.clone().sub(a).normalize();
      const basis=axis.clone().cross(abs(axis.x)<.78?pt(1,0,0):pt(0,0,1)).normalize();
      const normal=axis.clone().cross(basis);
      const capA=trees.vertex(a,dark),capB=trees.vertex(b,light);
      a=a.clone().addScaledVector(axis,-r0*.19);
      b=b.clone().addScaledVector(axis,r1*.18);
      let prev;
      for(let i=0;i<=count;i++) {
        const t=i*tau/count, d=basis.clone().multiplyScalar(cos(t)).addScaledVector(normal,sin(t));
        const k=clamp(.48-.55*d.x-.31*d.z+.34*d.y);
        const col=tint(blend(dark,light,k),between(.82,1.10));
        const base=trees.vertex(a.clone().addScaledVector(d,r0),tint(col,.84));
        const end=trees.vertex(b.clone().addScaledVector(d,r1),col);
        if(prev){
          trees.link(prev[0],prev[1],end,base);
          trees.link(capA,prev[0],base);
          trees.link(capB,end,prev[1]);
        }
        prev=[base,end];
      }
    }
    function crown(p,r,h,shaded,sunny,slots,rows,wind) {
      let row;
      for(let i=0;i<=rows;i++){
        const level=i/rows, theta=PI*level;
        const next=[];
        for(let j=0;j<slots;j++){
          const t=j*tau/slots+level*.72;
          const radius=r*sin(theta)*between(.84,1.16);
          const n=radial(p,radius,-cos(theta)*h,t);
          const lit=clamp(level-.22*cos(t)*sin(theta)-.16*sin(t)*sin(theta)+between(-.10,.10));
          next.push(trees.vertex(n,blend(shaded,sunny,lit),wind*level));
        }
        if (row) for(let j=0;j<slots;j++) {
          const k=(j+1)%slots;
          trees.link(row[j],row[k],next[k],next[j]);
        }
        row=next;
      }
    }
    const oliveDark=rgb(0x584534),oliveLight=rgb(0xc89a60);
    function register(x,z,s,r) {
      if(x>-15.6&&x<15.6&&z<18.6&&z>-8.3)colliders.push([x-r,z-r,x+r,z+r]);
      if(abs(x)<19&&z<25)treeShadow(x,z,s);
    }
    function olive(x,z,s,rich=true) {
      register(x,z,s,s*.31);
      const root=pt(x,-.04,z), sign=x<0?-1:1;
      const first=add(root,-.07*sign*s,.78*s,.03*s);
      const split=add(first,.23*sign*s,.65*s,-.11*s);
      bark(root,first,.31*s,.21*s,oliveLight,oliveDark,10);
      bark(first,split,.23*s,.18*s,oliveLight,oliveDark,9);
      if(rich)for(let i=0;i<8;i++) {
        const t=i*tau/8;
        const a=radial(root,s*between(.32,.59),.035,t);
        const b=radial(first,s*.15,between(-.43,.08)*s,t+.7);
        bark(a,b,.061*s,.075*s,oliveLight,oliveDark,4);
      }
      const branches=rich?9:6;
      for(let j=0;j<branches;j++) {
        const angle=j*tau/branches+between(-.24,.24);
        const distance=(j===0?.08:between(.76,1.65))*s;
        const top=radial(split,distance,(j===0?2.41:between(1.04,2.11))*s,angle);
        if(x<0)top.x-=s*.42;
        const elbow=radial(split,distance*.74,.56*s,angle+.17);
        bark(split,elbow,.122*s,.075*s,oliveLight,oliveDark);
        bark(elbow,top,.085*s,.028*s,oliveLight,oliveDark,5);
        const tone=between(.78,1.08);
        const shade=tint(rgb(0x24534a),tone), sun=tint(rgb(0xb2ca6a),tone);
        const r=(rich?between(.77,1.11):1.17)*s,h=between(.63,.86)*s;
        crown(top,r*.87,h*.84,shade,sun,8,4,.028);
        const spraysCount=rich?41:10;
        for(let k=0;k<spraysCount;k++) {
          const u=between(-.94,.93),a=between(0,tau);
          const p=radial(top,r*sqrt(1-u*u),u*h-.27*s,a);
          const d=clamp(.43+u*.53-.16*cos(a)-.12*sin(a));
          spray(p,a+PI*.5+between(-.68,.68),between(.79,1.25)*s,between(.56,.96)*s,
            blend(shade,sun,max(0,d-.27)),blend(shade,sun,min(1,d+.26)),k%2,.069*s);
        }
      }
    }
    function cypress(x,z,s) {
      register(x,z,s*.64,.17*s);
      const p=pt(x,0,z);
      bark(p,add(p,0,1.25*s,0),.133*s,.08*s,oliveLight,oliveDark);
      const h=between(3.75,5.5)*s, r=between(.44,.64)*s, tilt=between(-.18,.18);
      const shade=rgb(0x17473f),sun=rgb(0x6c9a49);
      let row;
      for(let k=0;k<=10;k++){
        const d=k/10, center=add(p,tilt*d*d,d*h+.63*s,0);
        const width=r*[.26,.88,.99,.97,.89,.74,.67,.52,.39,.27,.014][k];
        const next=[];
        for(let i=0;i<9;i++) {
          const a=i*tau/9+d;
          const col=blend(shade,sun,clamp(.24+.37*d-.31*cos(a)-.16*sin(a)+between(-.12,.08)));
          const q=radial(center,width*between(.9,1.14),between(-.075,.075)*s,a);
          next.push(trees.vertex(q,col,.043*d*d));
          if(k!==0 && abs(x)<17) {
            const size=clamp(1-d*.76)*s;
            spray(add(q,0,-size*.23,0),a+PI/2,.61*size,.94*size,col,tint(col,1.24),i%2);
          }
        }
        if(row)for(let i=0;i<9;i++)trees.link(row[i],row[(i+1)%9],next[(i+1)%9],next[i]);
        row=next;
      }
    }
    function palm(x,z,s,lean=.6) {
      register(x,z,s,.27*s);
      const point=t=>pt(x+lean*s*t*t,4.25*s*t,z-.48*s*sin(t*2.8));
      const sunny=rgb(0xd4a264),shade=rgb(0x65432f);
      let last=point(0);
      for(let i=1;i<=24;i++) {
        const t=i/24, next=point(t), r=(.16+.10*(1-t)**3+.05*t**4)*s;
        bark(last,next,r,r*1.12,tint(sunny,between(.75,1.15)),shade,9);
        last=next;
      }
      const p=last;
      for(let j=0;j<24;j++) {
        const a=j*2.4, level=j/24;
        const span=(2.36-1.03*level)*s*between(.79,1.16);
        const up=between(.56,.99)+.54*level, drop=between(1.1,1.6)-2.1*level;
        const color=blend(rgb(0x416a38),rgb(0xb2c956),level+between(-.14,.06));
        const q=t=>radial(p,t*span,(sin(t*PI*.79)*up-t*t*drop)*s,a+.13*t);
        const steps=16;
        for(let k=0;k<steps;k++) {
          const t=k/steps, a0=q(t), b=q((k+1)/steps);
          trees.quad(radial(a0,.033*s,0,a+PI/2),radial(a0,.033*s,0,a-PI/2),
            radial(b,.029*s,0,a-PI/2),radial(b,.029*s,0,a+PI/2),tint(color,1.17),color,.074*t,.07*t);
          if(k===0)continue;
          const size=s*(.13+.34*sin(t*PI))*(j<19?1:.81);
          for(const side of [-1,1]) {
            const tip=radial(b,size*between(.74,1.09),-size*between(.38,.84),a+side*1.14);
            const col=tint(color,between(.79,1.16));
            const elbow=b.clone().lerp(tip,.54); elbow.y+=size*.15;
            const l=radial(elbow,.076*s,0,a),r=radial(elbow,-.065*s,0,a);
            trees.quad(a0,b,l,r,tint(col,.87),col,.078*t,.065*t);
            trees.link(trees.vertex(r,col,.078*t),trees.vertex(l,col,.078*t),trees.vertex(tip,tint(col,1.13),.114*t));
          }
        }
      }
      for(let a=0;a<tau;a+=1.51){
        const fruit=radial(p,.31*s,-.29*s,a);
        crown(fruit,.12*s,.24*s,rgb(0x653a24),rgb(0xcd7919),6,4,.019);
      }
    }
    function rock(x,z,size,base=-.09) {
      const y=base+size*.08;
      const a=rgb(pick([0x856856,0x847566,0x72635c,0x8d7762]));
      const b=rgb(pick([0xe2c596,0xd3b684,0xf0d2a5,0xe7cd9c]));
      const ring=[];
      const center=pt(x,y,z), rise=between(.26,.62)*size;
      for(let j=0;j<6;j++) {
        const t=j*tau/6;
        const foot=radial(center,size*between(.75,1.1),-size*.22,t);
        const rim=radial(center,size*between(.57,.89),rise*between(.72,1.17),t);
        ring.push([foot,rim]);
      }
      for(let j=0;j<6;j++){
        const [a1,b1]=ring[j], [a2,b2]=ring[(j+1)%6];
        const lit=.35-.26*cos(j*tau/6)-.17*sin(j*tau/6);
        trees.quad(a1,a2,b2,b1,a,blend(a,b,lit));
        trees.tri(b1,b2,add(center,0,rise*1.14,0),tint(b,between(.92,1)),0,b);
      }
    }
    function blossom(p,h,kind) {
      const head=add(p,between(-.07,.07),h,between(-.06,.06));
      const sepals=rgb(0x578041), sway=h*.103;
      flowers.quad(add(p,-.008,0,0),add(p,.008,0,0),add(head,.006,0,0),add(head,-.006,0,0),
        rgb(0x346434),sepals,sway);
      const petals=kind===0?5:7, angle=random()*tau;
      const outside=rgb(kind===0?pick([0xff402d,0xff6340,0xee3521]):kind===1?0xfff8dd:0xffca43);
      const inside=rgb(kind===0?0x9e221c:0xeeb34c);
      const r=between(.051,.085)*(kind===0?1:.76);
      for(let i=0;i<petals;i++) {
        const a=angle+i*tau/petals, t=-sin(a)*r*.73;
        const b=radial(head,r,t+r*.35,a);
        const left=radial(b,r*.57,r*.18,a-PI/2);
        const right=radial(b,r*.57,r*.14,a+PI/2);
        flowers.link(flowers.vertex(head,inside,sway),flowers.vertex(left,outside,sway),
          flowers.vertex(radial(b,r*.28,r*.047,a),outside,sway),flowers.vertex(right,outside,sway));
      }
      const heart=add(head,0,r*.29,0);
      for(let i=0;i<5;i++) {
        const gold=rgb(kind===0?0x602128:0xffad21);
        flowers.link(flowers.vertex(radial(heart,r*.28,0,i*tau/5),gold,sway),
          flowers.vertex(radial(heart,r*.28,0,(i+1)*tau/5),gold,sway),
          flowers.vertex(add(heart,0,.018,0),rgb(0xffce56),sway));
      }
    }
    function meadow(x,z,w,d,count,blooms=0,base=0) {
      const fresh=rgb(0x85ad48), sage=rgb(0xcbd665);
      for(let i=0;i<count;i++) {
        const t=random()*tau, r=sqrt(random());
        const p=pt(x+w*r*cos(t),base-.014,z+d*r*sin(t));
        const h=between(.14,.42),a=between(0,PI);
        const bottom=rgb(pick([0x326137,0x497339,0x4a7537])), top=blend(fresh,sage,random());
        const style=random()<.6?2:3;
        for(let k=0;k<2;k++)spray(p,a+k*PI*.5,between(.48,.97),h,bottom,top,style,.064);
      }
      for(let i=0;i<blooms;i++) {
        const angle=random()*tau,r=sqrt(random())*.83;
        const center=pt(x+w*r*cos(angle),base,z+d*r*sin(angle));
        const kind=pick([0,0,1,1,2]);
        for(let j=0;j<3;j++)blossom(radial(center,random()*.23,0,j*2.4),between(.23,.51),kind);
      }
    }

    // The two maps share the small periodic wave field. Its red channel is
    // broad ripples, green is chop, blue is a cellular caustic, alpha is glitter.
    function waveField() {
      const n=256, bytes=new Uint8Array(n*n*4);
      const lut=Float32Array.from({length:64*64},random);
      const value=(u,v,n)=>lut[(floor(u+n)%n)+64*(floor(v+n)%n)];
      const smooth=t=>t*t*(3-2*t);
      function noise(x,y,n) {
        const x0=floor(x),y0=floor(y),u=smooth(x-x0),v=smooth(y-y0);
        return mix(mix(value(x0,y0,n),value(x0+1,y0,n),u),mix(value(x0,y0+1,n),value(x0+1,y0+1,n),u),v);
      }
      for(let j=0;j<n;j++)for(let i=0;i<n;i++){
        const x=i/n, y=j/n, k=(j*n+i)*4;
        const a=noise(x*8,y*8,8), b=noise(x*16,y*16,16), c=noise(x*32,y*32,32);
        const u=x*9+.72*a, v=y*9+.72*b;
        let near=8,far=8;
        for(let l=floor(v)-1;l<=floor(v)+1;l++)for(let m=floor(u)-1;m<=floor(u)+1;m++){
          const dx=m+.14+.72*value(m,l,9)-u,dy=l+.14+.72*value(m+3,l+6,9)-v;
          const q=dx*dx+dy*dy;
          if(q<near){far=near;near=q;}else if(q<far)far=q;
        }
        bytes[k]=255*(a*.62+b*.28+c*.1);
        bytes[k+1]=255*(b*.34+c*.45+.21*noise(x*64,y*64,64));
        bytes[k+2]=255*max(0,1-(sqrt(far)-sqrt(near))*9);
        bytes[k+3]=floor(256*random());
      }
      const field=new T.DataTexture(bytes,n,n);
      field.minFilter=T.LinearMipmapLinearFilter;field.magFilter=T.LinearFilter;
      field.wrapS=field.wrapT=T.RepeatWrapping;
      field.generateMipmaps=true;field.needsUpdate=true;
      return field;
    }
    function water(shore,level,river=false) {
      const waterMaterial=new T.ShaderMaterial({
        uniforms:{clock:time,field:{value:waveField()},atmosphere:mist},
        defines:river?{RIVER:1}:{},
        vertexShader:`
          varying vec3 here;
          void main(){
            vec4 p=modelMatrix*vec4(position,1.);
            here=p.xyz;
            gl_Position=projectionMatrix*viewMatrix*p;
          }`,
        fragmentShader:`
          varying vec3 here;
          uniform float clock;
          uniform sampler2D field;
          uniform vec3 atmosphere;
          void main(){
            vec2 p=here.xz;
            vec3 dir=normalize(here-cameraPosition);
            float d=length(here-cameraPosition);
            float t=clock;
            vec4 a=texture2D(field,p*vec2(.039,.115)+vec2(.007,.012)*t);
            vec4 b=texture2D(field,p*vec2(.065,.198)-vec2(.006,.015)*t+.029*a.r);
            vec4 f=texture2D(field,p*vec2(.118,.375)+vec2(.017,-.033)*t);
            vec4 bottom=texture2D(field,p*.19+vec2(t*.011,.055*a.r));
            float wave=a.r*.50+b.g*.32+f.g*.18;
            #ifdef RIVER
              float edge=-p.y;
              float farEdge=19.+2.1*sin(p.x*.14)+1.35*sin(p.x*.27)+p.y;
              edge=min(edge,farEdge);
              vec3 shallow=vec3(.64,.846,.714);
              vec3 jade=vec3(.164,.733,.665);
              vec3 blue=vec3(.166,.527,.557);
            #else
              float edge=-p.y-8.;
              vec3 shallow=vec3(.65,.925,.807);
              vec3 jade=vec3(.098,.807,.786);
              vec3 blue=vec3(.075,.565,.742);
            #endif
            float shoal=edge+.84*a.r-.43;
            vec3 c=mix(shallow,jade,smoothstep(.02,2.85,shoal));
            c=mix(c,blue,smoothstep(1.85,11.,shoal+wave*2.2));
            c+=vec3(.16,.10,.061)*bottom.b*(.24+.76*b.r)*(1.-smoothstep(1.,5.8,edge));
            c+=vec3(.028,.071,.061)*(wave-.5)*2.55;
            c+=vec3(.11,.095,.067)*smoothstep(.57,.74,wave);
            #ifdef RIVER
              float reflection=1.-smoothstep(.8,8.,farEdge+wave*4.1);
              c=mix(c,vec3(.216,.422,.341),reflection*.71);
              c*=1.-.33*smoothstep(2.7,6.3,abs(p.x)+a.r)*(1.-smoothstep(2.,8.,-p.y));
            #else
              float reflection=smoothstep(18.,49.,d+wave*10.);
              c=mix(c,vec3(.36,.683,.77),reflection);
              float pier=(1.-smoothstep(1.39,2.28,abs(p.x-.36)+a.r*.28))*(1.-smoothstep(14.4,15.65,-p.y));
              c*=mix(vec3(1.),vec3(.4,.69,.71),pier*.86);
            #endif
            // Thin crests retreat over the sand. Each successive breaker
            // gets narrower before it dissolves in deeper water.
            float surf=edge+a.r*.43+.105*sin(p.x*2.1+t)+.084*sin(t*1.82);
            float foam=1.-smoothstep(.19,.395,surf);
            foam+=smoothstep(.49,.66,b.g+.08*a.r)*(1.-smoothstep(.012,.12,abs(surf-.58)));
            foam+=smoothstep(.58,.79,f.r)*(1.-smoothstep(.018,.094,abs(surf-.93)));
            c=mix(c,vec3(.93,.998,.936),clamp(foam,0.,1.)*.87);
            float facing=abs(dir.x+.44+.11*(a.r-.5));
            float path=1.-smoothstep(.035,.32,facing);
            float glint=smoothstep(.617,.705,wave+.045*(f.a-.5))*(.22+.77*path);
            float gleam=smoothstep(.617,.765,b.g)*smoothstep(.53,.76,f.g);
            float line=smoothstep(.58,.74,a.r)*smoothstep(.52,.722,b.g);
            c+=vec3(1.,.918,.673)*(.114*path+glint*.84+gleam*.89+line*.19);
            // Passing pinpoints on the sun path, projected in the plane of the water.
            vec2 tile=p*vec2(.92,1.27);
            vec2 cell=floor(tile);
            vec2 xy=fract(tile)-.5;
            float seed=fract(sin(dot(cell,vec2(39.4,17.9)))*13614.68);
            xy+=vec2(seed-.5,sin(seed*91.))*.33;
            float shine=smoothstep(.79,.994,sin(t*2.6+seed*238.));
            vec2 q=abs(xy)*vec2(5.6,3.);
            float star=1.-smoothstep(.017,.10,min(q.x+.09*q.y,q.y+.105*q.x));
            c+=vec3(1.,.97,.77)*star*shine*step(.52,seed)*(.32+.68*path);
            c=mix(c,atmosphere,smoothstep(32.,106.,d));
            gl_FragColor=vec4(pow(clamp(c,0.,1.),vec3(2.2)),1.);
            #include <colorspace_fragment>
          }`
      });
      const sheet=new T.Mesh(new T.PlaneGeometry(554,274),waterMaterial);
      sheet.name=river?'Jordan · shallow ford':'Galilee · clear water';
      sheet.rotation.x=-PI/2; sheet.position.set(0,level,shore-137);
      group.add(sheet);
    }

    function paintedGround() {
      const detail=road.getImageData(0,0,2048,2048), data=detail.data;
      for(let i=0;i<data.length;i+=4) {
        const v=between(-4.5,4.5);
        data[i]+=v;data[i+1]+=v;data[i+2]+=v;
      }
      road.putImageData(detail,0,0);
      const map=imageMap(road);
      map.colorSpace=T.SRGBColorSpace;
      const plane=new T.Mesh(new T.PlaneGeometry(32,32),new T.MeshBasicMaterial({map}));
      plane.rotation.x=-PI*.5;
      plane.position.set(0,0,8);plane.name='A path in the dust';
      group.add(plane);
      const edge=riverBank?0:-8;
      const outer=new T.Mesh(new T.PlaneGeometry(168,84),new T.MeshBasicMaterial({color:riverBank?0x81934f:0xa89b66}));
      outer.position.set(0,-.026,edge+42);
      outer.rotation.x=-PI*.5;
      group.add(outer);
      if (!riverBank) {
        let previous;
        for(let i=0;i<=122;i++) {
          const x=-41+i*.67;
          const next=[ridge.vertex(pt(x,-.015,-7.96),rgb(0xcaa575)),
            ridge.vertex(pt(x,-.051,-8.05-random()*.13),rgb(0xe7c08b)),
            ridge.vertex(pt(x,-.204,-8.22-random()*.19),rgb(0xae9067))];
          if(previous)for(let k=0;k<2;k++)ridge.link(previous[k],previous[k+1],next[k+1],next[k]);
          previous=next;
        }
      }
    }
    function lakeside() {
      water(-8,-.18);
      // Afternoon shadows of the terrace railing, arches and canopy poles.
      for (let i=0;i<7;i++){
        shadow(-3.13,.48+i*.80,1.14,.92,.31);
        shadow(-2.73,6.18+i*.74,1.61,1.13,.32);
      }
      shadow(4.63,2.96,3.54,2.48,.34);
      shadow(5.03,3.28,3.32,2.49,.29);
      shadow(-6.4,-4.46,2.03,1.38,.42);
      olive(-3.66,-2.41,1.17);
      palm(6.12,-3.05,1.15,.77);
      olive(3.85,9.15,.87);
      olive(-4.67,11.7,.84);
      palm(-10.13,-5.65,.89,-1.08);
      palm(10.18,-4.85,.74,.83);
      for(const side of [-1,1]) {
        for(let j=0;j<5;j++) {
          cypress(side*(10.5+j*1.68),between(-6.7,-2.6),between(.66,1.19));
          cypress(side*between(13.8,19),j*5.04+1,between(.79,1.52));
        }
        for(let j=0;j<5;j++)olive(side*between(18.3,22.4),j*6.45-4,between(.82,1.49),false);
        for(let i=0;i<78;i++) {
          const s=between(.046,.45),x=side*between(2.28,17.4);
          rock(x,between(-8.52,-7.45),s,-.17);
        }
        for(let i=0;i<9;i++) {
          const t=between(1,6.26);
          rock(side*(13+t+between(-1.38,1.38)),-8.41-t,between(.38,1.03),-.19);
        }
        for(let i=0;i<8;i++)meadow(side*between(3.51,4.75),i*2.35+3,.68,1.18,11,2);
        for(let i=0;i<6;i++)meadow(side*between(9,15),between(-6.2,-2),2.48,1.46,14,2);
        for(let i=0;i<7;i++)cypress(i*2.93*side,between(23,26),between(.89,1.66));
      }
      for(const [x,z,w,h,n,b] of [
        [-3.94,-2.75,1.31,.78,49,15],[-5.05,-2.59,1.45,.72,31,9],
        [4.82,-2.67,1.68,.89,46,15],[6.55,-2.96,1.63,1.24,56,8],
        [-3.95,-6.97,1.25,.77,44,7],[3.79,-6.96,1.78,.82,41,9],
        [-3.42,5.19,.92,.52,24,8],[3.56,7.22,.71,1.55,41,12],
        [3.38,10.05,.81,.78,19,7],[-3.61,11.1,.72,.93,25,7]
      ]) meadow(x,z,w,h,n,b);
    }
    if(riverBank)riverBank({road,shadow,lawn,wash,water,meadow,palm,cypress,olive,blossom,
      spray,rock,crown,bark,pt,add,radial,random,between,pick,blend,rgb,tint,trees,flowers,ridge,distantTree});
    else lakeside();
    // A broken belt of low shrubs hides the terrain edges on the return walk.
    for(let i=0;i<122;i++){
      const t=-1.69+i*.028;
      const away=riverBank?16.9:23.6;
      const d=away+2.53*sin(t*5)+1.52*cos(t*11);
      const h=between(1.87,4.44);
      const p=pt(d*sin(t),-.09,d*cos(t));
      const dark=tint(rgb(0x466b4e),between(.74,1.08));
      const light=tint(rgb(0x96ac5b),between(.83,1.14));
      spray(p,-t,between(2.6,4.27),h*.92,dark,light,0);
      spray(add(p,-1.15,.05,-.51),-t+.22,2.72,h*.73,dark,light,0);
      spray(add(p,.81,.09,-.83),-t-.48,1.98,h*.61,dark,light,0);
      spray(add(p,-.57,-.02,-.93),-t,3.15,between(.73,1.2),dark,light,3);
    }
    paintedGround();
    ridge.draw('Distance · mountains and chalk shore');
    trees.draw('Trunks, branches and crowns');
    flowers.draw('Poppies and wild daisies');
    sprays.draw('Olives and spring grass',leaves);
    return seconds => { time.value=seconds; };
  };
}());
