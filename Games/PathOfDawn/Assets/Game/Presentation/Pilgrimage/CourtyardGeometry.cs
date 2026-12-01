using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PathOfDawn.Presentation
{
    // A set is emitted in local metres with one renderer per surface. Hiding a
    // story set consequently hides its complete yard, including all shadows.
    sealed class CourtyardGeometry
    {
        sealed class Surface
        {
            internal readonly List<Vector3> Positions = new List<Vector3>();
            internal readonly List<Vector3> Normals = new List<Vector3>();
            internal readonly List<Vector2> Uv = new List<Vector2>();
            internal readonly List<int> Indices = new List<int>();
        }

        readonly Dictionary<Material, Surface> surfaces = new Dictionary<Material, Surface>();
        readonly float sign;

        internal CourtyardGeometry(float handedness) { sign = handedness; }

        Surface For(Material material)
        {
            if (!surfaces.TryGetValue(material, out Surface surface))
            {
                surface = new Surface();
                surfaces.Add(material, surface);
            }
            return surface;
        }

        int Add(Surface surface, Vector3 point, Vector3 normal, Vector2 uv)
        {
            int index = surface.Positions.Count;
            point.x *= sign;
            normal.x *= sign;
            surface.Positions.Add(point);
            surface.Normals.Add(normal);
            surface.Uv.Add(uv);
            return index;
        }

        void Tri(Surface surface, int a, int b, int c)
        {
            surface.Indices.Add(a);
            surface.Indices.Add(sign > 0 ? b : c);
            surface.Indices.Add(sign > 0 ? c : b);
        }

        static Vector2 SurfaceUv(Vector3 point, Vector3 normal)
        {
            if (Mathf.Abs(normal.y) > .70f) return new Vector2(point.x,point.z)*.62f;
            if (Mathf.Abs(normal.x) > .70f) return new Vector2(point.z,point.y)*.62f;
            return new Vector2(point.x,point.y)*.62f;
        }

        static Vector3 Point(Vector2 xy, float z) => new Vector3(xy.x, xy.y, z);

        void Quad(Surface surface, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 normal = Vector3.Cross(b-a,c-a).normalized;
            int v = Add(surface,a,normal,SurfaceUv(a,normal));
            Add(surface,b,normal,SurfaceUv(b,normal));
            Add(surface,c,normal,SurfaceUv(c,normal));
            Add(surface,d,normal,SurfaceUv(d,normal));
            Tri(surface,v,v+1,v+2); Tri(surface,v,v+2,v+3);
        }

        internal void Solid(Material material,float left,float right,float bottom,float top,float back,float front) =>
            Block(material,left,right,bottom,top,back,front,0);

        internal void Block(Material material,float left,float right,float bottom,float top,float back,float front,float bevel)
        {
            Prism(material,new[] { new Vector2(left,bottom), new Vector2(right,bottom),
                new Vector2(right,top),new Vector2(left,top) },back,front,bevel);
        }

        // Convex cut stones with individually eased arrises. The front UVs
        // remain in wall space across neighbouring blocks and arches.
        internal void Prism(Material material, Vector2[] rim, float back, float front, float bevel=0)
        {
            float area=0;
            int count=rim.Length;
            for(int i=0;i<count;i++)
            {
                Vector2 a=rim[i],b=rim[(i+1)%count];
                area+=a.x*b.y-b.x*a.y;
            }
            if(area<0) System.Array.Reverse(rim);
            Surface surface=For(material);
            var inset=new Vector2[count];
            for(int i=0;i<count;i++)
            {
                Vector2 previous=(rim[i]-rim[(i+count-1)%count]).normalized;
                Vector2 next=(rim[(i+1)%count]-rim[i]).normalized;
                Vector2 a=new Vector2(-previous.y,previous.x),b=new Vector2(-next.y,next.x);
                inset[i]=rim[i]+(a+b)*(bevel/Mathf.Max(.05f,1+Vector2.Dot(a,b)));
            }
            int first=surface.Positions.Count;
            for(int i=0;i<count;i++) Add(surface,Point(inset[i],front),Vector3.forward,inset[i]*.62f);
            int rear=surface.Positions.Count;
            for(int i=0;i<count;i++) Add(surface,Point(rim[i],back),Vector3.back,rim[i]*.62f);
            for(int i=1;i<count-1;i++)
            {
                Tri(surface,first,first+i,first+i+1);
                Tri(surface,rear,rear+i+1,rear+i);
            }
            for(int i=0;i<count;i++)
            {
                int j=(i+1)%count;
                Vector3 a=Point(rim[i],front-bevel),b=Point(rim[j],front-bevel);
                Quad(surface,Point(rim[i],back),Point(rim[j],back),b,a);
                if (bevel>0) Quad(surface,a,b,Point(inset[j],front),Point(inset[i],front));
            }
        }

        internal void Stick(Material material,Vector3 start,Vector3 end,float from,float to)
        {
            Vector3 axis=(end-start).normalized;
            Vector3 side=Vector3.Cross(axis,Mathf.Abs(axis.y)>.93f ? Vector3.forward : Vector3.up).normalized;
            Vector3 up=Vector3.Cross(side,axis).normalized;
            const int sides=7;
            Surface surface=For(material);
            int v=surface.Positions.Count;
            for(int i=0;i<=sides;i++)
            {
                float t=i/(float)sides;
                Vector3 n=side*Mathf.Cos(t*Mathf.PI*2)+up*Mathf.Sin(t*Mathf.PI*2);
                Add(surface,start+n*from,n,new Vector2(t,0));
                Add(surface,end+n*to,n,new Vector2(t,Vector3.Distance(start,end)));
                if(i==0) continue;
                int k=v+i*2;
                Tri(surface,k-2,k-1,k);
                Tri(surface,k,k-1,k+1);
            }
            // Closing both ends also leaves a sawn end on the pergola rafters.
            int baseCap=Add(surface,start,-axis,new Vector2(.5f,.5f));
            int endCap=Add(surface,end,axis,new Vector2(.5f,.5f));
            for(int i=0;i<sides;i++)
            {
                int a=v+2*i,b=a+2;
                Tri(surface,baseCap,a,b);
                Tri(surface,endCap,b+1,a+1);
            }
        }

        // A broad, five-lobed leaf with its petiole at the origin and the
        // central vein physically raised above the lobes.
        internal void Leaf(Material material,Vector3 basePoint,Quaternion rotation,float length)
        {
            float[] spans=LeafSpans;
            Surface surface=For(material);
            int first=surface.Positions.Count;
            for(int i=0;i<spans.Length;i++)
            {
                float v=i/(float)(spans.Length-1);
                for(int side=-1;side<=1;side++)
                {
                    float x=side*spans[i];
                    float y=-v+.095f*Mathf.Abs(x)*Mathf.Sin(v*7);
                    float z=.17f*v*v-.10f*Mathf.Abs(side)*Mathf.Sin(v*Mathf.PI);
                    var n=(rotation*new Vector3(.18f*side,.12f+.13f*v,1)).normalized;
                    Add(surface,basePoint+rotation*new Vector3(x,y,z)*length,n,new Vector2(.5f+x,v));
                }
                if(i==0) continue;
                for(int side=0;side<2;side++)
                {
                    int p=first+(i-1)*3+side;
                    Tri(surface,p,p+3,p+1); Tri(surface,p+1,p+3,p+4);
                }
            }
        }
        static readonly float[] LeafSpans={.015f,.25f,.40f,.29f,.48f,.37f,.40f,.255f,.30f,.17f,.18f,.081f,.006f};

        internal void Berry(Material material,Vector3 center,float radius)
        {
            var profile=new Vector2[7];
            for(int i=0;i<profile.Length;i++)
            {
                float angle=Mathf.PI*(i/(float)(profile.Length-1)-.5f);
                profile[i]=new Vector2(Mathf.Max(.001f,Mathf.Cos(angle)*radius),Mathf.Sin(angle)*radius*1.12f);
            }
            Pot(material,center,profile,8);
        }

        internal void Pot(Material material,Vector3 center,Vector2[] profile,int sides) =>
            Turned(material,center,profile,sides,Quaternion.identity);

        internal void Turned(Material material,Vector3 center,Vector2[] profile,int sides,Quaternion rotation)
        {
            Surface surface=For(material);
            int first=surface.Positions.Count;
            for(int row=0;row<profile.Length;row++)
            {
                Vector2 tangent=(profile[Mathf.Min(row+1,profile.Length-1)]-profile[Mathf.Max(row-1,0)]).normalized;
                for(int side=0;side<=sides;side++)
                {
                    float u=side/(float)sides;
                    var radial=new Vector3(Mathf.Cos(2*Mathf.PI*u),0,Mathf.Sin(2*Mathf.PI*u));
                    Vector3 normal=radial*tangent.y-Vector3.up*tangent.x;
                    Add(surface,center+rotation*(radial*profile[row].x+Vector3.up*profile[row].y),
                        rotation*normal,new Vector2(u,row/(float)(profile.Length-1)));
                    if(row==0 || side==0) continue;
                    int p=first+(row-1)*(sides+1)+side-1;
                    Tri(surface,p,p+sides+1,p+1);
                    Tri(surface,p+1,p+sides+1,p+sides+2);
                }
            }
        }

        internal void Install(Transform root,System.Action<Mesh> registerMesh)
        {
            foreach (var entry in surfaces)
            {
                Surface row=entry.Value;
                var mesh=new Mesh { name=root.name+" · "+entry.Key.name };
                if (row.Positions.Count>65535) mesh.indexFormat=IndexFormat.UInt32;
                mesh.SetVertices(row.Positions); mesh.SetNormals(row.Normals); mesh.SetUVs(0,row.Uv);
                mesh.SetTriangles(row.Indices,0);
                mesh.RecalculateTangents(); mesh.RecalculateBounds(); mesh.UploadMeshData(true);
                var node=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
                node.transform.SetParent(root,false);
                node.GetComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=node.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=entry.Key; renderer.receiveShadows=true;
                renderer.shadowCastingMode=entry.Key.doubleSidedGI ? ShadowCastingMode.TwoSided : ShadowCastingMode.On;
                registerMesh(mesh);
            }
        }
    }
}
