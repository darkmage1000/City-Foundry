#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class RoadLayoutChecks
    {
        [MenuItem("City Foundry/Tests/Check road layouts and street management")]
        public static void Run()
        {
            void Check(bool yes,string why) { if (!yes) throw new Exception(why); }
            var w=new CitySave.World(); var roads=w.Roads; var lots=w.Zoning; var money=w.Budget;
            roads.Place(Interstate.Gate,Interstate.StarterEnd,starterGrant:true);
            RoadLayout Plan(LayoutShape shape,Vector2Int a,Vector2Int b,Vector2Int handle=default,int size=1) =>
                RoadLayout.Make(shape,a,b,handle,size,RoadType.Street,roads,lots);
            long start=money.Cash;
            var ring=Plan(LayoutShape.Roundabout,new(-3,1),default);
            Check(ring.Issue==null && ring.Segments.Count==8 && money.BuildLayout(ring,roads),"Place a complete one-way roundabout");
            Check(roads.Segments.Skip(1).All(r=>r.Profile.OneWay) && roads.Islands.Count==1,"One-way circulation and green island");
            Check(!roads.CanPlace(new(-7,1),new(1,1)),"Straight roads cannot cut through the island");
            lots.Survey(roads);
            Check(lots.Available.All(l=>!roads.Islands[0].Conflicts(l)),"Roundabout island reserved");
            var file=w.Capture(default,40).Restore();
            file.Budget.Undo(t=>file.Roads.UndoLayout());
            Check(file.Roads.Segments.Count==1 && file.Budget.Cash==start && file.Roads.Islands.Count==0 && file.Budget.Upkeep==0,"Save and undo the entire layout as one purchase");
            money.Undo(t=>roads.UndoLayout());
            roads.Place(new(-12,0),new(-7,0));
            var grid=Plan(LayoutShape.Grid,new(-12,0),new(2,8));
            Check(grid.Issue==null && money.BuildLayout(grid,roads),"Grid extends across previously built partial boundary");
            Check(roads.Segments.All(r=>r.Length>0),"Grid has no zero-length spans");
            money.Undo(t=>roads.UndoLayout());
            var bend=Plan(LayoutShape.Curve,new(-10,1),new(1,5),new(-9,6));
            Check(bend.Issue==null && bend.Segments.Count>1 && money.BuildLayout(bend,roads),"Three-point street bend");
            int before=roads.Segments.Count; long cash=money.Cash;
            var bad=Plan(LayoutShape.Grid,new(-10,2),new(28,9));
            Check(!money.BuildLayout(bad,roads) && money.Cash==cash && roads.Segments.Count==before,"Invalid grid changes no road or cash");
            money.Undo(t=>roads.UndoLayout());
            roads.Place(new(-9,2),new(-2,2),RoadType.OneWay);
            int id=roads.Segments.Count-1;
            var a=roads.Segments[id].Start; var b=roads.Segments[id].End;
            Check(money.EditStreet(roads,id,"Cotton Mill Road",-1,true,lots),"Rename, calm and reverse a street");
            var streets=new StreetRoutes(); streets.Rebuild(roads,lots);
            Check(streets.LocalPath(RoadNetwork.World(a),RoadNetwork.World(b))==null && streets.LocalPath(RoadNetwork.World(b),RoadNetwork.World(a))!=null,"Reverse one-way routing");
            Check(streets.Speed(RoadNetwork.World(b),RoadNetwork.World(a))<RoadProfile.For(RoadType.OneWay).Speed,"Routing obeys posted speed");
            var changed=w.Capture(default,35).Restore();
            Check(StreetDirectory.Name(changed.Roads.Segments[id])=="Cotton Mill Road" && changed.Roads.Segments[id].Pace==-1,"Persist street properties");
            changed.Budget.Undo(t=>changed.Roads.UndoReplacement(changed.Zoning));
            Check(changed.Roads.Segments[id].Start==a && changed.Roads.Segments[id].Pace==0,"Undo street regulation and direction");
            Check(!money.PlantStreet(roads,id,lots),"Planting needs a sidewalk");
            id=0;
            long beforeTrees=money.Cash; int beforeUpkeep=money.Upkeep;
            Check(money.PlantStreet(roads,id,lots) && roads.Segments[id].Trees,"Plant trees on the approach sidewalk");
            Check(!money.PlantStreet(roads,id,lots) && money.Cash==beforeTrees-CityBudget.PlantingPrice(roads.Segments[id]),"Pay planting cost only once");
            var planted=w.Capture(default,35).Restore();
            Check(planted.Roads.Segments[id].Trees && planted.Budget.Upkeep>beforeUpkeep,"Persist trees and maintenance");
            planted.Budget.Undo(t=>planted.Roads.UndoReplacement(planted.Zoning));
            Check(!planted.Roads.Segments[id].Trees && planted.Budget.Cash==beforeTrees && planted.Budget.Upkeep==beforeUpkeep,"Undo planting and refund maintenance");
            Debug.Log("BENDS, GRIDS, ROUNDABOUTS, STREET NAMES, SPEEDS, ROUTING AND ATOMIC UNDO VERIFIED");
        }
    }
}
#endif
