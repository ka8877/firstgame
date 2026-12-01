using System.Collections.Generic;
using UnityEngine;
using static PathOfDawn.Presentation.GospelVisitSupplies;

namespace PathOfDawn.Presentation
{
    sealed partial class VisitHouseholdArt
    {
        internal void HillHouse(Transform root,Material limestone,Material honey,Material amber,Material russet,Material sage)
        {
            var drying=Child(root,"Figs and herbs at the hill-country house",Vector3.zero);
            var rack=new CourtyardGeometry(1);
            // A narrow rail flanks the hanging, leaving a gap behind the speaker's face.
            const float wall=-2.19f, rail=2.34f;
            rack.Stick(cedar,new Vector3(.38f,rail,wall),new Vector3(1.89f,rail+.02f,wall),.026f,.030f);
            foreach(float x in new[]{.45f,1.78f})
            {
                rack.Stick(cork,new Vector3(x,rail,wall+.024f),new Vector3(x,rail-.12f,wall-.22f),.023f,.034f);
            }

            var profile=new[]{new Vector2(.010f,-.020f),new Vector2(.030f,-.016f),new Vector2(.036f,-.004f),
                new Vector2(.034f,.007f),new Vector2(.021f,.017f),new Vector2(.007f,.029f),new Vector2(.005f,.037f)};
            for(int line=0;line<3;line++)
            {
                float x=1.52f+line*.115f, length=.45f+line*.075f;
                Vector3 top=new Vector3(x,rail+.025f,wall+.034f),basePoint=top+new Vector3(.025f,-length,.020f);
                rack.Stick(cord,top,basePoint,.0034f,.0034f);
                for(int i=0;i<6+line;i++)
                {
                    float t=(i+1f)/(7+line);
                    var fig=Vector3.Lerp(top,basePoint,t)+new Vector3(.019f*Mathf.Sin(i*3.14f+.8f),0,.011f*Mathf.Cos(i));
                    var rot=Quaternion.Euler(14*Mathf.Sin(i+line),i*46,17*Mathf.Cos(i*1.8f));
                    rack.Turned((i+line)%4==0?russet:amber,fig,profile,14,rot);
                }
            }
            var blades=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
            void Leaf(Vector3 basePoint,Vector3 tip,float width)
            {
                Vector3 dir=(tip-basePoint).normalized;
                Vector3 edge=Vector3.Cross(dir,Vector3.forward).normalized*width;
                Vector3 mid=Vector3.Lerp(basePoint,tip,.46f);
                int k=blades.Count;
                blades.Add(basePoint);blades.Add(mid-edge);blades.Add(mid+Vector3.forward*.007f);
                blades.Add(mid+edge);blades.Add(tip);
                uv.Add(Vector2.zero);uv.Add(new Vector2(0,.45f));uv.Add(new Vector2(.5f,.45f));
                uv.Add(new Vector2(1,.45f));uv.Add(new Vector2(.5f,1));
                int[] face={0,2,1,0,3,2,1,2,4,2,3,4};
                foreach(int f in face) indices.Add(k+f);
            }
            for(int bunch=0;bunch<2;bunch++)
            {
                Vector3 knot=new Vector3(.49f+.19f*bunch,rail-.09f*bunch,wall+.046f);
                rack.Stick(cord,knot+Vector3.up*.09f,knot,.005f,.004f);
                for(int stem=0;stem<10;stem++)
                {
                    float a=stem*2.4f+bunch,spread=.046f+.051f*Mathf.Sin(a+.8f);
                    Vector3 end=knot+new Vector3(Mathf.Sin(a)*spread,-.24f-.12f*Mathf.Abs(Mathf.Cos(a)),.026f+.046f*Mathf.Cos(a));
                    rack.Stick(straw,knot,end,.0027f,.0016f);
                    for(int pair=0;pair<5;pair++)
                    {
                        var start=Vector3.Lerp(knot,end,.26f+pair*.14f);
                        for(int side=-1;side<=1;side+=2)
                        {
                            var tip=start+new Vector3(side*(.054f-.005f*pair),-.033f-.015f*Mathf.Cos(a),.014f*Mathf.Sin(a+pair));
                            Leaf(start,tip,.012f);
                        }
                    }
                }
            }
            rack.Install(drying,own);
            sage.SetFloat("_Cull",0);
            var leaves=new Mesh {name="Tied bundles of dried hill herbs"};
            leaves.SetVertices(blades);leaves.SetUVs(0,uv);leaves.SetTriangles(indices,0);
            leaves.RecalculateNormals();leaves.RecalculateBounds();
            Display(Child(drying,leaves.name,Vector3.zero),leaves,sage);

            // The rising terrace is beyond the doorway and all greeting marks.
            // A dry-stone stair and cheek wall replace the flat silhouette there.
            var terrace=Child(root,"Limestone steps up the Judean hillside",new Vector3(-.75f,.015f,-4.3f));
            terrace.localRotation=Quaternion.Euler(0,28,0);
            var stairs=new CourtyardGeometry(1);
            for(int i=0;i<8;i++)
            {
                float y=(i+1)*.165f,z=-i*.43f;
                stairs.Block(i%3==0?honey:limestone,-.86f,.75f,0,y,z-.46f,z,.024f);
                stairs.Block(i%2==0?limestone:honey,-1.13f,-.88f,0,y+.265f,z-.46f,z+.015f,.018f);
                stairs.Block(limestone,-1.18f,-.84f,y+.239f,y+.295f,z-.43f,z+.026f,.010f);
            }
            stairs.Install(terrace,own);
        }
    }
}
