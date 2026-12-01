using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static PathOfDawn.Presentation.GospelVisitSupplies;

namespace PathOfDawn.Presentation
{
    sealed partial class VisitHouseholdArt
    {
        readonly Material cedar,boardWood,bread,leather,seam,cord,cork,straw,seed;
        readonly Action<Mesh> own;
        internal Material Linen { get; }

        internal VisitHouseholdArt(Material timber,Func<string,Color,float,Material> make,Action<Mesh> register)
        {
            cedar=timber;
            own=register;
            const string path="Art/GalileeAtelier/";
            var atlas=Resources.Load<Texture2D>(path+"HouseholdPigment");
            var normal=Resources.Load<Texture2D>(path+"HouseholdRelief");
            if (!atlas || !normal) throw new InvalidOperationException("Missing Galilean household material atlas.");
            Material Tile(string name,Color tint,float gloss,Vector2 offset,float bump)
            {
                var mat=make(name,tint,gloss);
                var scale=Vector2.one*.488f;
                mat.SetTexture("_BaseMap",atlas);
                mat.SetTextureScale("_BaseMap",scale);mat.SetTextureOffset("_BaseMap",offset+Vector2.one*.006f);
                mat.SetTexture("_BumpMap",normal);
                mat.SetTextureScale("_BumpMap",scale);mat.SetTextureOffset("_BumpMap",offset+Vector2.one*.006f);
                mat.SetFloat("_BumpScale",bump);mat.EnableKeyword("_NORMALMAP");
                return mat;
            }
            bread=Tile("Hearth-baked barley crust",Color.white,.10f,new Vector2(0,.5f),.62f);
            leather=Tile("Oiled goatskin",Color.white,.32f,new Vector2(.5f,.5f),.61f);
            Linen=Tile("Indigo travel linen",Color.white,.14f,Vector2.zero,.45f);
            Linen.SetFloat("_Cull",(float)CullMode.Back);
            boardWood=Tile("Planed cedar planks",Color.white,.20f,new Vector2(.5f,0),.32f);
            seam=make("Turned leather welt",new Color(.40f,.22f,.105f),.23f);
            cord=make("Waxed flax thread",new Color(.69f,.52f,.32f),.12f);
            cork=Tile("Carved wood stopper",new Color(.95f,.91f,.81f),.18f,new Vector2(.5f,0),.28f);
            straw=make("Woven reed",new Color(.65f,.49f,.28f),.14f);
            seed=make("Blond barley flecks",new Color(.77f,.65f,.43f),.08f);
        }

        internal void Display(Transform node,Mesh mesh,Material material)
        {
            var filter=node.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh=mesh;
            var renderer=node.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;renderer.receiveShadows=true;
            renderer.shadowCastingMode=material.doubleSidedGI ? ShadowCastingMode.TwoSided : ShadowCastingMode.On;
            own(mesh);
        }

        internal void Table(Transform parent,float left,float right,float back,float front,float top)
        {
            var mesh=new CourtyardGeometry(1);
            TableBoards(parent,left,right,back,front,top);
            foreach(float x in new[]{left+.11f,right-.11f})
            {
                mesh.Block(cedar,x-.044f,x+.044f,top-.15f,top-.05f,back+.024f,front-.024f,.007f);
                foreach(float z in new[]{back+.065f,front-.065f})
                    mesh.Stick(cedar,new Vector3(x,.025f,z),new Vector3(x,top-.06f,z),.038f,.048f);
            }
            mesh.Block(cedar,left+.08f,right-.08f,top-.18f,top-.073f,back+.05f,back+.116f,.006f);
            mesh.Install(parent,own);
        }

