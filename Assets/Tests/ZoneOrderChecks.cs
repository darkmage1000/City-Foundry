#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class ZoneOrderChecks
    {
        [MenuItem("City Foundry/Tests/Check block zoning and redevelopment")]
        public static void Run()
        {
            void Check(bool yes,string why) { if (!yes) throw new Exception(why); }
            var city=new CitySave.World(); var z=city.Zoning; var roads=city.Roads;
            roads.Place(new(-15,0),new(9,0)); roads.Place(new(-5,-8),new(-5,8)); z.Survey(roads);
            var streets=new StreetRoutes(); streets.Rebuild(roads,z);
            var seed=z.Available.First(l=>l.FrontageRoad==0 && l.Center.x< -30 && l.Center.z>0);
            var batch=new List<BuildingLot>(); z.BlockSites(batch,seed,BuildTool.Residential,roads,streets);
            Check(batch.Count>4 && batch.All(l=>l.Center.z>0 && l.Center.x< -20),"Facing-block brush stops at junction and opposite curb");
            long cash=city.Budget.Cash; int count=batch.Count;
            Check(city.Budget.ZoneBatch(batch,BuildTool.Residential,0,z) && city.Budget.Cash==cash-180*count,"One priced block order");
            z.Grow(20); streets.Rebuild(roads,z); city.People.Refresh(z,roads,streets,false);
            var original=city.People.AtHome(seed); long after=city.Budget.Cash;
            Check(city.Budget.Upgrade(seed,BuildTool.Apartments,z),"Existing house redevelops in place"); city.People.Refresh(z,roads,streets,false);
            Check(city.People.AtHome(seed)==original && city.People.People.Count==count+3 && city.Budget.Cash==after-570,"Original resident and three new households, incremental price");
            var other=city.Capture(default,30).Restore(); other.Budget.Undo(t=>other.Zoning.UndoUpgrade());
            other.People.Refresh(other.Zoning,other.Roads,streets,false);
            Check(other.People.People.Count==count && other.Budget.Cash==after,"Undo saved conversion");
            other.Budget.Undo(t=>other.Zoning.UndoBatch(other.Roads));
            Check(other.Zoning.Marked.Count==0 && other.Budget.Cash==cash,"Whole block and funds restored");
            z.RectSites(batch,new(0,0,0),new(24,0,18),BuildTool.Commercial);
            Check(batch.Count>0 && batch.All(l=>l.Center.x>=0 && l.Center.z>=0),"Rectangle selects only included lots");
            Debug.Log("BLOCK AND RECTANGLE ZONING, DENSITY CONVERSION, RESIDENT RETENTION AND GROUP REFUNDS VERIFIED");
        }
    }
}
#endif
