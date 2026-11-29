#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class SanitationChecks
    {
        [MenuItem("City Foundry/Tests/Check garbage collection")]
        public static void Run()
        {
            void Check(bool ok,string reason) { if (!ok) throw new Exception(reason); }
            var roads = new RoadNetwork();
            roads.Place(Interstate.Gate,Interstate.StarterEnd);
            roads.Place(new(0,8),new(8,8));
            var zoning = new LotZoning();
            var waste = new CitySanitation();
            var routes = new StreetRoutes();
            var budget = new CityBudget();
            zoning.Survey(roads);
            BuildingLot Place(BuildTool tool, bool isolated = false)
            {
                var lot = zoning.Available.Where(l => l.Accepts(tool) && (l.Center.x>0)==isolated)
                    .OrderByDescending(l => l.Path.HalfDepth).First();
                if (!budget.Purchase(tool,CityBudget.UnitPrice(tool),()=>zoning.Mark(lot,tool,0))) throw new Exception("Place " + tool);
                return lot;
            }

            var home = Place(BuildTool.Residential);
            var shop = Place(BuildTool.Commercial);
            var factory = Place(BuildTool.Industrial);
            var other = Place(BuildTool.Residential,true);
            var incineratorSite = zoning.Available.First(l=>l.Accepts(BuildTool.Incinerator));
            Check(!budget.Purchase(BuildTool.Incinerator,12000,()=>zoning.Mark(incineratorSite,BuildTool.Incinerator,0)),"Milestone gate");
            zoning.Grow(20);
            routes.Rebuild(roads,zoning);
            waste.Advance(0,zoning.Marked);
            Check(waste.Waiting==0 && !waste.Advance(9,zoning.Marked),"Paused and partial cycles");
            waste.Advance(1,zoning.Marked);
            Check(home.Trash==1 && shop.Trash==2 && factory.Trash==3 && waste.Waiting==7,"Waste by sector");
            var dump = Place(BuildTool.Landfill);
            Check(budget.Upkeep==15,"Landfill upkeep");
            waste.Advance(10,zoning.Marked);
            Check(dump.Trash==0 && waste.Waiting==14,"Construction does not collect");
            zoning.Grow(20);
            routes.Rebuild(roads,zoning);
            waste.Advance(10,zoning.Marked);
            Check(dump.Trash==18 && other.Trash==3 && home.Trash==0 && waste.Collected==18,"Collect only from connected streets");
            waste.Advance(600,zoning.Marked);
            Check(dump.Trash==CitySanitation.DumpStorage && home.Trash>0 && other.Trash==63,"Filled dump leaves a backlog");
            budget.Assess(zoning.Marked);
            Check(other.Value.TrashPenalty==20,"Persistent garbage reduces value");
            int before = waste.Waiting + waste.Stored;
            budget.Undo(_=>zoning.UndoLastLot(roads));
            waste.Refresh(zoning.Marked);
            Check(waste.Stored==0 && waste.Waiting==before && budget.Upkeep==0,"Undo returns stockpiled waste and upkeep");
            dump = Place(BuildTool.Landfill);
            for (int i=4; i<CitySanitation.UnlockSize; i++) Place(BuildTool.Residential);
            zoning.Grow(20);
            routes.Rebuild(roads,zoning);
            waste.Advance(10,zoning.Marked);
            Check(waste.Collected==CitySanitation.DumpIntake,"Collection rate limit");
            var furnace = Place(BuildTool.Incinerator);
            zoning.Grow(20);
            routes.Rebuild(roads,zoning);
            waste.Advance(10,zoning.Marked);
            Check(waste.Burned==0 && budget.Upkeep==135 && !CitySanitation.Online(furnace),"Unpowered incinerator");
            Place(BuildTool.Power);
            zoning.Grow(20);
            routes.Rebuild(roads,zoning);
            waste.Advance(10,zoning.Marked);
            Check(waste.Burned==CitySanitation.BurnRate && waste.ActiveBurners==1,"Powered incineration");
            waste.Advance(3000,zoning.Marked);
            Check(dump.Trash==0 && home.Trash==0 && other.Trash>0 && waste.Burned==26,"Spare furnace capacity empties connected landfill");
            Debug.Log("SANITATION COLLECTION, CAPACITY AND UPKEEP VERIFIED");
        }
    }
}
#endif