        void TableBoards(Transform parent,float left,float right,float back,float front,float top)
        {
            var points=new List<Vector3>();
            var uv=new List<Vector2>();
            var indices=new List<int>();
            float length=right-left;
            int board=0;
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                int start=points.Count;
                foreach(Vector3 p in new[]{a,b,c,d})
                {
                    points.Add(p);
                    float u=(p.x-left)/length;
                    float v=(p.z-back)/(front-back);
                    // Keep the long grain parallel to the bench. Consecutive
                    // planks come from slightly different cuts of the board.
                    float cut=Mathf.Repeat(.12f+v*.67f+board*.16f,.94f);
                    uv.Add(new Vector2(.03f+u*.94f,cut+(.012f*(top-p.y)/.055f)));
                }
                indices.Add(start);indices.Add(start+1);indices.Add(start+2);
                indices.Add(start);indices.Add(start+2);indices.Add(start+3);
            }
            for(board=0;board<3;board++)
            {
                float a=Mathf.Lerp(back,front,board/3f)+.0025f,b=Mathf.Lerp(back,front,(board+1)/3f)-.0025f;
                float y=top-.002f*(board%2),bevel=.006f;
                Vector3[] cap={new Vector3(left+bevel,y,a+bevel),new Vector3(left+bevel,y,b-bevel),
                    new Vector3(right-bevel,y,b-bevel),new Vector3(right-bevel,y,a+bevel)};
                Vector3[] edge={new Vector3(left,y-bevel,a),new Vector3(left,y-bevel,b),
                    new Vector3(right,y-bevel,b),new Vector3(right,y-bevel,a)};
                Face(cap[0],cap[1],cap[2],cap[3]);
                for(int side=0;side<4;side++)
                {
                    int next=(side+1)%4;
                    Face(cap[next],cap[side],edge[side],edge[next]);
                    Face(edge[next],edge[side],edge[side]-Vector3.up*.046f,edge[next]-Vector3.up*.046f);
                }
            }
            var mesh=new Mesh {name="Separate cedar planks with eased corners"};
            mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            Display(Child(parent,mesh.name,Vector3.zero),mesh,boardWood);
        }

        internal void Tray(Transform parent,Vector3 local)
        {
            var tray=Child(parent,"Coiled reed serving mat",local);
            var shape=new CourtyardGeometry(1);
            for(int ring=1;ring<=11;ring++)
            {
                float radius=.016f*ring;
                Cordon(shape,straw,t=>new Vector3(radius*Mathf.Cos(t),
                    .005f+.008f*Mathf.Pow(ring/11f,3)+.0013f*Mathf.Sin(t*24+ring),radius*.89f*Mathf.Sin(t)),.0066f,40);
            }
            for(int i=0;i<28;i++)
            {
                float angle=i*2*Mathf.PI/28;
                var d=new Vector3(Mathf.Cos(angle),0,.89f*Mathf.Sin(angle));
                shape.Stick(cord,d*.152f+Vector3.up*.017f,d*.181f+Vector3.up*.018f,.0028f,.0028f);
            }
            shape.Install(tray,own);
        }

        static void Cordon(CourtyardGeometry mesh,Material mat,Func<float,Vector3> point,float radius,int count)
        {
            Vector3 last=point(0);
            for(int i=1;i<=count;i++)
            {
                Vector3 next=point(i*2*Mathf.PI/count);
                mesh.Stick(mat,last,next,radius,radius);
                last=next;
            }
        }

        // A flattened irregular dome. The two shallow scores, air blisters
        // and rolled edge affect the silhouette as well as its baked colour.
        static Vector3 BreadPoint(float angle,float latitude,int variation)
        {
            float t=(latitude-.5f)*Mathf.PI;
            float r=Mathf.Max(.005f,Mathf.Cos(t));
            float rough=.019f*Mathf.Sin(angle*7+variation)+.013f*Mathf.Cos(angle*11-variation);
            float x=Mathf.Cos(angle)*r*(1+rough),z=Mathf.Sin(angle)*r*(1+rough);
            float top=Mathf.Clamp01(Mathf.Sin(t)*2.4f);
            float bubble=(Mathf.PerlinNoise(x*2.4f+variation*3,z*2.1f+6)-.5f)*.018f;
            float nickA=Mathf.Abs(z-.26f*x-.16f+.07f*Mathf.Sin(x*4));
            float nickB=Mathf.Abs(z+.32f*x+.30f+.055f*Mathf.Sin(x*5+1));
            float score=.009f*(Mathf.Exp(-2500*nickA*nickA)+Mathf.Exp(-2200*nickB*nickB))*(1-Mathf.Abs(x));
            return new Vector3(.146f*x,.024f+.025f*Mathf.Sin(t)+(bubble-score)*top,.127f*z);
        }

