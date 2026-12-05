using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CityFoundry
{
    internal enum ZoneBrush { Paint, Frontage, Rectangle }
    internal sealed partial class BuildingLot
    {
        internal void ChangeZone(BuildTool use)=>Use=use;
    }
    internal sealed partial class LotZoning
    {
        [Serializable] internal struct Conversion { public int index; public BuildTool old; }
        readonly Stack<int> batches=new();
        readonly Stack<Conversion> conversions=new();
        internal static bool CanUpgrade(BuildingLot site,BuildTool next)=>site?.Completed==true && !site.Preserved && (
            site.Use==BuildTool.Residential && next==BuildTool.Apartments ||
            site.Use==BuildTool.Commercial && next==BuildTool.ShoppingCenter ||
            site.Use==BuildTool.Office && next==BuildTool.OfficeTower);
        public void BlockSites(List<BuildingLot> result,BuildingLot seed,BuildTool tool,RoadNetwork roads,StreetRoutes graph)
        {
            result.Clear(); if (seed==null || seed.FrontageRoad<0 || seed.FrontageRoad>=roads.Segments.Count) return;
            var road=roads.Segments[seed.FrontageRoad]; var start=RoadNetwork.World(road.Start);
            var direction=(RoadNetwork.World(road.End)-start).normalized; float at=Vector3.Dot(seed.Center-start,direction);
            float low=0,high=road.Length;
            foreach (var j in graph.Intersections)
            {
                var delta=j.Center-start; delta.y=0; float along=Vector3.Dot(delta,direction);
                if (along<=0 || along>=road.Length || (delta-direction*along).sqrMagnitude>.001f) continue;
                if (along<at) low=Mathf.Max(low,along); else high=Mathf.Min(high,along);
            }
            foreach (var lot in available)
            {
                if (!lot.Accepts(tool) || lot.FrontageRoad!=seed.FrontageRoad || Vector3.Dot(lot.Back,seed.Back)<.99f) continue;
                float t=Vector3.Dot(lot.Center-start,direction);
                if (t>=low && t<=high) result.Add(lot);
            }
        }
        public void RectSites(List<BuildingLot> result,Vector3 a,Vector3 b,BuildTool tool)
        {
            result.Clear(); var min=Vector3.Min(a,b); var max=Vector3.Max(a,b);
            foreach (var lot in available)
                if (lot.Accepts(tool) && lot.Center.x>=min.x && lot.Center.x<=max.x && lot.Center.z>=min.z && lot.Center.z<=max.z) result.Add(lot);
        }
        internal bool MarkBatch(IReadOnlyList<BuildingLot> sites,BuildTool use,float time,float pace)
        {
            if (sites.Count==0 || !CityBudget.IsZone(use)) return false;
            var selection=new HashSet<BuildingLot>(sites);
            if (selection.Count!=sites.Count || selection.Any(l=>l==null || !l.Accepts(use)) || available.Count(selection.Contains)!=sites.Count) return false;
            foreach (var site in sites) { site.Mark(use,time,pace); marked.Add(site); }
            available.RemoveAll(selection.Contains); batches.Push(sites.Count); return true;
        }
        internal void UndoBatch(RoadNetwork roads)
        {
            int count=batches.Pop(),start=marked.Count-count;
            for (int i=start;i<marked.Count;i++)
                if (marked[i].Completed) { completed[(int)marked[i].Use]--; completedCount--; }
            marked.RemoveRange(start,count); Survey(roads);
        }
        internal bool Upgrade(BuildingLot site,BuildTool next)
        {
            int index=marked.IndexOf(site); if (index<0 || !CanUpgrade(site,next)) return false;
            conversions.Push(new Conversion {index=index,old=site.Use});
            completed[(int)site.Use]--; site.ChangeZone(next); completed[(int)next]++; return true;
        }
        internal void UndoUpgrade()
        {
            var c=conversions.Pop(); var site=marked[c.index]; completed[(int)site.Use]--; site.ChangeZone(c.old); completed[(int)c.old]++;
        }
        internal void SaveOrders(CitySave data)
        { data.zoneBatches=batches.Reverse().ToArray(); data.conversions=conversions.Reverse().ToArray(); }
        internal void RestoreOrders(CitySave data)
        {
            foreach (int n in data.zoneBatches??Array.Empty<int>())
            { if (n<=0 || n>marked.Count+retired.Count) throw new ArgumentException("Invalid zoning batch"); batches.Push(n); }
            foreach (var c in data.conversions??Array.Empty<Conversion>())
            { if (c.index<0 || c.index>=marked.Count+retired.Count) throw new ArgumentException("Invalid density conversion"); conversions.Push(c); }
        }
    }
    internal sealed partial class CityBudget
    {
        internal bool ZoneBatch(IReadOnlyList<BuildingLot> sites,BuildTool use,float time,LotZoning zoning)=>
            sites.Count>0 && Purchase(BuildTool.ZoneBatch,checked(sites.Count*UnitPrice(use)),0,()=>zoning.MarkBatch(sites,use,time,BuildTimeFactor(use)));
        internal static int UpgradeCost(BuildingLot lot,BuildTool next)=>UnitPrice(next)-UnitPrice(lot.Use);
        internal bool Upgrade(BuildingLot lot,BuildTool next,LotZoning zoning)=>LotZoning.CanUpgrade(lot,next) &&
            Purchase(BuildTool.Redevelop,UpgradeCost(lot,next),0,()=>zoning.Upgrade(lot,next));
    }
}
