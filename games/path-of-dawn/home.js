// This set shares the Galilee construction kit and textile swatches with town.js.
function buildHome(scene, colliders) {
  return galileeQuarter(scene, colliders, kit => {
    const {T,PI,tau,rand,pick,frame,solid,contact,face,box,rod,
      limestone,blocks,wood,pigment,linen,batch,gold,dark,cedar,ochre,stone,pale,ivory,honey,
      teal,blue,clay,green,glaze,vessel,leaf,sprig,planter,vine,arch,entry,roof,prayerRug}=kit;
    const {sin,cos,abs}=Math;

    // Stagger the flagstones, cutting corners and varying the tone of each tile.
    function court() {
      box(0,-.131,1,13.1,.22,16,0xac876a,limestone);
      for(let row=0;row<22;row++) {
        const z=-6.891+row*.714;
        let x=-6.56;
        while(x<6.294) {
          const w=Math.min(6.553-x,.752+rand()*.71);
          const a=x+.008,b=x+w-.008,c=z+.007,d=z+.706,s=.026+rand()*.045;
          const points=[[a+s,c],[b-s,c],[b,c+s],[b,d-s],[b-s,d],[a+s,d],[a,d-s],[a,c+s]];
          face(limestone,pick([0xe4c49a,0xe6c6a3,0xedceaa,0xdcbc94,0xe7c79e,0xf1d4ac]),
            points.map(([u,v])=>[u,0,v]),.93+.092*rand());
          x+=w;
        }
      }
      const point=(r,a)=>[r*cos(a),.003,r*sin(a)+1.01];
      for (let i=0;i<64;i++) {
        const a=tau*i/64,b=tau*(i+.96)/64;
        for(const [r,w,tint] of [[1.47,.025,clay],[1.517,.085,teal],[1.63,.027,clay]]) {
          face(limestone,tint,[point(r,a),point(r+w,a),point(r+w,b),point(r,b)],.83);
        }
        if(!(i%4)) {
          const t=(a+b)*.5;
          face(pigment,0xc18855,[point(1.45,t),point(1.335,t+.047),
            point(1.205,t),point(1.335,t-.047)]);
        }
      }
    }

    function frontGate() {
      frame(0,-5.027,PI);
      for(const s of [-1,1]) {
        const x=s*1.956;
        solid(s*4.029,0,4.78,.692);
        box(s*4.356,.573,0,4.26,1.168,.5,0xe6c293,blocks,.047);
        box(s*4.356,1.172,0,4.369,.16,.642,pale,limestone,.029);
        box(x,.237,0,.817,.478,.811,stone,blocks,.037);
        box(x,.475,0,.882,.142,.835,pale,limestone,.022);
        box(x,1.236,0,.648,1.441,.644,ivory,blocks,.037);
        box(x,1.995,0,.81,.156,.811,honey,limestone,.018);
        box(x,2.134,0,.845,.14,.834,pale,limestone,.024);
        box(x,1.253,-.339,.142,1.397,.032,teal);
        for(const y of [.773,1.238,1.701]) {
          const pt=(a,b)=>[x+a,y+b,-.361];
          face(pigment,gold,[pt(0,.137),pt(.062,0),pt(0,-.137),pt(-.062,0)]);
        }
        for(let i=0;i<7;i++) {
          const q=i*.19,a=1.93+.61*i;
          sprig(s*a,1.257,-.083,.18+.047*cos(q),i%3!==0);
        }
        // A low mixed border beside the steps.
        box(s*3.32,.19,-.697,1.818,.397,.825,stone,blocks,.03);
        box(s*3.32,.385,-.697,1.905,.112,.916,ivory,limestone,.012);
        box(s*3.32,.449,-.697,1.735,.023,.748,0x69402b,limestone);
        solid(s*3.32,-.697,1.905,.916);
        for(let j=0;j<16;j++)sprig(s*(2.535+rand()*1.54),.46,-.982+rand()*.54,.213+rand()*.203,rand()>.22);
      }
      arch(0,2.209,-.367,1.64,.54,.721,19,true);
      // These two climbing stems follow the extrados with visible woody runners.
      for (const side of [-1,1]) {
        const spot=a=>[side*cos(a)*2.14,2.209+sin(a)*2.14,-.407];
        let prev=[side*2.262,.45,-.471];
        for(let j=0;j<26;j++) {
          const a=j<12?0:(j-12)*.076;
          const p=j<12?[side*(2.208+.067*sin(j*.72)),.54+j*.135,-.449]:spot(a);
          rod(prev,p,.021,cedar,wood,4);
          sprig(...p,.141+rand()*.127,rand()>.27);
          prev=p;
        }
      }
      for(let j=0;j<6;j++) {
        const y=-.089-j*.165,z=1.762+j*.372;
        box(0,y,z,3.462,.173,.394,stone,blocks);
        box(0,y+.062,z,3.493,.062,.425,ivory);
      }
    }
    function sideHouse(s) {
      frame(s*5.231,1.246,-s*PI/2);
      solid(0,1.75,13.2,3.5);
      const tint=s<0?0xffe6be:0xf7d79f;
      box(0,1.877,1.753,13.2,3.878,3.53,tint,limestone);
      box(0,.349,1.741,13.32,.728,3.688,honey,blocks);
      box(0,.74,1.741,13.36,.088,3.723,ivory);
      box(0,3.449,1.762,13.35,.227,3.74,stone,blocks);
      box(0,3.635,1.762,13.441,.154,3.893,pale);
      for(const x of [-6.366,6.366]) {
        for(let j=0;j<9;j++)box(x,.205+j*.404,.118,.55,.397,.568,pick([pale,stone,ivory]),limestone,.021);
      }
      entry(s<0?2.864:-3.153,0,.701,true,s<0?teal:cedar);
      for(const x of (s<0 ? [-4.548,-1.692,.47,5.012] : [-5.101,-1.008,1.864,4.712])) {
        entry(x,1.421,.437,false,s<0?teal:blue);
      }
      for(let x=-6.162;x<6.4;x+=.529)box(x,3.776,-.245,.114,.164,.963,cedar,wood);
      roof(0,3.945,1.764,13.93,5.212,s<0?0xdb7a4c:0xc66338);
      vine(s<0?-4.916:4.756,3.797,-.633,2.77,1.796);
      vine(s<0?2.92:-3.193,3.762,-.552,1.93,.928);
    }
    function rearWall() {
      frame(0,7.818);
      solid(0,.38,10.461,.862);
      box(0,2.041,.482,10.788,4.096,1.204,0xf1d8af,blocks);
      box(0,3.998,.42,10.85,.228,1.387,pale,limestone,.031);
      box(0,2.962,-.202,10.79,.159,.29,honey);
      for(const s of [-1,1]) {
        entry(s*3.175,1.262,.486,false,blue);
        planter(s*4.02,.006,-.845,.781,teal);
        solid(s*4.02,-.845,.712,.737);
      }
      entry(0,0,.816,true,teal);
      vine(0,4.128,-.374,5.462,.905);
      roof(0,4.165,.657,11.081,2.526,clay);
    }
    function table(x,z,w,d) {
      solid(x,z,w,d);
      for(const s of [-1,1]) {
        const a=x+s*(w*.5-.14);
        for(const t of [-1,1]) {
          const b=z+t*(d*.5-.11);
          box(a,.398,b,.116,.792,.118,cedar,wood,.018);
          box(a,.077,b,.134,.149,.136,ochre,wood,.014);
          contact(a,0,b,.253,.245);
        }
        box(a,.24,z,.112,.138,d-.122,ochre,wood);
        box(x,.703,z+s*(d*.5-.091),w-.137,.168,.084,cedar,wood);
      }
      box(x,.292,z,w-.212,.103,.089,cedar,wood);
      for(let j=0;j<4;j++)box(x,.796,z+d*(j-1.5)/4,w,.094,d*.25-.004,
        pick([0xb07444,0xb47849,0xbb7a49,0xbf8556]),wood,.009);
    }
    function scroll(x,z,length,open=false) {
      const y=.843;
      for(const s of (open?[-1,1]:[1])) {
        const b=z+(open?.209*s:0);
        rod([x-length/2,y+.043,b],[x+length/2,y+.043,b],.044,pale,limestone,12);
        for(const t of [-1,1]) {
          const a=x+t*length*.5;
          rod([a,y+.043,b],[a+t*.061,y+.043,b],.023,cedar);
          rod([a,y+.043,b],[a+t*.018,y+.043,b],.036,gold,pigment);
        }
      }
      if(open) {
        box(x,y+.012,z,length,.013,.423,pale);
        for(let j=0;j<7;j++)
          box(x,y+.02,z-.134+j*.042,.23+rand()*.133,.003,.008,0x875935,wood);
      } else rod([x-.018,y+.043,z],[x+.018,y+.043,z],.047,clay,pigment,10);
    }
    function worktables() {
      frame();
      table(-3.435,1,2.31,.987);
      scroll(-3.359,1.02,.476,true);
      scroll(-3.91,1.339,.536);
      vessel(-4.102,.843,.839,.505,teal);
      vessel(-3.773,.843,.916,.227,clay,1);
      // Keep the right side of this table free for the interactive bread.
      planter(-4.271,.012,1.978,.633,clay);solid(-4.271,1.978,.578,.584);
      vessel(-3.708,.01,1.831,.611,teal);solid(-3.708,1.831,.443,.453);
      frame(3.488,1.104,-PI*.5);
      table(0,0,2.494,1.152);
      for(let j=0;j<3;j++)box(-.237+j*.074,.889+j*.089,.231,1.734,.085,.216,ochre,wood,.013);
      for(let j=0;j<5;j++) {
        const a=-.717+j*.19;
        rod([a,.886,-.136],[a+.062,.886,.094],.034,cedar);
        rod([a,.886,-.136],[a-.047,.886,-.334],.018,stone,pigment,5);
      }
      box(.727,.929,-.158,.194,.172,.328,cedar,wood,.025);
      rod([.727,.938,-.165],[1.118,.938,-.226],.031,ochre);
      for(let j=0;j<4;j++){
        const h=1.671+rand()*.592, x=-.756+j*.35;
        box(x,h*.5,.998,.282,h,.135,pick([cedar,ochre,0x9d5a34]),wood,.013);
      }
      for(const y of [.45,1.32])box(-.234,y,.907,1.53,.108,.092,cedar,wood);
      for(const x of [-1.014,.566])box(x,.719,.926,.089,1.438,.295,cedar,wood,.016);
      solid(-.222,.998,1.392,.189);
      vessel(1.601,0,.343,.882,clay);
      vessel(1.62,0,-.152,.536,blue);
      solid(1.612,.12,.588,1.037);
    }
    function oliveLeaves() {
      const c=document.createElement('canvas');
      c.width=c.height=256;
      const p=c.getContext('2d');
      function oval(x,y,a,r,w,tint) {
        p.save(); p.translate(x,y); p.rotate(a); p.fillStyle=tint; p.beginPath();
        p.moveTo(-r,0); p.quadraticCurveTo(-.16*r,w,r,0);
        p.quadraticCurveTo(.23*r,-w,-r,0);p.fill();p.restore();
      }
      for(let i=0;i<40;i++) {
        const a=rand()*tau, r=21+rand()*78, dx=cos(a),dy=sin(a);
        const x=128+r*dx,y=128+r*dy;
        p.strokeStyle='#8c7749';p.lineWidth=1.42;
        p.beginPath();p.moveTo(128,128);p.lineTo(x,y);p.stroke();
        for(let j=0;j<14;j++) {
          const u=.31+j*.049;
          const angle=a+(.38+rand()*.67)*(j%2?1:-1),scale=6+rand()*7;
          const tint=pick(j<8?['#839263','#96ae70','#abb971','#849951']:['#cde887','#cce397','#e6eeaf','#f6eeae']);
          oval(128+u*r*dx+cos(angle)*7,128+u*r*dy+sin(angle)*7,angle,scale,4+rand()*4,tint);
        }
      }
      const map=new T.CanvasTexture(c);map.colorSpace=T.SRGBColorSpace;map.anisotropy=2;
      const olive=batch('Silvery boughs',map);
      olive.mat.alphaTest=.41;
      olive.mat.alphaToCoverage=true;
      olive.mat.roughness=.97;
      return olive;
    }
    const foliage=oliveLeaves();
    function olive(x,y,z,s,near) {
      const pos=(a,b,c)=>[x+a*s,y+b*s,z+c*s];
      const root=pos(0,0,0),knee=pos(.176,.672,.101),fork=pos(-.032,1.276,.063);
      rod(root,knee,.267*s,0x72523d,wood,9,.22*s);
      rod(knee,fork,.219*s,0x795236,wood,8,.168*s);
      for(let i=0;i<6;i++) {
        const a=i*tau/6+rand()*.65;
        const base=i%2?knee:fork;
        const mid=pos(cos(a)*.708,1.491+.511*rand(),sin(a)*.675);
        const end=pos(cos(a)*1.03,2.057+.638*rand(),sin(a)*.926);
        rod(base,mid,.111*s,0x825c42,wood,7,.063*s);
        rod(mid,end,.063*s,0x8e6748,wood,6,.027*s);
        for(let j=0;j<(near?24:10);j++) {
          const u=j*2.381+a;
          const b=rand()*tau;
          const p=[end[0]+s*.641*cos(u),end[1]+s*(sin(b)*.317+.181),end[2]+s*.616*sin(u)];
          const v=.46*s*(.753+rand()*.243);
          const point=(du,dv)=>[p[0]+v*(du*cos(u)-dv*sin(u)*sin(b)),
            p[1]+v*dv*abs(cos(b)),p[2]+v*(du*sin(u)+dv*cos(u)*sin(b)),(1+du)*.5,(1+dv)*.5,
            .829+dv*.21+.169*sin(b)];
          face(foliage,pick([0xb0c586,0xbac895,0xedf5ca,0xc8de9f]),
            [point(-1,-1),point(1,-1),point(1,1),point(-1,1)]);
        }
      }
    }
    function valley() {
      frame();
      // Layered foothills behind a village built in terraces beyond the opening.
      const layers=[0xb1c3cc,0x93b2b8,0x799fa0,0x799476,0x8f9c60];
      layers.forEach((tint,k)=>{
        const n=171;
        const pt=(i,j)=>{
          const x=-69+138*i/n,z=-63+9*k+3.48*j;
          const ridge=-.65+(4-k)*1.94+2.6*sin(x*.122+k*4.23)+1.286*cos(x*.23+k)+.42*sin(x*.708+k*2.5);
          return [x,ridge-j*(4.392-.5*cos(x*.39+j)),z,null,null,1-j*.077];
        };
        for(let i=0;i<n;i++)for(let j=0;j<3;j++)
          face(pigment,tint,[pt(i,j),pt(i+1,j),pt(i+1,j+1),pt(i,j+1)],.975+.088*rand());
      });
      box(0,-3.769,-20,36,1.116,26,0xb6ac67,limestone);
      for(let j=0;j<2;j++)for(let i=-5;i<=5;i++) {
        const x=i*3.741+rand()*1.725,z=-24.41+8*j+rand()*2;
        const w=2.211+rand()*1.433,h=(j?-.673:1.49)+rand()*2.16;
        if (abs(x)<2.688) {
          olive(x,-2.139,z,1.136,false);
          continue;
        }
        box(x,h*.5-1.997,z,w,h+4,2.12,pick([ivory,honey,stone,0xe5ca9a]),limestone);
        box(x,h,z,w+.186,.15,2.242,pick([pale,0xd78852,clay]));
        for(const s of [-1,1])box(x+s*w*.287,h-.583,z+1.064,.334,.554,.043,0x4e5b62);
        box(x,h-.942,z+1.106,w+.044,.081,.127,pale);
        box(x,-2.296,z+1.121,.717,1.945,.085,teal,wood);
        box(x,-1.337,z+1.221,.912,.136,.341,pale);
        if (i%3===0)box(x,h+.094,z+1.073,w+.261,.126,.436,clay);
        if (i%2===1) {
          box(x,h+.232,z,w*.71,.498,1.83,stone,blocks);
          box(x,h+.489,z,w*.77,.109,1.938,ivory);
        }
        if((i+j)%2)olive(x-w*.57,-2.14,z+1.31,.793+rand()*.45,false);
      }
      // An olive orchard in front of the houses and stone steps down to it.
      box(0,-2.319,-10.72,28,2.384,4.478,0x9faa54,limestone);
      box(0,-1.124,-10.72,2.744,.027,4.501,stone,blocks);
      box(0,-2.356,-15.296,2.693,1.182,4.982,honey,blocks);
      for(const x of [-4.613,4.613]){
        box(x,-1.019,-11.212,5.935,.454,.392,stone,blocks);
        box(x,-.737,-11.212,5.991,.144,.417,ivory);
        for(let i=0;i<15;i++)
          sprig(x-2.721+i*.389,-.666,-11.219,.224+rand()*.169,rand()>.52);
      }
      for(const s of [-1,1]) {
        box(s*1.475,-.947,-10.721,.278,.367,4.518,honey,blocks);
        box(s*1.475,-.717,-10.721,.316,.096,4.561,pale);
      }
      for(const s of [-1,1]) {
        box(s*4.429,-1.281,-7.5,5.501,2.439,1.928,0xacb766,limestone);
        olive(s*3.21,-.076,-7.53,.861,false);
        olive(s*5.282,-1.109,-9.571,.89,false);
        for(let j=0;j<21;j++)sprig(s*(1.904+rand()*4.347),-.062,-6.8-rand()*1.531,.37+rand()*.342,rand()>.676);
      }
    }
    function pergola() {
      frame();
      for(const z of [-1.398,2.815]) {
        box(-2.504,1.456,z,.137,2.925,.145,cedar,wood,.016);
        box(-2.504,.206,z,.327,.418,.315,stone,blocks,.026);
        box(-2.504,.43,z,.361,.067,.351,pale);
        solid(-2.504,z,.375,.352);
        rod([-2.504,2.166,z],[-3.164,2.915,z],.069,cedar,wood,5);
        for(let j=0;j<4;j++)box(-2.504,2.6+j*.045,z,.149,.031,.155,gold,pigment);
      }
      box(-2.504,2.918,.691,.17,.171,4.712,cedar,wood);
      for(let j=0;j<11;j++)box(-3.716,3.023,-1.588+j*.462,3.142,.129,.111,ochre,wood);
      for(const s of [-1,1]) {
        for(let i=0;i<18;i++) {
          const pos=u=>[-3.688+u*1.384,3.13+.076*sin(u*PI),.72+s*.941,null,null,1];
          const a=pos(i/9-1),b=pos((i+1)/9-1);
          rod(a.slice(0,3),b.slice(0,3),.022,cedar);
        }
      }
      // A folded canopy over the table. The eave is attached to the first beam.
      const cloth=(u,v)=>[-5.146+2.945*u,3.149-.154*sin(v*PI*5)+.043*sin(u*PI*8),
        -1.6+v*4.62,u*1.843,1-v,.854+.148*cos(u*PI*8),.487*sin(PI*v)];
      for(let i=0;i<14;i++)for(let j=0;j<18;j++) {
        const a=i/14,b=(i+1)/14,c=j/18,d=(j+1)/18;
        face(linen,0xffe9b2,[cloth(a,c),cloth(b,c),cloth(b,d),cloth(a,d)]);
      }
      planter(-2.987,0,2.611,.623,clay);solid(-2.987,2.611,.568,.583);
      frame(-2.216,.673,PI*.5);
      vine(1.196,3.144,-.035,2.463,1.236);
      vine(-1.544,3.144,-.035,1.064,.762);
    }
    function garland(x,y,z,r) {
      const p=i=>[x+cos(i*tau/18)*r,y+sin(i*tau/18)*r,z];
      rod([x,y+r,z],[x,y+r,.32],.025,cedar);
      for(let i=0;i<18;i++) {
        rod(p(i),p(i+1),.024,cedar,wood,4);
        const a=p(i);
        for(let j=0;j<3;j++)leaf(...a,.111,tau*i/18+j*.284,1.39*(rand()-.5),j%2?green:0x97a43c);
        if(i%4===0)sprig(...a,.085,true);
      }
    }

    function dapple() {
      // Painted bounce and shade keep the patterned paving readable on phones
      // even when real-time shadow maps are switched off.
      const sheet=document.createElement('canvas');
      sheet.width=sheet.height=768;
      const p=sheet.getContext('2d');
      p.scale(64,64);p.translate(6,5);
      p.fillStyle='rgba(54,47,89,.19)';
      p.beginPath();
      p.moveTo(-6,-5);p.lineTo(-2.37,-5);p.lineTo(-2.37,5.58);
      p.lineTo(-3.13,5.58);p.lineTo(-3.13,7);p.lineTo(-6,7);p.fill();
      p.fillStyle='rgba(45,38,67,.12)';
      p.fillRect(-2.37,-.439,1.819,4.538);
      p.fillStyle='rgba(55,36,62,.076)';
      for(let j=0;j<11;j++)p.fillRect(-2.47,-.577+j*.468,2.275,.135);
      for(const x of [-3.55,3.55]) {
        for(let j=0;j<19;j++) {
          const a=tau*j/19;
          const cx=x+1.929+cos(a)*(rand()*.42+1.019);
          const cz=-3.174+sin(a)*(rand()*.462+1.171);
          p.fillStyle='rgba(50,47,88,.062)';
          p.beginPath();p.ellipse(cx,cz,.63,.458,a,0,tau);p.fill();
          for(let k=0;k<41;k++) {
            const b=rand()*tau,r=.926*rand();
            p.fillStyle='rgba(42,43,76,.142)';
            p.beginPath();p.ellipse(cx+r*cos(b),cz+r*sin(b),.118,.062,b,0,tau);p.fill();
          }
        }
      }
      p.fillStyle='rgba(56,47,92,.136)';
      p.fillRect(-1.929,-5,.762,.818);p.fillRect(2.613,-5,.761,.813);
      p.fillRect(-.803,-3.634,4.284,.249);
      for(const x of [-3.423,3.545]) {
        p.fillStyle='rgba(54,38,72,.178)';
        p.fillRect(x-.679,.782,2.268,.98);
      }
      const plane=batch('Light beneath the arbor',new T.CanvasTexture(sheet));
      plane.mat.map.colorSpace=T.SRGBColorSpace;
      plane.mat.dispose();
      plane.mat=new T.MeshBasicMaterial({map:plane.mat.map,transparent:true,depthWrite:false,side:T.DoubleSide});
      face(plane,0xffffff,[[-6,.004,-5,0,1],[6,.004,-5,1,1],[6,.004,7,1,0],[-6,.004,7,0,0]]);
    }

    court();valley();frontGate();sideHouse(-1);sideHouse(1);rearWall();worktables();pergola();
    frame();
    olive(-3.593,.454,-4.176,1.294,true);
    olive(3.618,.454,-4.296,1.123,true);
    // Secondary olive beside the back corner.
    olive(3.637,0,5.414,1.139,true);solid(3.637,5.414,.639,.659);
    planter(2.898,0,5.981,.73,teal);solid(2.898,5.981,.648,.667);
    for(const s of [-1,1]) {
      planter(s*3.316,0,-2.893,.604,s<0?teal:clay);
      solid(s*3.316,-2.893,.577,.565);
    }
    prayerRug(4.762,-1.579,-PI*.5,3.26,1.284,1.644);
    prayerRug(-4.901,-2.048,PI*.5,3.359,1.084,1.473);
    frame(5.026,1.113,-PI*.5);
    garland(.451,1.923,-.106,.287);
    garland(-.342,2.176,-.131,.206);
    frame();dapple();
  });
}
