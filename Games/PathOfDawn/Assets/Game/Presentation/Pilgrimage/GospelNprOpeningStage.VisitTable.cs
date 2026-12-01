using System;
using PathOfDawn.Core;
using UnityEngine;

namespace PathOfDawn.Presentation
{
    public sealed partial class GospelNprOpeningStage
    {
        GospelVisitSupplies visitTable;
        VisitHouseholdArt visitArt;
        Transform receivedTable, receivedBread, receivedWater;
        MeshRenderer visitHanging;
        Material usualHanging;

        public GospelVisitSupplies VisitTable => visitTable;
        public Transform ReceivedVisitGift { get; private set; }

        VisitHouseholdArt HouseholdArt()
        {
            return visitArt ?? (visitArt=new VisitHouseholdArt(timber,(name,color,gloss)=>Mat(name,color,gloss),meshes.Add));
        }

        public GospelVisitSupplies ShowVisitTable()
        {
            if (!sets.TryGetValue("nazareth",out Transform room))
                throw new InvalidOperationException("Show the Nazareth stage before setting out the travel supplies.");
            if (visitTable==null)
            {
                var table=GospelVisitSupplies.Child(room,"Mary's journey preparations",Vector3.zero);
                visitTable=table.gameObject.AddComponent<GospelVisitSupplies>();
                visitTable.Build(HouseholdArt());
            }
            visitTable.gameObject.SetActive(true);
            visitTable.SetDeparted(false);
            visitTable.SetWrap(0);
            visitTable.SetCarried(GospelVisitSupply.Bread,0);
            visitTable.SetCarried(GospelVisitSupply.Water,0);
            return visitTable;
        }

        public void HideVisitTable()
        {
            if (visitTable!=null) visitTable.gameObject.SetActive(false);
        }

        public void HideVisitGift()
        {
            ReceivedVisitGift=null;
            if (receivedTable!=null) receivedTable.gameObject.SetActive(false);
            if (visitHanging!=null) visitHanging.sharedMaterial=usualHanging;
        }

        public void ShowVisitGift(GospelVisitSupply supply)
        {
            ReceivedVisitGift=null;
            if (supply==GospelVisitSupply.None)
            {
                HideVisitGift();
                return;
            }
            if (!sets.TryGetValue("hill-house",out Transform room))
                throw new InvalidOperationException("Show Elizabeth's house before placing the guest's gift.");
            VisitHouseholdArt art=HouseholdArt();
            if (receivedTable==null)
            {
                receivedTable=GospelVisitSupplies.Child(room,"Elizabeth's guest table",Vector3.zero);
                var hanging=room.Find("Linen on a hanging rod");
                visitHanging=hanging!=null ? hanging.GetComponent<MeshRenderer>() : null;
                if (visitHanging!=null) usualHanging=visitHanging.sharedMaterial;
                art.HillHouse(receivedTable,archLimestone,archHoney,
                    Mat("Dried amber figs",new Color(.63f,.39f,.21f),.18f),
                    Mat("Purple hill figs",new Color(.45f,.28f,.24f),.16f),
                    Mat("Silver hill herbs",new Color(.45f,.52f,.32f),.10f));
                art.Table(receivedTable,-.23f,.25f,.21f,.64f,.916f);
                art.Tray(receivedTable,new Vector3(.009f,.920f,.426f));
                receivedBread=GospelVisitSupplies.Child(receivedTable,"Bread shared at Elizabeth's house",new Vector3(.01f,.935f,.424f));
                art.Loaf(receivedBread,Vector3.zero,1.02f,12,2);
                receivedWater=GospelVisitSupplies.Child(receivedTable,"Water shared at Elizabeth's house",new Vector3(.01f,.935f,.424f));
                art.Flask(receivedWater);
            }
            receivedTable.gameObject.SetActive(true);
            if (visitHanging!=null) visitHanging.sharedMaterial=art.Linen;
            receivedBread.gameObject.SetActive(supply==GospelVisitSupply.Bread);
            receivedWater.gameObject.SetActive(supply==GospelVisitSupply.Water);
            ReceivedVisitGift=supply==GospelVisitSupply.Bread ? receivedBread : receivedWater;
        }
    }
}
