/* Water sequences are built from scene geometry. A single clock advances the
 * moving boat, the settling cast net and the wave pulse on each cork float. */
(function(){
 const T=THREE, tau=Math.PI*2;
 // One small tapered silver fish with a forked tail. Instance the same
 // painted surface across the shoal so the whole catch is one draw call.
 function silverFish(){
  const points=[],colors=[],indices=[],c=new T.Color();
  function vertex(x,y,z,color){points.push(x,y,z);c.setHex(color);colors.push(c.r,c.g,c.b)}
  const rings=[[-.85,.19],[-.55,.51],[.03,1],[.48,.86],[.78,.53],[.95,.08]];
  for(let r=0;r<rings.length;r++){
   const [x,h]=rings[r];
   for(let k=0;k<10;k++){
    const y=Math.cos(k*tau/10),z=Math.sin(k*tau/10);
    vertex(x,y*h,z*h,y>.6?0x21506b:y>.1?0x61a3b6:y>-.6?0xc1e4eb:0xffe5ad);
    if(r){
     const a=r*10+k,b=r*10+(k+1)%10;
     indices.push(a,b,a-10,b,b-10,a-10)
    }
   }
  }
  for(const s of [-1,1]){
   let i=points.length/3;
   vertex(-.70,.18*s,0,0x355e7c);vertex(-1.36,1.06*s,.05,0xe4bd70);
   vertex(-1.19,0,0,0x7495a5);vertex(-.70,0,0,0x3b7491);
   indices.push(i,i+1,i+2,i,i+2,i+3);
   i+=4;
   vertex(-.29,.88*s,0,0x446181);vertex(-.46,1.49*s,0,0xf1bd73);vertex(.17,.9*s,0,0x5c98a9);
   indices.push(i,i+1,i+2)
  }
  const g=new T.BufferGeometry();
  g.setAttribute('position',new T.Float32BufferAttribute(points,3));g.setAttribute('color',new T.Float32BufferAttribute(colors,3));
  g.setIndex(indices);g.computeVertexNormals();return g
 }
 const cap=n=>Math.max(0,Math.min(1,n)),ease=n=>cap(n)*cap(n)*(3-2*cap(n));
 function disposable(group){
  group.removeFromParent();const materials=new Set();
  group.traverse(o=>{o.geometry?.dispose();if(o.material)materials.add(o.material)});
  for(const m of materials){m.map?.dispose();m.dispose()}
 }
 function spray(count,radius,height){
  const pts=[];
  for(let i=0;i<count;i++){
   const theta=tau*Math.random(),r=Math.sqrt(Math.random())*radius;
   pts.push(r*Math.sin(theta),Math.random()*height,r*Math.cos(theta))
  }
  const shape=new T.BufferGeometry();shape.setAttribute('position',new T.Float32BufferAttribute(pts,3));
  return new T.Points(shape,new T.PointsMaterial({color:0xffecae,size:.043,depthWrite:false,transparent:true,blending:T.AdditiveBlending}));
 }
 function ripple(radius){
  const r=new T.Mesh(new T.RingGeometry(radius-.025,radius,86),new T.MeshBasicMaterial({color:0xfff9d7,transparent:true,depthWrite:false,side:T.DoubleSide}));
  r.rotation.x=-Math.PI/2;return r
 }
 window.makeDescent=function(scene,p){
  const g=new T.Group();scene.add(g);g.position.set(p.x,.17,p.z-2.2);
  const beams=new T.Group();g.add(beams);
  for(let i=0;i<12;i++){
   const ray=new T.Mesh(new T.CylinderGeometry(.08,.24,14,12,1,true),
    new T.MeshBasicMaterial({color:0xffe68d,transparent:true,opacity:.115,depthWrite:false,blending:T.AdditiveBlending}));
   ray.position.set(i*.23-1.35,5,Math.sin(i*7)*.4);ray.rotation.z=-.19+.02*Math.sin(i);
   beams.add(ray)
  }
  const lights=spray(255,2.35,5);g.add(lights);const ripples=[ripple(1),ripple(1.04),ripple(1.1)];
  ripples.forEach(r=>g.add(r));
  const dove=new T.Group();g.add(dove);
  const white=new T.MeshBasicMaterial({color:0xfffdeb}),cream=new T.MeshBasicMaterial({color:0xffe197});
  function round(parent,x,y,z,a,b,c,mat){
   const o=new T.Mesh(new T.SphereGeometry(1,14,10),mat);o.scale.set(a,b,c);o.position.set(x,y,z);parent.add(o);return o
  }
  round(dove,0,0,0,.074,.105,.168,white);
  round(dove,0,.082,.105,.059,.061,.071,white);
  round(dove,0,.076,.168,.017,.013,.028,cream);
  const wings=[-1,1].map(sign=>{
   const w=new T.Group();dove.add(w);
   for(let i=0;i<10;i++){
    const f=round(w,sign*(.163+i*.014),.025,.12-i*.032,.23-.009*i,.014,.033,i===9?cream:white);
    f.rotation.y=sign*(-.31+i*.092);f.rotation.z=sign*i*.022;
   }
   return w
  });
  const key=new T.PointLight(0xffe2a9,4,5);dove.add(key);
  return {draw(t){
    const k=ease((t-.1)/1.8);lights.rotation.y=t*.55;lights.position.y=t*.26-.4;
    beams.children.forEach((b,i)=>b.material.opacity=k*(.06+Math.sin(i*4+t)*.032));
    dove.position.set(Math.sin(t*1.7)*.24,4.5-k*2.22+.09*Math.sin(t*4),.05);
    dove.rotation.y=Math.sin(t*.95)*.47;
    wings.forEach((w,j)=>w.rotation.z=(1-j*2)*(.27+.73*Math.sin(t*11)));
    ripples.forEach((r,i)=>{const life=(i/3+t*.6)%1;r.scale.setScalar(.12+2*life);r.material.opacity=(1-life)*.68})
   },dispose(){disposable(g)}}
 };
 window.makeVoyage=function(scene){
  const fleet=new T.Group(),boat=createSkiff();scene.add(fleet);fleet.add(boat);
  const cast=new T.Group();fleet.add(cast);
  const mesh=new T.Group();cast.add(mesh);
  const strands=[];
  const sample=(v,a)=>[Math.sin(a)*v,-.48*(1-v*v),Math.cos(a)*v];
  for(let j=0;j<12;j++){
   const u=.09+j*.078;
   for(let i=0;i<32;i++)for(const sign of [-1,1]){
    const a=tau/32*(i+(j%2)*.5);
    strands.push(...sample(u,a),...sample(u+.078,a+sign*Math.PI/32))
   }
  }
  const lines=new T.BufferGeometry();lines.setAttribute('position',new T.Float32BufferAttribute(strands,3));
  mesh.add(new T.LineSegments(lines,new T.LineBasicMaterial({color:0xf2dda6,transparent:true,opacity:.84})));
  const corkGeo=new T.SphereGeometry(.032,9,7),corkMat=new T.MeshStandardMaterial({color:0xf4a93e});
  for(let k=0;k<24;k++){
   const float=new T.Mesh(corkGeo,corkMat);float.position.fromArray(sample(1,k*tau/24));mesh.add(float)
  }
  const ring=ripple(1.03);cast.add(ring);
  const fish=new T.InstancedMesh(silverFish(),new T.MeshStandardMaterial({vertexColors:true,side:T.DoubleSide,metalness:.06,roughness:.28}),46);
  cast.add(fish);fish.frustumCulled=false;
  const dummy=new T.Object3D();
  const foam=spray(100,1.38,1.1);cast.add(foam);cast.visible=false;
  return {draw(cam,t,castTime,pulls){
   const dist=ease(t/4.5);
   fleet.position.set(0,0,-17.8-9.2*dist);boat.rotation.z=.024*Math.sin(t*1.53);boat.position.y=.031*Math.sin(t*2);
   // Follow the landing net over the port rail, keeping it above the timing bar.
   const lean=ease((castTime+.08)/1.12);
   cam.position.set(Math.sin(t*.9)*.045-.68*lean,1.78+boat.position.y+.35*lean,fleet.position.z+.53-.76*lean);
   cam.rotation.set(-.139-.47*lean,.10+.37*lean,.011*Math.sin(t*1.53),'YXZ');
   if(castTime<0)return;
   cast.visible=true;
   const f=cap(castTime/.93);
   cast.position.set(-.33-f*2.44,-.084,-.95-f*3.55+pulls*.29);
   mesh.position.y=(1-f)*1.23+Math.sin(f*Math.PI)*1.35+(f>=1?.026*Math.sin(t*3.4):0);
   mesh.scale.set(.12+1.45*f-pulls*.125,.28+f*.21,.25+f*1.24-pulls*.12);mesh.rotation.y=f*3.7+t*.16;
   ring.visible=f>=1;ring.scale.setScalar(1.52+((castTime-1)*.69)%1);ring.material.opacity=.7*(1-((castTime-1)*.69)%1);
   fish.visible=foam.visible=f===1;foam.rotation.y=.6*t;
   for(let i=0;i<46;i++){
    const a=i*2.4+t*.32, r=.17+.084*(i%13), pulse=(t*1.1+i*.381)%1;
    dummy.position.set(Math.cos(a)*r,Math.sin(pulse*Math.PI)*(.3+.12*pulls)-.28+.05*Math.sin(6*t+i),Math.sin(a)*r);
    dummy.rotation.set(0,-a+1.4,1.55-pulse*2.9);dummy.scale.set(.19,.057,.036);dummy.updateMatrix();
    fish.setMatrixAt(i,dummy.matrix)
   }
   fish.instanceMatrix.needsUpdate=true;foam.scale.y=.22+.19*pulls;
  },dispose(){
   // The harbour still uses the skiff's materials and maps after disembarkation.
   boat.removeFromParent();
   boat.traverse(o=>o.geometry?.dispose());
   disposable(fleet)
  }}
 };
})();
