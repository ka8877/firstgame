/* Water, courtyard and strings. One graph per page, started by a user gesture. */
(function () {
  'use strict';
  const rand=Math.random, noise=()=>rand()*2-1, pick=a=>a[Math.floor(rand()*a.length)];
  const hz=midi=>440*2**((midi-69)/12), cache=new Map();
  let ac, out, air, music, effects, room, white, bow, muted=false, failed=false;
  let place=0, applied=-1, stepTime=0, nextStep=0, side=1, distance=0, bar=0, barTime=0, nextBird=0, drip=0, breaker=0;
  const layers=[];
  function gain(dest,level=1) {
    const node=ac.createGain();
    node.gain.value=level; node.connect(dest); return node;
  }
  function pan(dest,x) {
    if(!x||!ac.createStereoPanner) return dest;
    const node=ac.createStereoPanner(); node.pan.value=x; node.connect(dest); return node;
  }
  function filter(dest,type,hz,q=.7) {
    const node=ac.createBiquadFilter();
    node.type=type;node.frequency.value=hz;node.Q.value=q;node.connect(dest);return node;
  }
  function fade(param,value,seconds) {
    const t=ac.currentTime;
    param.cancelScheduledValues(t);
    param.setTargetAtTime(value,t,seconds);
  }
  function envelope(dest,t,peak,rise,life) {
    const env=gain(dest,0);
    env.gain.setValueAtTime(0,t);
    env.gain.linearRampToValueAtTime(peak,t+rise);
    env.gain.exponentialRampToValueAtTime(.00001,t+life);
    env.gain.linearRampToValueAtTime(0,t+life+.012);
    return env;
  }
  function note(dest,t,start,end,life,peak,attack=.006,position=0,shape='sine') {
    const o=ac.createOscillator();
    if(shape==='bow') o.setPeriodicWave(bow); else o.type=shape;
    o.frequency.setValueAtTime(start,t);
    o.frequency.exponentialRampToValueAtTime(end,t+life*.88);
    o.connect(envelope(pan(dest,position),t,peak,attack,life));
    o.start(t);o.stop(t+life+.03);
  }
  function wash(t,f1,f2,life,amount,position=0,attack=.016,q=.9) {
    const b=ac.createBufferSource();
    b.buffer=white;
    const node=filter(envelope(pan(effects,position),t,amount,attack,life),'bandpass',f1,q);
    node.frequency.setValueAtTime(f1,t);
    node.frequency.exponentialRampToValueAtTime(f2,t+life*.72);
    b.connect(node); b.start(t,rand()*4.5,life+.02);
  }
  function ambience(type,freq,q,cadence,depth,position,levels) {
    const volume=gain(pan(air,position),0), envelope=gain(volume,1);
    const source=ac.createBufferSource();
    source.buffer=white;source.loop=true;source.playbackRate.value=.77+rand()*.38;
    source.connect(filter(envelope,type,freq,q));source.start(0,rand()*4.2);
    const osc=ac.createOscillator();
    osc.frequency.value=cadence; osc.connect(gain(envelope.gain,depth)); osc.start();
    layers.push({volume,levels});
  }
  function makeGraph() {
    const limiter=ac.createDynamicsCompressor();
    limiter.threshold.value=-18; limiter.ratio.value=2.3; limiter.knee.value=14;
    limiter.attack.value=.004; limiter.release.value=.23; limiter.connect(ac.destination);
    out=gain(limiter,0);air=gain(out);music=gain(out);effects=gain(out);
    // Stereo reflections with a short pre-delay. The dry path stays immediate.
    room=ac.createConvolver();
    const sr=ac.sampleRate, ir=ac.createBuffer(2,Math.floor(sr*1.84),sr);
    for(let c=0;c<2;c++) {
      const data=ir.getChannelData(c);
      let p=0;
      for(let i=Math.floor(sr*.027);i<data.length;i++) {
        p=.65*p+.35*noise();
        data[i]=p*(1-i/data.length)**3.7;
      }
    }
    room.buffer=ir;room.connect(out);
    music.connect(gain(room,.28)); effects.connect(gain(room,.14));
    bow=ac.createPeriodicWave(new Float32Array(7),new Float32Array([0,.84,.28,.17,.095,.05,.034]));
    white=ac.createBuffer(1,Math.ceil(24000*6.45),24000);
    const data=white.getChannelData(0);
    const scale=Math.sqrt(24000/sr);
    for(let i=0;i<data.length;i++) data[i]=noise()*scale;
    // Wind, river stones, approaching breakers and the receding foam.
    ambience('lowpass',305,.71,.073,.27,-.24,[.099,.114,.178,.212]);
    ambience('bandpass',780,.69,.154,.27,.28,[.011,.116,.035,.049]);
    ambience('bandpass',1440,.52,.091,.65,-.48,[0,.043,.071,.088]);
    ambience('bandpass',3190,.72,.083,.71,.49,[.002,.029,.044,.046]);
    ambience('bandpass',446,.55,.109,.61,.08,[.013,.033,.129,.157]);
    setLocation(place);
    barTime=ac.currentTime+.17;
    nextBird=barTime+3+rand()*6;drip=barTime+.5;
    mute(muted); tick();
    window.setInterval(tick,210);
  }
  // A fractional-delay string loop. The displaced string and a short
  // noisy pick excite a warmer fundamental and faster-decaying harmonics.
  function string(m) {
    if(cache.has(m)) return cache.get(m);
    const sr=24000,f=hz(m),period=sr/f,delay=period-.5,n=Math.floor(delay),frac=delay-n;
    const length=3.9-f*.0013, buffer=ac.createBuffer(1,Math.ceil(length*sr),sr);
    const a=buffer.getChannelData(0),pickAt=.224+.052*Math.sin(m*1.72);
    const loss=Math.exp(-6.5/(f*length));
    for(let i=0;i<n+2;i++) {
      const x=(i/period)%1;
      const triangle=x<pickAt?x/pickAt:(1-x)/(1-pickAt);
      a[i]=(triangle-.5)*1.43+.119*noise();
    }
    for(let i=n+2;i<a.length;i++) {
      const j=i-n;
      a[i]=.5*loss*((1-frac)*a[j]+a[j-1]+frac*a[j-2]);
    }
    for(let i=0;i<76;i++)a[i]*=i/76;
    for(let i=0;i<480;i++)a[a.length-1-i]*=i/480;
    cache.set(m,buffer);
    return buffer;
  }
  function pluck(m,t,level,p=0,bus=music) {
    const node=ac.createBufferSource();
    node.buffer=string(m); node.playbackRate.value=1+noise()*.0015;
    node.connect(gain(pan(bus,p),level));node.start(t);
  }
  // A breathed 6/8 pulse. The cadences answer one another in D minor
  // and Dorian. The upper voice leaves space for water and birdsong.
  const chords=[
    [50,57,65,69,72,74], [43,50,58,65,67,70], [48,55,64,67,72,76],
    [46,53,62,65,70,74], [45,52,61,67,69,76], [41,48,57,65,69,72],
    [43,50,59,62,67,71], [45,52,62,64,69,74]
  ];
  const phrases=[[0,1,3,7,0,5,1,4],[0,5,2,6,0,3,7,4],[0,2,6,5,3,1,4,0]];
  let progression=phrases[0];
  function measure(t) {
    const j=bar%8;
    if(!j) progression=bar===0?phrases[0]:(rand()<.55?phrases[[0,1,2,1][place]]:pick(phrases));
    const chord=chords[progression[j]],beat=[.445,.397,.376,.416][place];
    const space=bar%16===15, level=[.89,.81,.92,.82][place];
    const strike=(i,k,v,x)=>pluck(chord[i],t+k*beat+rand()*.018,v*level,x);
    strike(0,0,.164,-.23);
    if(!space) {
      strike(1,1.02,.082,-.125);
      if(j%4!==3) strike(2,2,.071,.026);
      if(rand()>.24) strike(1,3.15,.061,-.13);
      const pattern=pick([[3,4,3],[4,3,2],[3,5,4],[2,3,4]]);
      if(j%4!==3) {
        strike(pattern[0],j%2?.54:0,.092,.24);
        strike(pattern[1],3.04,.117,.29);
        if(rand()>.47) strike(pattern[2],4.98,.055,.18);
      }
      for(const d of [-1,1]) {
        const f=hz(chord[0]+12)*2**(d*.003);
        note(music,t,f,f*(1+d*.0024),beat*10,.036,.77,d*.39,'bow');
      }
    }
    bar++;return 6*beat;
  }
  function call(t) {
    const far=noise()*.74,sea=place>1;
    const f=(sea?807:2050)*(1+.122*noise());
    if(sea) {
      for(const dt of [0,.397]) {
        note(air,t+dt,f,f*.69,.48,.014,.063,far,'bow');
        note(air,t+dt,f*2.02,f*1.42,.38,.0038,.071,far);
      }
    } else for(let i=0;i<3;i++) {
      const pitch=f*(1+rand()*.26);
      note(air,t+i*.162,pitch,pitch*(i===1?1.47:.79),.164,.014,.029,far);
    }
  }
  function tick() {
    if(muted||!ac||ac.state!=='running')return;
    const t=ac.currentTime;
    if(barTime<t)barTime=t+.054;
    if(barTime<t+.45)barTime+=measure(barTime);
    if(t>nextBird) {call(t+.033);nextBird=t+13+rand()*22;}
    // A distant crest breaks across the stereo field and falls back into
    // the continuous wash. At the river the same bed carries short eddies.
    if(t>breaker&&place>1) {
      const x=noise()*.61,life=1.53+rand()*.37;
      wash(t+.064,368,837,life,.123,x,.68,.55);
      wash(t+.41,1545,392,life,.089,-x,.73,.68);
      breaker=t+3.41+rand()*4.23;
    }
    if(t>drip) {
      if(place===1) {
        const f=550+rand()*620;
        note(air,t+.043,f,f*1.57,.098,.013,.006,noise()*.67);
      }
      drip=t+.36+rand()*1.95;
    }
  }
  function step(t) {
    side=-side;
    const wood=place===0;
    const p=side*.138;
    wash(t,wood?314:748,131,.158,wood?.393:.272,p,.009);
    wash(t+.045,wood?1423:2235,635,.139,wood?.048:.098,p,.019);
    note(effects,t,wood?154:109,63,.147,.073,.007,p);
    nextStep=t+.133;
  }
  function effect(name) {
    if(!ac||muted||failed)return;
    const t=ac.currentTime+.009;
    if(name==='step') {if(t>=nextStep)step(t);return;}
    if(name==='tap') {
      note(effects,t,684,411,.086,.069,.004);
      wash(t,1746,816,.064,.096,0,.003);
    } else if(name==='cast') {
      wash(t,361,2870,.68,.198,-.16,.215,.63);
      wash(t+.127,1748,416,.613,.164,.26,.197);
    } else if(name==='splash') {
      wash(t,474,146,.83,.519,.05,.052);
      wash(t+.042,3160,742,1.1,.298,.19,.074,.54);
      for(let i=0;i<11;i++) {
        const f=188+rand()*887;
        note(effects,t+rand()*.421,f,f*1.71,.117,.03,.004,noise()*.48);
      }
    } else if(name==='book') {
      wash(t,921,4057,.287,.152,-.24,.067);
      wash(t+.124,3125,704,.33,.125,.22,.043);
      note(effects,t+.218,191,87,.112,.054,.01);
    } else if(name==='jump') {
      wash(t,420,1630,.19,.132,0,.024);
    } else if(['success','miracle','chime'].includes(name)) {
      const long=name==='miracle';
      const notes=long?[50,57,62,65,69,74,76,81]:name==='chime'?[74,81]:[62,69,74,77];
      notes.forEach((m,i)=>pluck(m,t+i*(long?.143:.098),.158-i*.006,.41*(i/notes.length-.5),effects));
      const last=t+(notes.length-1)*(long?.143:.098);
      note(effects,last,1174.66,1174.66,long?2.8:1.33,.046,.018,.18);
      if(long) for(const m of [50,57,65,69]) note(effects,t,hz(m),hz(m),4.9,.051,.83,.12,'bow');
    }
  }
  function walk(speed) {
    if(!ac||failed||muted)return;
    const t=ac.currentTime;
    const dt=Math.max(0,Math.min(t-stepTime,.1));stepTime=t;
    if(!(speed>.19)) {distance=0;return;}
    distance+=speed*dt;
    const stride=place===3?2.59:.578+.156*speed;
    if(distance>=stride&&t>=nextStep) {
      distance=0;
      if(place===3) {
        wash(t+.01,832,346,.631,.118,noise()*.53,.081);
        nextStep=t+.399;
      } else step(t+.009);
    }
  }
  function mute(value) {
    muted=!!value;
    if(!ac||failed)return;
    fade(out.gain,muted?0:.84,muted?.014:.107);
    if(!muted)tick();
  }
  function setLocation(index) {
    place=Math.max(0,Math.min(3,index|0));
    if(!ac||failed||applied===place)return;
    applied=place;distance=0;
    for(const layer of layers)fade(layer.volume.gain,layer.levels[place],.47);
  }
  function start() {
    if(failed)return;
    try {
      const Audio=window.AudioContext||window.webkitAudioContext;
      if(!Audio)return;
      if(!ac){ac=new Audio();makeGraph();}
      if(ac.state==='suspended'&&ac.resume) {
        const pending=ac.resume();
        if(pending&&pending.catch)pending.catch(()=>{});
      }
    } catch(_) {
      failed=true;
      if(ac&&ac.close) {
        try { const pending=ac.close();if(pending&&pending.catch)pending.catch(()=>{}); }
        catch(_) { /* An unsupported context should leave the scene playable. */ }
      }
    }
  }
  window.song={start,setLocation,effect,walk,mute};
})();
