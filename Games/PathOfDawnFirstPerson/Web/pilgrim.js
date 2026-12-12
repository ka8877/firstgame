/* Rear-view pilgrim for the walking camera. Metres, Y up, forward along -Z. */
(function (global) {
  'use strict';

  global.buildPilgrim = function buildPilgrim() {
    const T = global.THREE, {sin, cos, pow, exp, sqrt, PI, abs, max, min} = Math;
    const TAU = PI * 2;
    const lerp = (a, b, t) => a + (b - a) * t;
    const clamp = t => max(0, min(1, t));
    const smooth = t => (t = clamp(t), t * t * (3 - 2 * t));
    const bell = t => exp(-t * t);
    let seed = 47;
    function rand() {
      seed = Math.imul(seed, 1664525) + 1013904223 >>> 0;
      return seed / 4294967296;
    }
    const tint = hex => new T.Color(hex);
    function group(parent, name, x = 0, y = 0, z = 0) {
      const g = new T.Group();
      g.name = name;
      g.position.set(x, y, z);
      if (parent) parent.add(g);
      return g;
    }
    const root = group(null, 'Galilean traveller');
    const body = group(root, 'Stride');
    const crown = group(body, 'Turning head', 0, 1.555, 0);
    const limbs = [], batches = [], moving = [];

    // Small tileable swatches drawn at load time, including the loom borders.
    function swatch(w, h, paint) {
      const c = document.createElement('canvas');
      c.width = w; c.height = h;
      paint(c.getContext('2d'), w, h);
      const tex = new T.CanvasTexture(c);
      tex.colorSpace = T.SRGBColorSpace;
      tex.wrapS = T.RepeatWrapping;
      tex.wrapT = T.ClampToEdgeWrapping;
      tex.anisotropy = 4;
      return tex;
    }
    function textile(base, edge, line, face, style) {
      return swatch(512, 1024, (c, w, h) => {
        c.fillStyle = base; c.fillRect(0, 0, w, h);
        const woven = style === 'linen';
        const leather = style === 'leather';
        const m = leather ? 685 : woven ? 92 : 78;
        const bar = (color, y, height) => {
          c.fillStyle = color; c.fillRect(0, y, w, height);
        };
        [0, 1].forEach(flip => {
          c.save();
          if (flip) { c.translate(0, h); c.scale(1, -1); }
          bar(edge, 0, m);
          bar(line, 2, m * .095);
          bar(line, .86 * m, .082 * m);
          bar(face, .74 * m, .022 * m);
          bar(face, m * 1.12, m * .034);
          bar(line, m * 1.24, m * .025);
          if (!leather) {
            c.lineWidth = 4; c.lineJoin = 'round';
            for (let x = -64; x < w; x += 64) {
              c.strokeStyle = line;
              c.beginPath();
              c.moveTo(x, m * .48);
              c.lineTo(x + 32, m * .19);
              c.lineTo(x + 64, m * .48);
              c.lineTo(x + 32, m * .77);
              c.closePath(); c.stroke();
              c.fillStyle = face;
              c.beginPath(); c.arc(x + 32, .48 * m, 8, 0, TAU); c.fill();
              c.fillStyle = line;
              c.fillRect(x - 3, m * .19, 6, 7);
              c.fillRect(x - 3, m * .67, 6, 7);
            }
          }
          c.restore();
        });
        if (leather) {
          bar('#844323', 0, h);
          for (const y of [75, 895]) {
            bar('#412126', y, 46);
            for (let i = 0; i < 512; i += 16) {
              c.fillStyle = '#db9964'; c.fillRect(i, y + 6, 11, 21);
            }
          }
        }
        for (let i = 0; i < w; i += 2) {
          c.fillStyle = i % 6 ? 'rgba(255,238,192,.07)' : 'rgba(55,27,19,.09)';
          c.fillRect(i, 0, 1, h);
        }
        for (let j = 0; j < h; ++j) {
          c.fillStyle = rand() > .5 ? 'rgba(255,241,217,.043)' : 'rgba(38,10,13,.044)';
          c.fillRect(0, j, w, 1);
        }
        for (let n = 0; n < 2300; ++n) {
          c.fillStyle = rand() > .5 ? 'rgba(255,246,206,.15)' : 'rgba(46,25,8,.11)';
          c.fillRect(rand() * w, rand() * h, 1, 4 + rand() * 9);
        }
      });
    }
    const silk = swatch(256, 512, (c, w, h) => {
      c.fillStyle = '#663527'; c.fillRect(0, 0, w, h);
      for (let j = 0; j < 440; ++j) {
        const x = rand() * w, f = rand() * TAU;
        c.strokeStyle = rand() > .52 ? 'rgba(255,170,101,.195)' : 'rgba(23,6,18,.45)';
        c.lineWidth = .45 + 2.4 * rand();
        c.beginPath();
        for (let y = 0; y <= h; y += 8) c.lineTo(x + 3.1 * sin(f + y * .012), y);
        c.stroke();
      }
    });
    const velvet = textile('#dc2733','#922232','#ffcd6a','#fff1a8','madder');
    const ivory = textile('#fff0ce','#d29442','#ffdd8e','#9e5123','linen');
    const hide = textile('#844323','#704125','#ffd080','#bb8952','leather');

    // Bake soft ambient occlusion into the cloth folds. A warm grazing light
    // follows the moving silhouette without needing a postprocessing pass.
    function finish(name, map, roughness, metalness = 0, kind = 'cloth') {
      const m = new T.MeshStandardMaterial({
        map, vertexColors: true, roughness, metalness, side: T.DoubleSide
      });
      m.name = name;
      const rim = kind === 'hair' ? '0.29' : kind === 'metal' ? '0.33' : '0.115';
      m.onBeforeCompile = shader => {
        shader.fragmentShader = shader.fragmentShader.replace('#include <opaque_fragment>',
          'float edge = pow(1.0 - clamp(dot(normalize(vViewPosition), normal), 0.0, 1.0), 3.0);\n' +
          'float warm = 0.28 + 0.72 * max(0., dot(normal, normalize(vec3(-.8,.53,.12))));\n' +
          'outgoingLight += diffuseColor.rgb * 0.18 + vec3(1., .56, .255) * edge * warm * ' + rim + ';\n' +
          '#include <opaque_fragment>');
      };
      m.customProgramCacheKey = () => 'pilgrim-' + kind;
      return m;
    }
    const red = finish('Madder wool', velvet, .83);
    const linen = finish('Woven linen', ivory, .89);
    const belt = finish('Leather', hide, .56);
    const hair = finish('Chestnut silk', silk, .48, .04, 'hair');
    const gold = finish('Hammered gold', null, .32, .46, 'metal');
    const plain = finish('Matte', null, .84);
    function layer(parent, material, motion = '') {
      const b = { parent, material, motion, p: [], c: [], uv: [], faces: [], seams: [], weights: [] };
      batches.push(b);
      return b;
    }
    const cloth = layer(body, linen, 'robe');
    const wrap = layer(body, red, 'cape');
    const metal = layer(body, gold);
    const leather = layer(body, belt);
    const skin = layer(body, plain);
    const locks = layer(crown, hair, 'hair');
    const face = layer(crown, plain);

    // Each panel shares one draw call with the other panels on its bone.
    function panel(b, cols, rows, fn, closed = false) {
      const start = b.p.length / 3;
      for (let j = 0; j <= rows; ++j) {
        for (let i = 0; i <= cols; ++i) {
          const u = i / cols, v = j / rows;
          const [x,y,z,color,s = u,t = v,flex = 0] = fn(u, v);
          b.p.push(x,y,z); b.c.push(color.r, color.g, color.b);
          b.uv.push(s,t); b.weights.push(flex);
          const k = start + j * (cols + 1) + i;
          if (i && j) b.faces.push(k - cols - 2, k - cols - 1, k, k - cols - 2, k, k - 1);
          if (closed && i === cols) b.seams.push(k - cols, k);
        }
      }
    }
    function oval(b, x, y, z, a, h, d, color, steps = 16, rings = 10) {
      const base = tint(color);
      panel(b, steps, rings, (u, v) => {
        const lat = PI * (v - .5), r = cos(lat), phi = TAU * u;
        return [x + a * r * sin(phi), y + h * sin(lat), z + d * r * cos(phi),
          base.clone().multiplyScalar(.75 + .32 * v), u, .29 + .4 * v];
      }, true);
    }
    const point = (x,y,z) => new T.Vector3(x,y,z);
    function cord(b, path, r, color, steps = 16, radial = 7) {
      const curve = new T.CatmullRomCurve3(path.map(p => point(...p)));
      const basis = curve.computeFrenetFrames(steps, false);
      const base = tint(color);
      panel(b, radial, steps, (u, v) => {
        const i = Math.round(v * steps);
        const p = curve.getPointAt(v);
        p.addScaledVector(basis.normals[i], r * cos(TAU * u));
        p.addScaledVector(basis.binormals[i], r * sin(TAU * u));
        return [p.x,p.y,p.z,base,u,.38 + v * .25];
      }, true);
    }

    // A walking-length, belted tunic. The narrow underlayer at the hem
    // remains visible inside the folds as the wearer changes stride.
    const white = tint('#fffdf6'), honey = tint('#ffcb71');
    function gown(a, v) {
      const bot = pow(1 - v, 1.27);
      const s = sin(a), c = cos(a);
      const fold = 8 * a + .68 * sin(5 * a + v * 2.8) + .46 * sin(v * 4.5 + a);
      const ripple = .77 * sin(fold) + .24 * sin(fold * 2 + .52) + .16 * sin(a * 19 - v * 3);
      const drape = (.013 + bot * .014) * ripple;
      const r = .146 + bot * .113 + drape;
      const y = .205 + .862 * v + (.015 * cos(5 * a) + .009 * sin(a * 9)) * bot;
      return [r * s, y, (.111 + .103 * bot + drape) * c + .035 * bot,
        white.clone().multiplyScalar((.83 + .23 * ripple) * (1 - .34 * smooth((v - .84) * 7))),
        a / TAU * 7, v * .65, 1 - v];
    }
    panel(cloth, 88, 23, (u,v) => gown(u * TAU,v), true);
    panel(cloth, 88, 3, (u,v) => {
      const p = gown(u * TAU,0);
      p[0] *= 1 - v * .10; p[2] *= 1 - v * .10; p[1] += v * .033;
      p[3].multiplyScalar(.52); return p;
    }, true);
    panel(cloth, 64, 23, (u,v) => {
      const a = u * TAU, r = .007 * sin(a * 10 + 1.8 * v) + .004 * sin(16 * a - v * 4);
      const chest = sin(v * 2.37);
      const hem = .012 * sin(v * 18 + 1.2 * sin(4 * a)) * bell((v - .17) * 5);
      const w = .138 + .069 * chest + r + hem;
      return [w * sin(a), 1.02 + .48 * v - .031 * pow(sin(a),2) * v,
        (.113 + .035 * chest + r + hem) * cos(a),
        white.clone().multiplyScalar(.84 + r * 17 + 7 * hem),u * 5,.29 + .4 * v];
    }, true);
    oval(cloth,0,1.468,0,.237,.074,.137,'#fff2da',40,12);
    oval(skin,0,1.553,0,.082,.124,.082,'#bb7451',24);
    panel(leather, 48, 5, (u,v) => {
      const a = u * TAU;
      return [.17 * sin(a),1.005 + v * .068 + .012 * sin(a - 1),.142 * cos(a),white,u * 4,v];
    },true);
    for (let i = 0; i < 16; ++i) {
      const a = i * TAU / 16;
      oval(metal,.171*sin(a),1.038+.012*sin(a-1),.144*cos(a),.005,.005,.005,'#ffca69',8,5);
    }

    // The first panel fans out behind the arm. Its weight gathers at the
    // shoulder and the scalloped selvedge follows the free bottom edge.
    function train(u,v) {
      const open = pow(1-v, .70);
      const x = lerp(-.184 + u * .148, -.417 + .56 * u, open)
        - .049 * sin(v * PI) + open * .018 * sin(u * 4 * PI - 1.4 * v);
      const r = u * 5.2 * TAU + v * 2.7 + .6 * sin(u * 7 + v * 3);
      const wave = .78 * sin(r) + .26 * sin(2 * r + .9);
      const bottom = .378 + .23 * pow(u, 2) + .041 * cos(4.8 * u + .6) + .018 * sin(16 * u);
      const y = lerp(bottom,1.516 - .025 * u,v) - .07 * sin(PI * u) * open;
      const z = .105 + .26 * pow(open, 1.93) + (.018 + open * .022) * wave
        + .02 * sin(TAU * u - 2.4 * v) - .028 * pow(2*u-1,2)
        + .029 * sin(PI * v) - .038 * smooth((u-.71)*4) * smooth((y-.841)*5.9);
      const shade = (.86 + .3 * wave) * (1 - .38 * v * v);
      return [x,y,z,white.clone().multiplyScalar(shade),u*3,v*.61,open];
    }
    panel(wrap, 53, 30, train);
    // Woven turnover along each side, trimmed in two sizes of gold thread.
    for (const right of [0,1]) {
      panel(wrap, 6, 33, (u,v) => {
        const k = .001 + .045 * u / (.56 - .37 * v);
        const p = train(right ? 1 - k : k,v);
        p[2] += .003; p[4] = v * 5; p[5] = .097*u;
        p[3].multiplyScalar(1.13); return p;
      });
    }

    // The broad wrap starts over the left shoulder and arcs around the
    // right side of the waist. Several converging ridges break up the silk.
    function crossing(u,v) {
      const across = u * 2 - 1;
      const path = smooth(v);
      const shoulder = .113 * pow(1 - path, .66);
      const drop = .022 + .108 * sin(.792 * PI * v);
      const x = -.191 + .37 * path + across * shoulder - .021 * pow(v, 17);
      const y = 1.527 - .458 * path - .056 * sin(PI*v) + across * drop;
      const fold = TAU * (u*3.8 + .12 * sin(v * 4.7 + u * 3)) + .12 * sin(u*14+v*4);
      const wrinkle = .70*sin(fold) + .22*sin(2*fold+.42) + .095*sin(u*49+3*v);
      const arc = pow(max(0,sin(v*PI)), .39);
      const z = .025 + (.232 - .049*v)*arc + .019 * wrinkle
        - .017 * across + .039 * (1 - u) * arc + .008*cos(TAU*u);
      return [x,y,z,white.clone().multiplyScalar(.87+.39*wrinkle),v*4,u,.038*sin(PI*v)];
    }
    panel(wrap, 56, 39, crossing);
    // Rolled shoulder cowl over the diagonal drape.
    panel(wrap, 48, 18, (u,v) => {
      const a = u * TAU;
      const lat = -.43 + (PI*.5+.43)*v;
      const r = cos(lat)*(.135+.009*sin(8*a+2*v)+.008*sin(15*v+2*sin(a)));
      const x = -.213 + r * sin(a);
      const y = 1.43 + .129*sin(lat) + .016*sin(a)*cos(lat) + .009*sin(4*a)*cos(lat);
      return [x,y,r*1.2*cos(a)+.01,white.clone().multiplyScalar(.91+.14*sin(15*v+2*sin(a))),
        u*4,v*.68];
    },true);
    oval(cloth,.189,1.449,0,.087,.074,.086,'#fff5e0',27,12);
    // The visible collar and shoulder on the opposite side of the shawl.
    panel(cloth,48,8,(u,v) => {
      const a = u*TAU;
      return [(.15 - .059*v)*sin(a),1.481+.055*v-(1-v)*.063*cos(a),
        (.179 - .070*v)*cos(a),white,u*4,.21+.05*v];
    },true);
    cord(metal,[[.13,1.05,.101],[.164,.987,.102],[.178,.894,.13],[.15,.822,.153]],.0036,'#f5b650');
    cord(metal,[[.134,1.046,.103],[.166,.958,.11],[.174,.887,.134],[.186,.85,.144]],.0028,'#f9be61');
    for (const [x,y,z] of [[.15,.822,.153],[.186,.85,.144]]) {
      oval(metal,x,y,z,.008,.015,.008,'#f5ba62',10);
    }

    // Small stitched travelling pouch and brass fastening at the belt.
    const bag = group(body,'Traveller’s purse',.171,.918,.114);
    bag.rotation.y = .57;
    bag.rotation.z = -.09;
    const pouch = layer(bag,plain);
    const clasp = layer(bag,gold);
    oval(pouch,0,0,0,.085,.086,.037,'#76321d',24,12);
    oval(pouch,0,.025,.014,.083,.065,.035,'#a75528',24,12);
    cord(pouch,[[-.042,.052,-.01],[-.037,.112,-.033],[-.046,.138,-.068]],
      .012,'#74381f',10);
    cord(pouch,[[.042,.052,-.01],[.037,.115,-.037],[.046,.135,-.081]],
      .012,'#74381f',10);
    cord(clasp,[[-.076,.011,.029],[-.052,-.014,.04],[0,-.032,.039],[.054,-.016,.036],[.075,.009,.026]],
      .002,'#e3a667',17);
    oval(clasp,0,-.025,.044,.014,.014,.005,'#ffc562');
    oval(pouch,0,-.025,.049,.006,.006,.002,'#673c20',12,6);

    for (const sign of [-1,1]) {
      const arm = group(body,'Shoulder',sign*.217,1.443,-.003);
      const sleeve = layer(arm,linen);
      const elbow = group(arm,'Forearm',sign*.042,-.314,0);
      const fore = layer(elbow,plain);
      const cuff = layer(elbow,linen);
      const wrist = layer(elbow,belt);
      // Rounded shoulder into long gathered sleeves, with a band at the elbow.
      panel(sleeve,30,17,(u,v) => {
        const a=u*TAU;
        const k=sin(7*a+v*4)+.25*sin(14*a-v);
        const r=(.073+.006*k+.008*v+.007*bell((v-.81)*6))*sqrt(max(.0001,1-pow(v,11)));
        return [sign*.05*(1-v)+r*sin(a),-.34+.417*v-.011*sin(4*a)*(1-v),
          r*cos(a),white.clone().multiplyScalar(.88+.14*k),u*3,.102+v*.57];
      },true);
      panel(fore,22,12,(u,v)=>{
        const a=u*TAU, r=.036+.022*sin(v*2.17);
        return [sign*.011*(1-v)+.81*r*sin(a),-.258+.286*v,r*cos(a),
          tint('#cf8b64').multiplyScalar(1-.05*sin(3*a)),u,v];
      },true);
      panel(cuff,32,14,(u,v)=>{
        const a=u*TAU;
        const ripple = sin(8*a+.8*v) + .42*sin(17*v+sin(a*4));
        const r=.063+.014*v+.006*ripple;
        return [sign*.012*(1-v)+r*sin(a),-.147+.205*v+.01*sin(a*3),r*cos(a),
          white.clone().multiplyScalar(.91+.15*ripple),u*3,.43*v];
      },true);
      panel(wrist,20,4,(u,v)=>{
        const a=u*TAU;
        return [sign*.012+.035*sin(a),-.245+.032*v,.043*cos(a),white,u*2,v];
      },true);
      oval(fore,.013*sign,-.285,-.004,.031,.066,.043,'#db9368');
      for (let i=0;i<4;++i) {
        const z=.023-i*.0175;
        const x=.012*sign;
        const y=-.367-.015*sin(i*.91);
        cord(fore,[[x,-.31,z],[x+.003*sign,-.342,z],[x-.008*sign,y,z-.004],
          [x-.019*sign,y-.009,z-.005]],.0091,'#dc9467',9);
        oval(fore,x-.019*sign,y-.009,z-.005,.009,.009,.009,'#d98c63',8,5);
      }
      oval(fore,-.004*sign,-.304,-.044,.015,.039,.014,'#d79064',10);

      const hip = group(body,'Hip',sign*.092,.918,0);
      const knee = group(hip,'Knee',0,-.421,0);
      const ankle = group(knee,'Heel',0,-.404,0);
      const calf = layer(knee,plain);
      const foot = layer(ankle,plain);
      // Narrow calf, heel and a leather sole with a tapered toe.
      panel(calf,18,9,(u,v)=>{
        const a=u*TAU, r=.037+.032*bell((v-.68)*3.2);
        return [r*sin(a),-.43+.448*v,r*cos(a)+.014*sin(v*PI),tint('#ad6440')];
      },true);
      oval(foot,0,-.034,-.041,.047,.045,.098,'#ba724d');
      oval(foot,0,-.049,-.108,.054,.027,.077,'#cb8257');
      for (let i=0;i<5;++i) {
        oval(foot,sign*(i-2)*.019,-.057,-.167+.009*i,.012,.014,.024,'#d58b65',8,5);
      }
      for (const [y,h,c] of [[-.08,.013,'#432020'],[-.068,.008,'#a75a29']]) {
        panel(foot,28,6,(u,v)=>{
          const a=u*TAU, f=.035+.965*sin(v*PI);
          return [f*(.057-.007*cos(a))*sin(a),y+h*(2*v-1),-.066+.134*f*cos(a),tint(c)];
        },true);
      }
      for (const z of [-.044,-.116]) {
        cord(foot,[[-.048,-.069,z],[-.041,-.023,z], [0,z<-.1?-.014:.007,z+.01],
          [.044,-.03,z],[.05,-.071,z]],.011,'#763819',14);
      }
      for (let i=0;i<2;++i) {
        panel(calf,20,3,(u,v)=>{
          const a=u*TAU;
          return [.042*sin(a),-.389+.052*i+.021*v+.016*sin(a)*(i?1:-1),
            .051*cos(a)+.005,tint('#6c3419')];
        },true);
      }
      cord(foot,[[-.039,-.055,0],[-.043,.016,.023],[0,.035,.054],[.043,.016,.023],[.04,-.055,0]],
        .009,'#854021',13);
      limbs.push({sign,arm,elbow,hip,knee,ankle});
    }

    // Nape, ears and root shadow hidden beneath overlapping bundles of hair.
    // Camera stays behind the traveler's shoulders.
    oval(face,0,.111,-.023,.098,.133,.102,'#c58157',28,18);
    for (const side of [-1,1]) oval(face,.095*side,.111,-.013,.019,.036,.023,'#bb7053');
    oval(face,0,.146,-.001,.114,.116,.115,'#30171a',32,20);
    oval(face,0,.065,.055,.134,.133,.085,'#36191a',28,18);

    // One lock is a continuous sweep from the part down past the shoulder.
    // The asymmetrical ridges catch thin highlights, while their edges turn
    // into the shadow of the next lock. An occasional wispy strand lifts away.
    function lock(path, radius, depth, tone, phase, thin = false) {
      const curve = new T.CatmullRomCurve3(path.map(p => point(...p)));
      const rows = thin ? 24 : 38, cols = thin ? 4 : 12;
      const samples = [];
      let prior;
      for (let j = 0; j <= rows; ++j) {
        const t = j/rows, p = curve.getPointAt(t);
        const tangent = curve.getTangentAt(t);
        const n = point(.69*p.x,.11*max(0,(p.y-.15)*7),.119).normalize();
        const width = point(0,0,0).crossVectors(tangent,n).normalize();
        if (prior && width.dot(prior) < 0) width.negate();
        prior = width;
        const normal = point(0,0,0).crossVectors(width,tangent).normalize();
        const q = .034+.966*pow(1-pow(t,2.8),.78);
        const spread = (.42+.58*smooth(t*6))*q*(1+.083*sin(13*t+phase));
        const radiusScale = spread*radius;
        const depthScale = q*depth;
        samples.push({p,width,normal,radiusScale,depthScale});
      }
      panel(locks,cols,rows,(u,v)=>{
        const {p,width,normal,radiusScale,depthScale} = samples[Math.round(v*rows)];
        const a = TAU*(u-.5), x=sin(a), z=cos(a);
        const ridge = .6*cos(3*a+phase+.9*sin(v*7))+.3*sin(5*a+phase-v*2);
        const q = p.clone().addScaledVector(width,x*radiusScale);
        q.addScaledVector(normal,depthScale*(z+.115*ridge));
        const loose = smooth((.124-q.y)*5.8);
        // Let all of the back locks lie on the outside of the shawl.
        const back = smooth((q.z-.043)*14);
        q.z += loose * back * (.038 + .024 * smooth(-q.x * 20));
        q.x += loose * (.012*sin(phase*2+q.y*21) + .019*sin(q.y*19+4*q.x));
        const bright = bell((v-.23-.041*x-.024*cos(phase))*21)
          + .66*bell((v-.61+.047*x-.027*sin(phase))*23);
        const edge = .34+.66*max(0,z);
        const glint = max(0,z)*bright*1.35*pow(max(0,.72+.42*ridge),2);
        const shine = tone.clone().multiplyScalar(edge*(.86+.13*ridge+.16*x));
        shine.r += .95*glint; shine.g += .77*glint; shine.b += .52*glint;
        return [q.x,q.y,q.z,shine,u,v,.002+smooth((v-.26)*1.35)];
      },true);
    }
    const tones = ['#e0c3c2','#e9c4ad','#e7cebe','#f4d2b6','#c79b94'];
    for (const side of [-1,1]) {
      for (let i = 0; i < 11; ++i) {
        const w = (i+.33)/11, f=rand()*.023;
        const flow = .016*sin(i*2.47)+.011;
        const a = .13*w;
        const z = .161-.051*w*w;
        const ortho = (x,y,q)=>[x*side,y,q];
        const path = [
          ortho(.002+.005*w,.238-.003*w,.060-.128*w),
          ortho(.012+.046*w,.267-.012*w,.045-.063*w),
          ortho(.021+.091*w,.233-.009*w,.096-.061*w),
          ortho(a+.011,.156+f,z-.017),
          ortho(a-.006 + .016*w,.10+f,z+.006),
          ortho(a+.013+flow,.041+.7*f,z+.016+flow),
          ortho(a+.003+flow,-.014+f,z+.035+.32*flow),
          ortho(a-.004,-.061+f+.012*side,z+.049+.01*cos(7*w)),
          ortho(a+.03,-.116+f+.025*w,z+.064),
          ortho(a+.011+flow,-.206+2*f+.031*w+.033*cos(i*2)+.019*side,z+.063+.012*sin(i*4))
        ];
        const tone = tint(tones[i%tones.length]);
        lock(path,.028+.008*rand(),.012+.006*rand(),tone,rand()*TAU);
        if (i%2===0) {
          const fly = path.slice(2).map(([x,y,q],j) =>
            [x+side*(.016+.012*sin(j*1.43)),y+.005,q+.014+.011*sin(j*.94)]);
          lock(fly,.0015+.0018*rand(),.0017,tint('#ffdcad'),rand()*TAU,true);
        }
      }
      // Side curls frame the shoulder and break the symmetrical outer line.
      for (let j=0;j<5;++j) {
        const q=j*.019;
        const dia=rand()*.024;
        const wave=[
          [.018,.252,-.067+q*.3],[.097,.221,-.057+q],[.127,.149,-.055+q],
          [.137+dia,.095,-.018+q],[.119+dia,.031,.008+q],
          [.156+dia,-.006,.055+q],[.167+dia,-.06,.103+q],
          [.141+dia,-.119,.151+q],[.169+dia,-.156-.036*sin(j*2),.166+q]
        ].map(([x,y,z])=>[side*x,y,z]);
        lock(wave,.025,.013,tint(tones[(j+2)%5]),j*1.74);
        if(j===4) lock(wave.map(([x,y,z],i)=>[x+side*.019*sin(i*1.5),y-.01,z+.023]),
          .0021,.0016,tint('#fad3ae'),1,true);
      }
    }

    // A few crossing locks soften the part at the crown.
    for (let j = 0; j < 5; ++j) {
      const side = j === 4 ? 0 : j % 2 ? 1 : -1;
      const strand = [[.002,.265,.02],[.025,.246,.09],[.032,.176,.152],
        [-.004,.124,.186],[.017,.072,.198],[.038,.031,.207],
        [.027,-.011,.225],[-.021,-.071,.225],[.003,-.125,.234],[.026,-.178,.242]];
      const path = strand.map(([x,y,z],i)=>[
        side*(x+.018*j) + .009*sin(.85*i+3*j), y-.009*j, z+.005*j+.009*sin(i+j)]);
      lock(path,.025,.013,tint(tones[j]),j*2.8);
    }

    // Short crown wisps catch the sun above the heavier waves.
    for (let j=0;j<5;++j) {
      const s = j % 2 ? -1 : 1;
      lock([[.003*s,.242,-.021],[.023*s,.27,.024],[.04*s,.255,.079],
        [.036*s,.209,.129],[.012*s,.162,.166],[-.016*s,.13,.185]]
        .map(([x,y,z],i)=>[x+.009*(j-2),y-.003*j,z+.002*i]),.022,.009,tint(tones[j]),1.3*j);
    }

    for (const b of batches) {
      const geometry = new T.BufferGeometry();
      const vertices = new T.Float32BufferAttribute(b.p,3);
      geometry.setAttribute('position',vertices);
      geometry.setAttribute('color',new T.Float32BufferAttribute(b.c,3));
      geometry.setAttribute('uv',new T.Float32BufferAttribute(b.uv,2));
      geometry.setIndex(b.faces);
      geometry.computeVertexNormals();
      const normals = geometry.attributes.normal;
      for (let i=0;i<b.seams.length;i+=2) {
        const a=b.seams[i], c=b.seams[i+1];
        const n=point(0,0,0).fromBufferAttribute(normals,a);
        n.add(point(0,0,0).fromBufferAttribute(normals,c)).normalize();
        normals.setXYZ(a,n.x,n.y,n.z); normals.setXYZ(c,n.x,n.y,n.z);
      }
      const mesh = new T.Mesh(geometry,b.material);
      mesh.name = b.material.name;
      mesh.castShadow = true;
      mesh.receiveShadow = false;
      b.parent.add(mesh);
      if (b.motion) {
        vertices.setUsage(T.DynamicDrawUsage);
        const weights = new Float32Array(b.weights);
        const ids = [];
        for (let j=0;j<weights.length;++j) if (weights[j]>0) ids.push(j);
        moving.push({motion:b.motion,weights,ids,vertices,origin:vertices.array.slice()});
      }
    }

    let phase = 0, effort = 0, sprint = 0;
    function update(timeSeconds, speedMetersPerSec, dtSeconds) {
      const t=timeSeconds, dt=min(.08,max(0,dtSeconds || 0));
      const speed = abs(speedMetersPerSec || 0);
      const target=clamp(speed/1.75);
      effort += (target-effort)*(1-exp(-13*dt));
      sprint += (clamp((speed-2.75)/1.75)-sprint)*(1-exp(-9*dt));
      phase += dt * min(12.4,4.10*speed+.20*target);
      const breathe = sin(t*2.28);
      const swing = sin(phase), beat = cos(phase*2);
      const motion = effort * swing;
      const bob = .003*breathe - (.014+.012*sprint)*effort*beat;
      body.position.set(.017*motion,bob,0);
      body.rotation.set(-.057*effort-.044*sprint+.004*breathe,.089*motion,-.027*motion);
      crown.rotation.set(.015*sin(t*1.5)+.031*effort,-.071*motion+.055*sin(t*.63),.018*motion);
      for (const part of limbs) {
        const {sign,arm,elbow,hip,knee,ankle} = part;
        const step = phase+(sign<0?PI:0);
        const stride=effort*sin(step);
        const recover = max(0,cos(step))*effort;
        const bend = (.58+.32*sprint)*recover;
        const reachAngle = (.40+.092*sprint)*stride;
        arm.rotation.set(-(.36+.115*sprint)*stride+.024*breathe,.022*sign,sign*(.101+.027*effort));
        elbow.rotation.x = .147+.10*effort-.102*stride+.36*sprint;
        hip.rotation.x = reachAngle+.54*bend+.052*effort;
        knee.rotation.x = -bend;
        ankle.rotation.x = -reachAngle+.16*bend+.043*sprint;
        // Plant the supporting sole, lift only the returning foot.
        const height = .421*cos(hip.rotation.x)+.404*cos(hip.rotation.x-bend);
        const reach = -.421*sin(hip.rotation.x)-.404*sin(hip.rotation.x-bend);
        const tilt = body.rotation.x;
        const lateral = hip.position.x * sin(body.rotation.z);
        const targetHeight = .093 + (.049+.048*sprint)*recover;
        hip.position.y = height + (targetHeight - bob + reach*sin(tilt)-lateral)/cos(tilt);
      }
      for (const surface of moving) {
        const {motion:kind,weights,ids,vertices,origin} = surface;
        const pos=vertices.array;
        for (let k=0;k<ids.length;++k) {
          const i=ids[k], j=i*3, w=weights[i];
          const x=origin[j],y=origin[j+1],z=origin[j+2];
          if (kind==='hair') {
            pos[j] = x+w*(.009*sin(t*2.05+4*y)+.013*effort*sin(phase-3*w));
            pos[j+1] = y+w*(.003*sin(t*2.9+13*x)+.005*effort*beat);
            pos[j+2] = z+w*(.006*sin(t*1.47+x*6)+effort*(.024+.009*cos(2*phase-3*w)));
          } else if (kind==='cape') {
            pos[j]=x+w*(.022*sin(t*1.31-4*w)+.014*sin(t*2.7+8*x)+.039*motion);
            pos[j+1]=y+w*(.012*sin(t*2.8+8*x)+effort*(.033-.019*beat));
            // Give the corner behind the left arm clearance as it swings back.
            const gather = smooth((-x-.18)*8)*smooth((1.42-y)*7)*smooth((y-.54)*3);
            pos[j+2]=z+gather*(.018+.13*max(0,-motion))+w*w*(.017*sin(t*2.4+9*x-2*w)+effort*(.108+.052*sprint+.033*cos(phase*2-2*w)));
          } else {
            const wave = sin(phase - w*.91);
            const side = x / (.142 + .17*w);
            const swish = effort * wave * w;
            pos[j]=x+.017*swish;
            pos[j+1]=y+w*w*(.009*effort*sin(2*phase+6*x)+.004*sin(t*2+9*x));
            pos[j+2]=z-w*.137*side*swish+abs(swish)*z*.35;
          }
        }
        vertices.needsUpdate = true;
      }
    }
    update(0,0,0);
    return {root,update};
  };
})(window);