        internal void Loaf(Transform parent,Vector3 local,float scale,float yaw,int variation)
        {
            var node=Child(parent,"Hand-scored barley round",local);
            node.localRotation=Quaternion.Euler(0,yaw,0);node.localScale=Vector3.one*scale;
            const int sides=64,rows=30;
            var positions=new Vector3[(rows+1)*(sides+1)];var uv=new Vector2[positions.Length];
            for(int row=0;row<=rows;row++) for(int i=0;i<=sides;i++)
            {
                int at=row*(sides+1)+i;
                positions[at]=BreadPoint(i*2*Mathf.PI/sides,row/(float)rows,variation);
                uv[at]=new Vector2(.5f+positions[at].x*3.22f,.5f+positions[at].z*3.28f);
            }
            Display(node,Grid("Hearth loaf",positions,uv,rows,sides),bread);
            var grain=new CourtyardGeometry(1);
            var random=new System.Random(631+variation);
            for(int i=0;i<19;i++)
            {
                float u=(float)random.NextDouble()*2*Mathf.PI;
                Vector3 p=BreadPoint(u,.65f+.28f*(float)random.NextDouble(),variation);
                Vector3 d=new Vector3(Mathf.Sin(i*1.41f),.06f,Mathf.Cos(i*1.41f));
                grain.Stick(seed,p,p+d*.0055f,.0013f,.0006f);
            }
            grain.Install(node,own);
        }

        // The sewn bag has a plump belly and a short narrow mouth, with an
        // asymmetric shoulder where the neck and carrying thong turn upward.
        static readonly float[] heights={0,.012f,.037f,.075f,.122f,.165f,.202f,.232f,.253f,.271f,.294f};
        static readonly float[] widths={.020f,.068f,.095f,.106f,.110f,.102f,.086f,.061f,.029f,.025f,.026f};
        static readonly float[] depths={.013f,.041f,.055f,.061f,.062f,.058f,.051f,.038f,.023f,.020f,.021f};

