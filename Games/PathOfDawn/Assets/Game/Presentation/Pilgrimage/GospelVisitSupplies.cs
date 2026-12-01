using System;
using PathOfDawn.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace PathOfDawn.Presentation
{
    /// <summary>The bread, waterskin and travel cloth remain physical objects throughout the visit.</summary>
    public sealed class GospelVisitSupplies : MonoBehaviour
    {
        sealed class Item
        {
            public Transform Model, Grip, Rest;
            public Vector3 LocalGrip, PackedPosition;
            public Quaternion PackedRotation;
            public bool Packed;
        }

        Item bread, water;
        Mesh cloth;
        Vector3[] folds, open, closed;
        float[] delays;
        Transform tie;
        float previousWrap=-1;
        public Transform BundleAnchor { get; private set; }
        public bool IsWrapped { get; private set; }
        public Vector3 TieGrip => BundleAnchor.TransformPoint(new Vector3(0,.207f,-.078f));
        public Transform Grip(GospelVisitSupply item) => Get(item).Grip;
        public Transform SupplyRest(GospelVisitSupply item) => Get(item).Rest;
        public Vector3 RestGrip(GospelVisitSupply item) => Get(item).Rest.position;
        public Vector3 PackedGrip(GospelVisitSupply item)
        {
            var prop=Get(item);
            return transform.TransformPoint(prop.PackedPosition + prop.PackedRotation*prop.LocalGrip);
        }

        Item Get(GospelVisitSupply supply)
        {
            if (supply == GospelVisitSupply.Bread) return bread;
            if (supply == GospelVisitSupply.Water) return water;
            throw new ArgumentOutOfRangeException(nameof(supply));
        }

        /// <summary>Set an item's deterministic rest or packed pose, including halfway after a book return.</summary>
        public void SetCarried(GospelVisitSupply supply,float progress)
        {
            Item item=Get(supply);
            float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(progress));
            var rotation=Quaternion.Slerp(Quaternion.identity,item.PackedRotation,t);
            Vector3 a=transform.InverseTransformPoint(item.Rest.position), b=transform.InverseTransformPoint(PackedGrip(supply));
            Vector3 grip=Vector3.Lerp(a,b,t)+Vector3.up*(.19f*Mathf.Sin(t*Mathf.PI));
            item.Model.localRotation=rotation;
            item.Model.localPosition=grip-rotation*item.LocalGrip;
            item.Packed=t>.999f;
            item.Model.gameObject.SetActive(!item.Packed || !IsWrapped);
        }

        public void CarryAt(GospelVisitSupply supply,Vector3 worldGripPosition,float tiltDegrees=0)
        {
            Item item=Get(supply);
            Quaternion localRotation=Quaternion.Euler(0,0,tiltDegrees);
            item.Packed=false;
            item.Model.gameObject.SetActive(true);
            item.Model.localRotation=localRotation;
            item.Model.localPosition=transform.InverseTransformPoint(worldGripPosition)-localRotation*item.LocalGrip;
        }

        public void SetWrap(float progress)
        {
            float t=Mathf.Clamp01(progress);
            if (Mathf.Approximately(previousWrap,t)) return;
            previousWrap=t;
            for(int i=0;i<folds.Length;i++)
            {
                float f=Mathf.SmoothStep(0,1,Mathf.InverseLerp(delays[i],1, t));
                folds[i]=Vector3.Lerp(open[i],closed[i],f);
            }
            cloth.vertices=folds;
            cloth.RecalculateNormals();
            cloth.RecalculateTangents();
            cloth.RecalculateBounds();
            // Draw the cord around the same physical ring as the gathered
            // cloth, even while the four flaps are still closing unevenly.
            const int neck = 1+11*48;
            Vector3 east=folds[neck],north=folds[neck+12],west=folds[neck+24],south=folds[neck+36];
            tie.gameObject.SetActive(t>.44f);
            tie.localScale=new Vector3((east.x-west.x)/.152f,1,(north.z-south.z)/.124f);
            tie.localPosition=(east+north+west+south)*.25f+Vector3.up*.002f;
            IsWrapped=t>=.999f;
            bread.Model.gameObject.SetActive(!bread.Packed || !IsWrapped);
            water.Model.gameObject.SetActive(!water.Packed || !IsWrapped);
        }

        public void SetDeparted(bool departed)
        {
            BundleAnchor.gameObject.SetActive(!departed);
            bread.Model.gameObject.SetActive(!bread.Packed || (!departed && !IsWrapped));
            water.Model.gameObject.SetActive(!water.Packed || (!departed && !IsWrapped));
        }

        internal void Build(VisitHouseholdArt art)
        {
            // This narrow table leaves Mary's path behind it and the arch threshold clear.
            art.Table(transform,-.81f,.89f,.31f,.99f,.79f);
            art.Tray(transform,new Vector3(-.38f,.796f,.545f));
            art.Loaf(transform,new Vector3(-.385f,.806f,.545f),.94f,-17,1);
            Transform breadModel=Child(transform,"Scored barley bread",new Vector3(-.38f,.84f,.542f));
            art.Loaf(breadModel,Vector3.zero,1.02f,12,2);
            Transform waterModel=Child(transform,"Tied leather water flask",new Vector3(.15f,.796f,.46f));
            art.Flask(waterModel);
            BundleAnchor=Child(transform,"Travel cloth",new Vector3(.565f,.796f,.58f));
            bread=ItemAt(breadModel,new Vector3(-.025f,.031f,-.096f),new Vector3(.548f,.806f,.555f),Quaternion.Euler(-4,15,4));
            water=ItemAt(waterModel,new Vector3(.020f,.333f,-.029f),new Vector3(.461f,.905f,.594f),Quaternion.Euler(0,20,-78));
            MakeCloth(art);
            tie=Child(BundleAnchor,"Flax binding",Vector3.zero);
            tie.localRotation=Quaternion.Euler(0,180,0);
            art.Binding(tie);
            SetWrap(0);
        }

        Item ItemAt(Transform model,Vector3 grip,Vector3 packed,Quaternion rotation)
        {
            Transform handle=Child(model,"Grip",grip);
            Transform rest=Child(transform,model.name+" resting grip",transform.InverseTransformPoint(handle.position));
            return new Item {Model=model,Grip=handle,Rest=rest,LocalGrip=grip,PackedPosition=packed,PackedRotation=rotation};
        }

        internal static Transform Child(Transform parent,string name,Vector3 local)
        {
            var child=new GameObject(name).transform;
            child.SetParent(parent,false);
            child.localPosition=local;
            return child;
        }

        void MakeCloth(VisitHouseholdArt art)
        {
            const int around=48,rings=13;
            int count=1+rings*around;
            // Both textile faces need their own normals: the upper face becomes
            // the inside of the pouch as the selvedge gathers around the gift.
            folds=new Vector3[count*2]; open=new Vector3[count*2];closed=new Vector3[count*2];delays=new float[count*2];
            var uv=new Vector2[count*2];
            var triangles=new int[(around+(rings-1)*around*2)*6];
            float[] closedR={.043f,.087f,.13f,.165f,.183f,.191f,.193f,.180f,.155f,.113f,.075f,.069f,.079f};
            float[] closedY={.006f,.007f,.011f,.022f,.043f,.068f,.092f,.119f,.145f,.168f,.190f,.210f,.237f};
            uv[0]=new Vector2(.5f,.5f);
            int cursor=0;
            for(int row=0;row<rings;row++)
            {
                float v=(row+1)/(float)rings;
                for(int side=0;side<around;side++)
                {
                    int at=1+row*around+side;
                    float a=side*(2*Mathf.PI/around),x=Mathf.Cos(a),z=Mathf.Sin(a);
                    float square=1/Mathf.Pow(Mathf.Pow(Mathf.Abs(x),4)+Mathf.Pow(Mathf.Abs(z),4),.25f);
                    float pleat=Mathf.Sin(a*11+.46f*v)+.35f*Mathf.Sin(a*17-v);
                    open[at]=new Vector3(x*square*.298f*v,.004f+.006f*pleat*v*v,z*square*.286f*v);
                    float radius=closedR[row]+(.002f+.011f*v*v)*pleat;
                    closed[at]=new Vector3(x*radius*1.05f,closedY[row]+.011f*v*v*Mathf.Sin(5*a),z*radius*.87f);
                    uv[at]=new Vector2(.5f+.478f*x*square*v,.5f+.478f*z*square*v);
                    delays[at]=v*(.05f+.17f*Mathf.Clamp01(.5f+.5f*x));
                    int next=1+row*around+(side+1)%around;
                    if(row==0)
                    {
                        triangles[cursor++]=0;triangles[cursor++]=next;triangles[cursor++]=at;
                    }
                    else
                    {
                        triangles[cursor++]=at-around;triangles[cursor++]=next;triangles[cursor++]=at;
                        triangles[cursor++]=at-around;triangles[cursor++]=next-around;triangles[cursor++]=next;
                    }
                }
            }
            Array.Copy(open,0,open,count,count);
            Array.Copy(closed,0,closed,count,count);
            Array.Copy(delays,0,delays,count,count);
            Array.Copy(uv,0,uv,count,count);
            for (int i=0;i<cursor;i+=3)
            {
                triangles[cursor+i]=triangles[i]+count;
                triangles[cursor+i+1]=triangles[i+2]+count;
                triangles[cursor+i+2]=triangles[i+1]+count;
            }
            cloth=new Mesh {name="Linen and wool · gathered travel cloth",vertices=open,uv=uv,triangles=triangles};
            cloth.MarkDynamic();
            cloth.RecalculateNormals();cloth.RecalculateTangents();
            art.Display(BundleAnchor,cloth,art.Linen);
        }
    }
}
