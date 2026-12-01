using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PathOfDawn.Presentation
{
    public sealed partial class GospelNprOpeningStage
    {
        Material archLimestone, archHoney, joint, render, grapeLeaf, grapeLeafGold, grape, handledClay, flame;
        Texture2D leafSkin;

        static bool IsCourtyardHouse(string key) =>
            key == "nazareth" || key == "hill-house" || key == "workshop" || key == "nazareth-family";

        void PrepareCourtyardPalette()
        {
            if (archLimestone != null) return;
            const string surfaces = "Art/GospelVisualRebuild20261119/Environment/Textures/";
            Material Mineral(string name, Color color, string scan, float relief, float wash, bool wornAtFoot)
            {
                var shader = Resources.Load<Shader>("Art/GospelVisualRebuild20261119/Environment/NazarethSurface");
                var material = new Material(shader) { name = name, enableInstancing = true };
                material.SetColor("_BaseColor", color);
                material.SetFloat("_MineralWash", wash);
                material.SetFloat("_ExposedFoot", wornAtFoot ? 1 : 0);
                material.SetFloat("_Smoothness", .12f);
                RetainedSurface(material, surfaces + scan + "_diff_2k", surfaces + scan + "_nor_gl_2k", relief);
                materials.Add(material);
                return material;
            }
            archLimestone = Mineral("Hand-cut cream sandstone",new Color(.99f,.96f,.89f),"sandstone_blocks_04",.55f,.28f,false);
            archHoney = Mineral("Honey sandstone voussoirs",new Color(.91f,.86f,.77f),"sandstone_blocks_04",.54f,.16f,false);
            render = Mineral("Limewash over aggregate",new Color(.99f,.97f,.92f),"rough_plaster_03",.49f,.92f,true);
            joint = Mat("Limestone pointing in shade", new Color(.52f, .46f, .34f));
            handledClay = Mat("Burnished red earthenware", new Color(.60f, .32f, .19f), .24f);
            flame = Mat("Warm cotton wick",new Color(1f,.78f,.39f),.02f);
            flame.EnableKeyword("_EMISSION");
            flame.SetColor("_EmissionColor",new Color(2.0f,.91f,.32f));
            grape = Mat("Wine grapes with a dusty bloom", new Color(.28f, .20f, .32f), .27f);

            // The opaque silhouette comes from the folded, lobed geometry. This tiny
            // shared albedo supplies the palmate ribs and fine veins at close range.
            const int size = 128;
            leafSkin = new Texture2D(size, size, TextureFormat.RGB24, true)
            {
                name = "Vine leaf veins", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + .5f) / size, v = (y + .5f) / size, h = Mathf.Abs(u - .5f);
                    float ribs = Mathf.Min(h, Mathf.Min(Mathf.Abs(h - .62f * v), Mathf.Abs(h - 1.43f * v)));
                    float rib = (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.004f, .022f, ribs))) * (1 - .70f * v);
                    float minorDistance = Mathf.Abs(Mathf.Repeat(v * 7.7f - h * 5.1f, 1) - .5f);
                    float minor = (1 - Mathf.SmoothStep(0, 1, minorDistance * 12)) * h;
                    float mottling = .53f * Mathf.PerlinNoise(5.5f * u, 9 * v) + .22f * Mathf.PerlinNoise(51 * u, 55 * v);
                    pixels[y * size + x] = Color.Lerp(new Color(.26f,.39f,.18f), new Color(.67f,.74f,.33f),
                        Mathf.Clamp01(mottling + rib * .65f + minor * .26f + .04f * v));
                }
            leafSkin.SetPixels32(pixels);
            leafSkin.Apply(true, true);
            grapeLeaf = Mat("Vine foliage in shade", new Color(.84f, .94f, .77f), .18f);
            grapeLeafGold = Mat("Young bronze vine foliage", new Color(1f, .92f, .61f), .22f);
            foreach (Material leaf in new[] { grapeLeaf, grapeLeafGold })
            {
                leaf.SetTexture("_BaseMap", leafSkin);
                leaf.SetFloat("_Cull", (float)CullMode.Off);
                leaf.doubleSidedGI = true;
            }
        }

        // Rooms retain their performers, camera and chronicle. The loggia opens a
        // real sightline through from the actor to the vine yard and hills.
        void CourtyardHouse(Transform root, string key)
        {
            PrepareCourtyardPalette();
            bool workshop = key == "workshop";
            float sign = workshop ? -1 : 1;
            float portal = key == "hill-house" ? -.92f : -1.40f;
            var shell = new CourtyardGeometry(sign);
            const float window = 2.43f;
            float doorRadius = key == "hill-house" ? 1.00f : 1.22f;
            const float windowRadius = .59f;
            const float wallTop = 3.36f;
            const float front = -2.44f;
            const float back = -2.94f;

            float left = portal - doorRadius - .20f, right = portal + doorRadius + .20f;
            float windowLeft = window - windowRadius - .17f, windowRight = window + windowRadius + .17f;
            shell.Solid(render, -4.28f, left, 0, wallTop, back, front);
            shell.Solid(render, right, windowLeft, 0, wallTop, back, front);
            shell.Solid(render, windowRight, 4.28f, 0, wallTop, back, front);
            shell.Solid(render, windowLeft, windowRight, 0, .89f, back, front);
            shell.Solid(archLimestone, windowLeft - .10f, windowRight + .10f, .81f, .93f, back - .05f, front + .14f);
            Arch(shell, portal, doorRadius, 1.57f, .20f, .03f, wallTop, front, back);
            Arch(shell, window, windowRadius, 1.95f, .17f, .92f, wallTop, front, back);
            shell.Solid(archHoney, left + .19f, right - .19f, -.05f, .057f, back - .22f, front + .12f);

            for (int i = 0; i < 4; i++)
            {
                float x = window - .38f + .25f * i;
                shell.Stick(timber, new Vector3(x, .94f, back+.17f), new Vector3(x + .027f, 1.94f, back+.17f), .019f, .015f);
            }
            shell.Solid(timber, window - .53f, window + .53f, 1.26f, 1.31f, back+.13f, back+.20f);
            shell.Solid(timber, window - .53f, window + .53f, 1.79f, 1.84f, back+.13f, back+.20f);

            // An irregular, dry-laid terrace and olive trees cut the line of the
            // far painted hills. Keep the centre low enough to see daylight.
            var random = new System.Random(key == "hill-house" ? 511 : 313);
            for (int row = 0; row < 3; row++)
            {
                float x = -7.6f - (row % 2) * .37f;
                while (x < 7.2f)
                {
                    float width = Range(random,.52f,1.02f);
                    float z = -8.1f + .12f * x + Range(random,-.07f,.07f);
                    float bottom = .32f * row;
                    shell.Block(random.Next(4) == 0 ? archHoney : archLimestone, x, x+width-.018f,
                        bottom, bottom + Range(random,.30f,.325f), z - .50f, z, Range(random,.026f,.059f));
                    x += width;
                }
            }
            for (int i = 0; i < 3; i++)
            {
                float x = portal + 1.18f;
                shell.Solid(archHoney, x, x + 1.48f, .015f, .14f * (i + 1),
                    -7.72f, -6.72f - .31f * i);
            }
            GardenArbor(shell, portal, key == "hill-house" ? 907 : 547);

            // Household work is kept on the pier, clear of the open door.
            float rail = (right + windowLeft) * .5f;
            float clothWidth = (windowLeft - right) * .62f;
            DrapedLinen(root, new Vector3(sign*rail,2.68f,front+.12f),clothWidth,workshop ? .96f : 1.30f);
            shell.Stick(timber,new Vector3(rail-clothWidth*.62f,2.70f,front+.12f),
                new Vector3(rail+clothWidth*.62f,2.70f,front+.12f),.030f,.034f);
            float bowlX = -3.34f;
            shell.Block(archLimestone, bowlX-.69f,bowlX+.69f,.92f,1.03f,front,front+.44f,.027f);
            for (int i = 0; i < 2; i++)
            {
                float x = bowlX - .40f + .80f * i;
                shell.Solid(archHoney,x-.086f,x+.086f,.70f,.94f,front,front+.28f);
            }
            OilLamp(shell,new Vector3(bowlX+.17f,1.035f,front+.24f));
            if (workshop)
            {
                // A real oil lamp beside the joiner's bench, at the height of
                // the actor's upper chest. Its light reaches his near cheek.
                Vector3 lamp = new Vector3(-1.70f,1.17f,.38f);
                foreach (float dx in new[] { -.14f,.14f })
                    foreach (float dz in new[] { -.12f,.12f })
                        shell.Stick(timber,lamp+new Vector3(dx,-1.15f,dz),lamp+new Vector3(dx*.86f,-.055f,dz*.86f),.033f,.027f);
                shell.Block(timber,lamp.x-.20f,lamp.x+.20f,lamp.y-.065f,lamp.y,lamp.z-.18f,lamp.z+.18f,.012f);
                OilLamp(shell,lamp);
                Vector3 wick = lamp + new Vector3(.149f,.062f,0);
                shell.Pot(flame,wick,new[] { new Vector2(.006f,0),new Vector2(.012f,.011f),
                    new Vector2(.008f,.027f),new Vector2(.001f,.050f) },12);
                var glow = Node("Light from the oil lamp on the joiner's stand",root);
                glow.localPosition = new Vector3(sign*wick.x,wick.y+.10f,wick.z);
                var light = glow.gameObject.AddComponent<Light>();
                light.type=LightType.Point; light.renderMode=LightRenderMode.ForcePixel;
                light.color=new Color(1,.78f,.55f);
                light.intensity=2.50f; light.range=3.6f; light.shadows=LightShadows.None;
            }
            shell.Install(root, meshes.Add);
            Scenery("PottersJar",root,new Vector3(sign*(bowlX-.32f),1.035f,front+.20f),.28f,17);
            Scenery("MarketBasket",root,new Vector3(sign*2.92f,.06f,-1.64f),.43f,37);
            Scenery("PottersJar",root,new Vector3(sign*(portal+1.37f),.055f,-4.05f),.61f,18);
            Scenery("PottersJar",root,new Vector3(sign*(portal+1.83f),.055f,-4.24f),.44f,-27);
            Scenery("OliveTree_Galilee",root,new Vector3(sign*(portal-3.97f),.055f,-9.66f),4.25f,88);
            Scenery("MasticBush",root,new Vector3(sign*(portal+.97f),.10f,-8.54f),1.15f,57);
            House(root,new Vector3(sign*(portal+3.30f),.19f,-15.6f),sign*19,false);
        }

        static float Range(System.Random random, float min, float max) =>
            Mathf.Lerp(min, max, (float)random.NextDouble());

        void Arch(CourtyardGeometry shell, float center, float radius, float spring, float thickness,
            float floor, float top, float front, float back)
        {
            float outer = radius + thickness;
            int stones = radius > .7f ? 17 : 11;
            for (int i = 0; i < stones; i++)
            {
                float a = i * Mathf.PI / stones, b = (i + 1) * Mathf.PI / stones;
                Vector2 origin = new Vector2(center, spring);
                Vector2 da = new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                Vector2 db = new Vector2(Mathf.Cos(b),Mathf.Sin(b));
                Vector2 oa = origin + da * outer, ob = origin + db * outer;
                shell.Prism(render, new[] { oa, new Vector2(oa.x,top), new Vector2(ob.x,top), ob }, back, front);
                Vector2 insetA = Vector2.Lerp(da,db,.017f), insetB = Vector2.Lerp(db,da,.017f);
                // Broad faces, a real arris and a shaded intrados on each separate voussoir.
                var points = new[] { origin+insetA*radius, origin+insetA*outer, origin+insetB*outer, origin+insetB*radius };
                shell.Prism(i % 5 == 1 ? archHoney : archLimestone, points, back-.025f, front+.047f+.011f*Mathf.Sin(i*7.1f), .012f);
                shell.Prism(joint, new[] { origin+da*(radius+.008f),oa,ob,origin+db*(radius+.008f) },back,front+.012f);
            }
            int courses = Mathf.CeilToInt((spring-floor) / .28f);
            for (int side = -1; side <= 1; side += 2)
            {
                float inner = center + side*radius, outerX = center+side*outer;
                float l = Mathf.Min(inner,outerX), r = Mathf.Max(inner,outerX);
                shell.Solid(joint,l,r,floor,spring,back,front+.018f);
                for (int i = 0; i < courses; i++)
                {
                    float y0 = Mathf.Lerp(floor,spring,i/(float)courses);
                    float y1 = Mathf.Lerp(floor,spring,(i+1)/(float)courses);
                    shell.Block((i+side+2)%4 == 0 ? archHoney : archLimestone,l-.012f,r+.012f,y0+.004f,y1-.005f,
                        back-.033f,front+.053f+.012f*Mathf.Sin(i*6.3f),.012f);
                }
                shell.Block(archLimestone,l-.045f,r+.045f,spring-.078f,spring+.014f,back-.058f,front+.082f,.014f);
            }
        }

        void GardenArbor(CourtyardGeometry shell,float portal,int seed)
        {
            var random = new System.Random(seed);
            float left = portal-2.58f, right = portal+2.42f;
            const float near = -3.62f, far = -5.62f;
            foreach (float x in new[] { left, right })
            {
                shell.Stick(timber,new Vector3(x,.02f,far),new Vector3(x-.055f,2.45f,far+.042f),.077f,.060f);
                shell.Solid(timber,x-.066f,x+.066f,2.36f,2.50f,far-.19f,near+.50f);
            }
            shell.Solid(timber,left-.28f,right+.28f,2.39f,2.53f,far-.078f,far+.078f);
            for(int i=0;i<8;i++)
            {
                float x=Mathf.Lerp(left-.22f,right+.24f,i/7f);
                shell.Stick(timber,new Vector3(x,2.51f,near+.27f),new Vector3(x+.06f,2.50f,far-.22f),.024f,.018f);
            }
            for (int side=0;side<2;side++)
            {
                float anchor=side==0?left:right;
                float heading=side==0?1:-1;
                Vector3 last=new Vector3(anchor+.12f,0,far+.10f);
                for (int i=1;i<=14;i++)
                {
                    float t=i/14f;
                    var next=new Vector3(anchor+.082f*Mathf.Cos(t*11),2.55f*t,far+.094f*Mathf.Sin(t*11));
                    shell.Stick(timber,last,next,.047f-.023f*t,.045f-.024f*t);
                    last=next;
                }
                for(int shoot=0;shoot<8;shoot++)
                {
                    float depth=Mathf.Lerp(far-.13f,near+.24f,shoot/7f);
                    Vector3 start=new Vector3(anchor,2.52f,depth);
                    float span=Range(random,.53f,1.36f);
                    // Vary shoot direction and hanging depth. The arch centre remains open.
                    int nodes=10;
                    Vector3 p=start;
                    for (int node=1;node<=nodes;node++)
                    {
                        float t=node/(float)nodes;
                        Vector3 end=start+new Vector3(heading*t*span,Mathf.Sin(t*3.6f)*.09f-t*t*(shoot%3==0?.68f:.22f),
                            .16f*Mathf.Sin(6*t+shoot));
                        shell.Stick(timber,p,end,.012f-.006f*t,.011f-.006f*t);
                        var stalk=end+new Vector3(Range(random,-.075f,.075f),Range(random,-.10f,.018f),(node%2==0?1:-1)*Range(random,.06f,.13f));
                        shell.Stick(timber,end,stalk,.004f,.0023f);
                        var rotation=Quaternion.Euler(Range(random,-55,35),Range(random,-95,95),Range(random,-78,78));
                        shell.Leaf(node%5==0?grapeLeafGold:grapeLeaf,stalk,rotation,Range(random,.082f,.157f));
                        if(node==4 && shoot%3==0) GrapeBunch(shell,end,random);
                        p=end;
                    }
                }
            }
        }

        void GrapeBunch(CourtyardGeometry shell,Vector3 stem,System.Random random)
        {
            Vector3 start=stem-Vector3.up*.10f;
            shell.Stick(timber,stem,start,.007f,.004f);
            for(int level=0;level<5;level++)
            {
                int count=6-level;
                float radius=.025f*(1-level/5f);
                for(int i=0;i<count;i++)
                {
                    float angle=(i/(float)count+level*.119f)*2*Mathf.PI;
                    Vector3 berry=start+new Vector3(Mathf.Cos(angle)*radius,-level*.022f,Mathf.Sin(angle)*radius);
                    shell.Berry(grape,berry,Range(random,.014f,.019f));
                }
            }
        }

        void OilLamp(CourtyardGeometry shell,Vector3 foot)
        {
            Vector2[] profile={new Vector2(.049f,0),new Vector2(.088f,.019f),new Vector2(.096f,.045f),
                new Vector2(.083f,.056f),new Vector2(.035f,.060f),new Vector2(.028f,.052f),new Vector2(.028f,.043f)};
            shell.Pot(handledClay,foot,profile,28);
            shell.Pot(joint,foot,new[]{new Vector2(.028f,.042f),new Vector2(.001f,.043f)},20);
            shell.Stick(handledClay,foot+new Vector3(.066f,.031f,0),foot+new Vector3(.147f,.048f,0),.035f,.021f);
            shell.Stick(joint,foot+new Vector3(.124f,.043f,0),foot+new Vector3(.150f,.065f,0),.007f,.004f);
        }
    }
}