        static Vector3 HidePoint(float angle,float t)
        {
            float k=t*(heights.Length-1);int i=Mathf.Min((int)k,heights.Length-2);
            float u=k-i;
            float y=Mathf.Lerp(heights[i],heights[i+1],u);
            float w=Mathf.Lerp(widths[i],widths[i+1],u),d=Mathf.Lerp(depths[i],depths[i+1],u);
            float neck=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.47f,.95f,t));
            float fold=1+.055f*Mathf.Sin(4*angle+1.6f*t)+.08f*neck*Mathf.Cos(7*angle-3*t);
            return new Vector3(.040f*neck+Mathf.Cos(angle)*w*fold,
                y+.009f*Mathf.Sin(angle)*Mathf.Sin(t*Mathf.PI),Mathf.Sin(angle)*d*fold);
        }

        internal void Flask(Transform node)
        {
            const int rows=32,sides=48;
            var positions=new Vector3[(rows+1)*(sides+1)];var uv=new Vector2[positions.Length];
            for(int j=0;j<=rows;j++) for(int i=0;i<=sides;i++)
            {
                int at=j*(sides+1)+i;float u=i/(float)sides,v=j/(float)rows;
                positions[at]=HidePoint(2*Mathf.PI*u,v);
                uv[at]=new Vector2(.008f+.983f*u,.01f+.98f*v);
            }
            Display(node,Grid("Joined goatskin panels",positions,uv,rows,sides),leather);
            var trim=new CourtyardGeometry(1);
            foreach(float side in new[]{0f,Mathf.PI})
            {
                Vector3 previous=HidePoint(side,0);
                for(int i=1;i<=30;i++)
                {
                    float t=i/30f;
                    Vector3 next=HidePoint(side,t);
                    trim.Stick(seam,previous,next,.0039f,.0034f);
                    if(i%2==0)
                    {
                        Vector3 a=Vector3.Lerp(previous,next,.12f),b=Vector3.Lerp(previous,next,.84f);
                        a.z+=.0036f;b.z-=.0036f;a.x+=Mathf.Cos(side)*.0035f;b.x+=Mathf.Cos(side)*.0035f;
                        trim.Stick(cord,a,b,.0015f,.0013f);
                    }
                    previous=next;
                }
            }
            Vector3 mouth=new Vector3(.04f,.286f,0);
            trim.Pot(cork,mouth,new[]{new Vector2(.016f,0),new Vector2(.018f,.017f),
                new Vector2(.020f,.020f),new Vector2(.017f,.027f),new Vector2(.001f,.028f)},20);
            for(int i=0;i<3;i++)
            {
                float height=.254f+i*.008f;
                Cordon(trim,cord,a=>new Vector3(.037f+.028f*Mathf.Cos(a),height+.002f*Mathf.Sin(a),.022f*Mathf.Sin(a)),.0038f,24);
            }
            Vector3 last=new Vector3(-.055f,.216f,0);
            const int steps=30;
            for(int i=1;i<=steps;i++)
            {
                float t=i/(float)steps;
                var p=new Vector3(Mathf.Lerp(-.055f,.073f,t),
                    Mathf.Lerp(.216f,.244f,t)+.108f*Mathf.Sin(Mathf.PI*t),-.008f-.023f*Mathf.Sin(Mathf.PI*t));
                trim.Stick(seam,last,p,.0065f,.0065f);last=p;
            }
            trim.Install(node,own);
        }

        internal void Binding(Transform parent)
        {
            var shape=new CourtyardGeometry(1);
            for(int i=0;i<2;i++)
            {
                float height=i*.006f;
                Cordon(shape,cord,a=>new Vector3(.076f*Mathf.Cos(a),height+.003f*Mathf.Sin(a),.062f*Mathf.Sin(a)),.0036f,36);
            }
            foreach(float side in new[]{-1f,1f})
            {
                Vector3 last=new Vector3(0,.004f,.061f);
                for(int i=1;i<=12;i++)
                {
                    float t=i/12f;
                    var p=new Vector3(side*(.040f*t+.007f*Mathf.Sin(t*5)),-.087f*t,.066f+.040f*Mathf.Sin(t*1.7f));
                    shape.Stick(cord,last,p,.0033f,.0030f);last=p;
                }
            }
            shape.Install(parent,own);
        }

        static Mesh Grid(string name,Vector3[] positions,Vector2[] uv,int rows,int sides)
        {
            var triangles=new int[rows*sides*6];int cursor=0;
            for(int row=0;row<rows;row++) for(int i=0;i<sides;i++)
            {
                int a=row*(sides+1)+i,b=a+sides+1;
                triangles[cursor++]=a;triangles[cursor++]=b;triangles[cursor++]=a+1;
                triangles[cursor++]=a+1;triangles[cursor++]=b;triangles[cursor++]=b+1;
            }
            var mesh=new Mesh {name=name,vertices=positions,uv=uv,triangles=triangles};
            mesh.RecalculateNormals();
            // Average normals across the UV seam so pigment wraps around the
            // stitched bottle and the baked loaf without a hard lighting cut.
            var normals=mesh.normals;
            for(int row=0;row<=rows;row++)
            {
                int l=row*(sides+1),r=l+sides;
                normals[l]=normals[r]=(normals[l]+normals[r]).normalized;
            }
            mesh.normals=normals;mesh.RecalculateTangents();mesh.RecalculateBounds();
            return mesh;
        }
    }
}
