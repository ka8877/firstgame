/* Jordan, late spring. The ground stays level through the ford, with the water
 * rising twelve centimetres over the feet as the traveler steps into the river. */
function buildRiver(scene, colliders) {
  'use strict';
  return buildLand(scene,colliders,art => {
    const {road,shadow,lawn,wash,water,meadow,palm,cypress,olive,spray,rock,crown,bark,
      pt,add,radial,random,between,pick,blend,rgb,tint,trees,flowers,ridge,distantTree}=art;
    const {PI,cos,sin,abs,sqrt}=Math, tau=2*PI;
    const opposite=x=>-19-2.1*sin(.14*x)-1.35*sin(.27*x);

    // Pale shallows and a meandering trail between two stands of reeds.
    const sand=road.createLinearGradient(0,0,0,11);
    sand.addColorStop(0,'#f4d891'); sand.addColorStop(.39,'#debd76');sand.addColorStop(1,'#aaac5e');
    road.fillStyle=sand; road.fillRect(-16,-8,32,32);
    for(let i=0;i<19;i++) {
      const x=.22+.53*sin(i*.47);
      wash(road,x,i*.67,between(1.6,3.8),between(1,2.5),'#f5d698',.64);
    }
    for(const s of [-1,1])for(let i=0;i<13;i++) {
      lawn(s*between(4,6),i*1.37,between(3.4,4.65),2.71);
      lawn(s*between(8.1,13),i*1.67,9.8,4.4);
    }
    for(let i=0;i<26;i++) {
      const z=i*.43;
      wash(road,.33*sin(z),z,between(1.61,2.48),1.57,'#edd597',.53);
    }
    for(let i=0;i<2800;i++){
      const x=between(-9.5,9.5),z=between(.06,12.3),r=between(.006,.051);
      road.fillStyle=pick(['#fce6b1a0','#7c694840','#89634177','#faedc497']);
      road.beginPath();road.ellipse(x,z,r*(1+random()),r*.53,between(-.4,.4),0,tau);road.fill();
    }
    water(0,.12,true);

    // The bank bends back away from the viewer. All vegetation touches the
    // same low chalk shelf, so the surface of the river stays visible.
    let last;
    for(let i=0;i<=186;i++){
      const x=(i-93)*.56,z=opposite(x);
      const pt0=pt(x,.18+random()*.03,z);
      const hill=.58+.25*sin(x*.33)+.16*sin(.72*x);
      const row=[
        ridge.vertex(add(pt0,0,-.41,.56),rgb(0x667945)),
        ridge.vertex(pt0,rgb(0xebd795)),
        ridge.vertex(add(pt0,0,.04,-.58),rgb(0xd5c786)),
        ridge.vertex(add(pt0,0,.28,-1.2),rgb(0x8cac50)),
        ridge.vertex(add(pt0,0,hill,-3),rgb(0x719354)),
        ridge.vertex(add(pt0,0,hill*.5,-12),rgb(0x719454))
      ];
      if(last)for(let j=1;j<row.length;j++)ridge.link(last[j-1],last[j],row[j],row[j-1]);
      last=row;
      const opening=.28+.72*(1-Math.exp(-((x+.38)**2)*.038));
      const tall=between(2.6,5.3)*opening;
      const p=add(pt0,0,hill,-4.3);
      const distant=tint(rgb(0x547e6e),between(.89,1.04));
      if(i%3===0 && abs(x)>1.7)distantTree(add(p,0,0,-2.72),tall*1.14,distant,true);
      if(abs(x)<23){
        if(i%4===1) {
          const top=add(p,0,tall*.66,0);
          const width=tall*.38;
          const low=tint(rgb(0x3c685b),between(.88,1.14));
          const bright=tint(rgb(0x92b76b),between(.77,1.06));
          bark(p,top,.11,.04,rgb(0xa18458),rgb(0x544735),5);
          crown(top,width,tall*.24,low,bright,7,3,.021);
          for(let k=0;k<14;k++) {
            const foliage=radial(top,width*.91,between(-.74,.02)*width,k*2.4);
            spray(foliage,between(-.67,.67),width*between(1.1,1.66),width*between(.95,1.52),low,bright,0,.055);
          }
        }
        for(let j=0;j<2;j++) {
          const col=tint(rgb(0x8caa53),between(.86,1.18));
          spray(add(pt0,between(-.27,.27),.11,-1.49),between(-.56,.56),1.72,between(.56,1.19),rgb(0x436343),col,0);
        }
      } else distantTree(p,tall,distant,false);
      if (i%3===0)rock(x,z+.18,between(.27,.86),.088);
    }

    function reeds(x,z,w,d,count,height=1) {
      const green=rgb(0x427d42), tip=rgb(0xb6c85d);
      for(let n=0;n<count;n++) {
        const t=random()*tau, r=sqrt(random());
        const foot=pt(x+r*w*cos(t),z<0?.098:-.03,z+r*d*sin(t));
        const h=between(.44,1.07)*height;
        spray(foot,t,.28+h*.41,h*.78,green,tip,3,.11);
        for(let j=0;j<7;j++) {
          const a=tau*j/7,blade=between(.34,1)*h;
          const knee=radial(foot,blade*.17,blade*.55,a);
          const size=.037*height;
          const left=radial(knee,size,0,a+PI*.5),right=radial(knee,-size,0,a+PI*.5);
          const point=radial(foot,between(.14,.48)*blade,blade,a);
          const col=blend(green,tip,random());
          flowers.quad(radial(foot,size*.3,0,a+PI*.5),radial(foot,-size*.3,0,a+PI*.5),right,left,green,col,.029);
          flowers.link(flowers.vertex(left,col,.029),flowers.vertex(right,col,.029),flowers.vertex(point,tip,.064));
        }
        if(n%4===1){
          const top=add(foot,.05,h+.1,.017);
          bark(foot,top,.012,.009,tip,green,3);
          bark(add(top,0,-.03,0),add(top,.01,.17,0),.025,.017,rgb(0xb77939),rgb(0x835025),4);
        }
      }
    }
    function willow(x,z,s) {
      const root=pt(x,0,z),sign=x<0?-1:1;
      const hinge=add(root,.22*s*sign,1.45*s,.2);
      const fork=add(hinge,-.35*s*sign,1.02*s,-.15);
      const light=rgb(0xb48651),dark=rgb(0x523c2c);
      colliders.push([x-.42*s,z-.46*s,x+.42*s,z+.46*s]);
      shadow(x,z,1.56*s,.92*s,.75);
      shadow(x+.8*s,z+.83*s,3.2*s,1.71*s,.64);
      for(let i=0;i<68;i++) {
        const a=random()*tau,l=between(.7,3.3)*s;
        shadow(x+s+l*cos(a),z+s+l*.69*sin(a),between(.31,.88)*s,between(.17,.57)*s,.34);
      }
      bark(root,hinge,.49*s,.28*s,light,dark,11);
      bark(hinge,fork,.31*s,.23*s,light,dark,9);
      for(let i=0;i<8;i++){
        const a=i*tau/8;
        bark(radial(root,.84*s,.017,a),radial(hinge,.17*s,-.51*s,a+.42),.069*s,.114*s,light,dark,6);
      }
      for(let j=0;j<11;j++) {
        const angle=j*2.4;
        const elbow=radial(fork,between(.83,1.53)*s,between(.12,.73)*s,angle);
        const tip=radial(elbow,between(.27,1.34)*s,between(.66,1.18)*s,angle+.33);
        const r=between(1.25,1.71)*s;
        bark(fork,elbow,.19*s,.13*s,light,dark);
        bark(elbow,tip,.13*s,.055*s,light,dark);
        const low=rgb(0x275d46),high=tint(rgb(0xbece5a),between(.82,1.1));
        crown(tip,r*.77,.71*s,low,high,9,5,.036);
        for(let k=0;k<46;k++) {
          const t=k*2.40,u=between(-.9,.87);
          const leafRoot=radial(tip,r*sqrt(1-u*u),(.99*u-.55)*s,t);
          const pale=blend(low,high,between(.19,.5)+.33*u);
          const width=between(1.08,1.66)*s;
          spray(leafRoot,t+PI*.5,width,s,low,pale,0,.069);
          if(k%3!==0 || leafRoot.z>2.1)continue;
          // Keep the open ford framed between the crowns in both camera modes.
          const clearance=Math.min(1,Math.max(.16,(abs(leafRoot.x)-1.15)*.72));
          const length=between(1.15,2.13)*s*clearance;
          const end=add(leafRoot,0,-length*.91,0);
          spray(end,t+PI*.5,between(.56,1.18)*s,length,tint(pale,1.46),low,-1,.135);
        }
      }
    }

    willow(-4.41,1.22,1.17);
    willow(5.83,.92,1.22);
    olive(-5.42,7.27,1.19);
    olive(5.41,8.61,1.23);
    palm(3.55,-1.39,1.02,.67);
    palm(-7.38,4.65,1.42,-.27);
    for(const sign of [-1,1]) {
      for(let i=0;i<11;i++) {
        cypress(sign*between(8.47,14.61),i*1.73-1.6,between(.71,1.37));
        meadow(sign*between(3.74,7.87),i+1,1.85,1.07,26,5);
      }
      for(let i=0;i<6;i++)olive((i+.43)*3.56*sign,between(13.2,18.43),between(.71,1.35),false);
      for(let i=0;i<27;i++) {
        const x=sign*between(2.3,12),z=between(-1.92,.7),s=between(.15,.51);
        rock(x,z,s,z>0?-.066:.048);
        if(z>0)shadow(x,z,s*1.47,s*1.14);
      }
      for(let i=0;i<7;i++) {
        const x=sign*(i+.4)*2.29;
        reeds(x,opposite(x)+.08,1.24,.21,9,.83);
      }
      reeds(sign*4.51,-.68,1.84,.91,33,1.31);
      reeds(sign*7.35,-.95,1.84,.86,37,1.75);
      meadow(sign*2.63,2.33,.88,1.99,49,16);
      meadow(sign*3.74,.74,1.16,.46,41,11);
      for(let i=0;i<6;i++)meadow(sign*between(1.93,2.62),i*.91+4.13,.79,.69,23,5);
    }
    for(let i=0;i<8;i++) {
      const x=-1.04-.48*i-.15*sin(i);
      const z=.18-.78*i;
      const r=between(.34,.48);
      rock(x,z,r,z>.04?-.091:.11);
      if(i<2)shadow(x,z,.65,.47,.74);
    }
    reeds(-2.47,-2.51,.64,.33,11,.71);
    for(let i=0;i<46;i++) {
      const x=between(-2.2,2.2),z=between(.06,4.51);
      const size=between(.026,.113);
      shadow(x+.17*size,z+.19*size,size*1.54,size*1.17,.62);
      rock(x,z,size,-.021);
    }
  });
}
