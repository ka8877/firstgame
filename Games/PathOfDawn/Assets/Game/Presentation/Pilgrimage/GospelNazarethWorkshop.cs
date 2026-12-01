using UnityEngine;

namespace PathOfDawn.Presentation
{
    public sealed partial class GospelNazarethEnvironmentSlice
    {
        void DressWorkingCourt()
        {
            Material clayWeight = Plain("fired clay loom weights",new Color(.62f,.37f,.24f),.13f);
            Material darkStone = Surface("olive crushing stone",new Color(.58f,.58f,.51f),
                "Art/Gospel3D/TempleMaterials/limestone",.13f,.48f);
            var mill = new GameObject("Olive mill behind the courtyard wall").transform;
            mill.SetParent(transform,false);
            mill.localPosition=Foot(-23.10f,-.73f);
            mill.localRotation=Quaternion.Euler(0,17,0);

            var gear = new CourtyardGeometry(1);
            var basin = new[] { new Vector2(.75f,.01f),new Vector2(.87f,.10f),new Vector2(.90f,.39f),
                new Vector2(.87f,.47f),new Vector2(.78f,.48f),new Vector2(.71f,.35f),
                new Vector2(.56f,.28f),new Vector2(.075f,.27f) };
            gear.Pot(stone,Vector3.zero,basin,52);
            Vector3 spindle = new Vector3(0,.84f,0);
            gear.Stick(cedar,new Vector3(0,.25f,0),spindle+Vector3.up*.10f,.079f,.068f);
            // The axle passes through the eye, leaving the curved bed and
            // both sides of the wheel visible from the street.
            var runner = new[] { new Vector2(.077f,-.145f),new Vector2(.42f,-.15f),
                new Vector2(.49f,-.105f),new Vector2(.51f,-.032f),new Vector2(.51f,.054f),
                new Vector2(.47f,.126f),new Vector2(.405f,.155f),new Vector2(.076f,.155f),
                new Vector2(.077f,-.145f) };
            // Sweep from bottom to top so the runner's radial normals face out.
            gear.Turned(darkStone,spindle+Vector3.right*.45f,runner,48,Quaternion.Euler(0,0,-90));
            gear.Stick(cedar,spindle-Vector3.right*.62f,spindle+Vector3.right*1.37f,.060f,.042f);
            gear.Install(mill,ownMesh);
            GospelNprCameraScenery.AddBox(mill,new Vector3(0,.27f,0),new Vector3(1.68f,.54f,1.66f));

            // A warp-weighted loom against the back of the existing workbench,
            // outside both the walk-through bay and the residents' routes.
            var loom=new GameObject("Cedar and linen warp-weighted loom").transform;
            loom.SetParent(transform,false);
            loom.localPosition=Foot(-20.81f,3.14f);
            loom.localRotation=Quaternion.Euler(0,-7,0);
            var frame=new CourtyardGeometry(1);
            Vector3 Beam(float x,float y) => new Vector3(x,y,.14f*y);
            foreach(float x in new[]{-.76f,.76f})
            {
                frame.Stick(cedar,Beam(x,.055f),Beam(x,2.07f),.047f,.036f);
                frame.Stick(cedar,Beam(x,1.51f),new Vector3(x,.05f,.69f),.029f,.038f);
            }
            for(int i=0;i<3;i++)
            {
                float y=i==0?1.91f:i==1?.92f:.52f;
                frame.Stick(cedar,Beam(-.81f,y),Beam(.81f,y),i==0?.050f:.027f,i==0?.044f:.025f);
            }
            const int threads = 43;
            for(int i=0;i<threads;i++)
            {
                float x=Mathf.Lerp(-.58f,.58f,i/(float)(threads-1));
                frame.Stick(linen,Beam(x,1.58f),Beam(x,1.91f),.0027f,.0027f);
                frame.Stick(linen,Beam(x,.90f),Beam(x,.51f),.0030f,.0027f);
            }
            Vector2[] spool = { new Vector2(.023f,0), new Vector2(.047f,.019f),new Vector2(.047f,.051f),
                new Vector2(.027f,.105f),new Vector2(.014f,.112f),new Vector2(.008f,.099f) };
            for(int i=0;i<11;i++)
            {
                float x=Mathf.Lerp(-.57f,.57f,i/10f), y=.23f+.047f*Mathf.Sin(i*4.51f);
                Vector3 foot=Beam(x,y);
                frame.Stick(rope,Beam(x,.52f),foot+Vector3.up*.099f,.005f,.004f);
                frame.Pot(clayWeight,foot,spool,12);
            }
            frame.Install(loom,ownMesh);

            // A tensioned band of woven wool over the different loose warp
            // strands. Weft bands are actual full-width coloured rows.
            const int columns=20, rows=24;
            Vector3 Woven(float u,float v)
            {
                float x=Mathf.Lerp(-.62f,.62f,u),y=Mathf.Lerp(.91f,1.605f,v);
                return IntoSlice(loom,Beam(x,y)+new Vector3(0,-.016f*Mathf.Sin(u*Mathf.PI),-.022f-.012f*Mathf.Sin(25*u+v)));
            }
            for(int row=0;row<rows;row++)
            {
                Material yarn=blueLinen;
                if(row<3 || row>20 || row==7 || row==16) yarn=linen;
                if(row==4 || row==19) yarn=madder;
                for(int column=0;column<columns;column++)
                {
                    float u=column/(float)columns,v=row/(float)rows;
                    float nextU=(column+1)/(float)columns,nextV=(row+1)/(float)rows;
                    Geometry(yarn,Woven(u,v)).Quad(Woven(u,v),Woven(u,nextV),Woven(nextU,nextV),Woven(nextU,v));
                }
            }
            GospelNprCameraScenery.AddBox(loom,new Vector3(0,1.28f,.22f),new Vector3(1.31f,1.31f,.16f));
        }
    }
}
