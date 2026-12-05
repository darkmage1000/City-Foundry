#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class CityMobilityChecks
    {
        static void Check(bool ok,string message) { if (!ok) throw new Exception(message); }
        [MenuItem("City Foundry/Tests/Check example town, signals and tourism")]
        public static void Run()
        {
            var w=ExampleTown.Create();
            var residents=w.People; var budget=w.Budget; var routes=new StreetRoutes();
            w.Buses.Attach(routes); routes.Rebuild(w.Roads,w.Zoning); w.Signals.Rebuild(routes);
            Check(w.Roads.Segments.Count==8 && residents.People.Count==16 && w.Zoning.Walkways.Paths.Count==1 && budget.Cash>10000,"Example town has room to grow");
            Check(w.Zoning.Utilities.Power.Served==w.Zoning.Utilities.Power.Demand && w.Zoning.Utilities.Water.Served==w.Zoning.Utilities.Water.Demand,"Example utilities are working");
            Check(w.Buses.Lines[0].Active && w.Signals.Operating==1,"Example bus line and player-operated signal");
            var j=w.Signals.Junctions.Single(x=>x.Enabled);
            var heading=-j.Arms[0]; var p=j.Center-heading*(j.Width+.75f);
            bool red=false,green=false,redClearance=false;
            for (int i=0;i<160;i++)
            {
                w.Signals.Time=i*.1;
                float allowed=w.Signals.Limit(p,heading,5);
                red|=allowed<.01f; green|=allowed==5;
                if (j.Phase(w.Signals.Time)<0) redClearance|=allowed<.01f;
            }
            Check(red && green && redClearance,"Approaching traffic receives a red stop, a green release and intersection clearance");
            w.Signals.Toggle(j); Check(w.Signals.Limit(p,heading,5)==5,"Removing traffic lights reopens junction"); w.Signals.Toggle(j);
            var landmark=w.Zoning.Marked.Single(l=>l.Use==BuildTool.Statue);
            Check(landmark.VisitorAccess && w.Zoning.Marked.Single(l=>l.Use==BuildTool.Park).VisitorAccess,"Visitors can reach attractions from the interchange");
            var root=new GameObject("Mobility regression");
            var material=new Material(Shader.Find("City Foundry/Map Colors"));
            try
            {
                var traffic=new CityTraffic(root.transform,material,w.Roads,w.Zoning) { Tourism=budget.Tourism,Buses=w.Buses,Signals=w.Signals };
                w.Buses.Attach(traffic.Streets); traffic.NetworkChanged(w.Roads,w.Zoning,true);
                w.Buses.Rebuild(w.Roads,traffic.Streets); w.Signals.Rebuild(traffic.Streets); residents.Refresh(w.Zoning,w.Roads,traffic.Streets,false);
                for (int i=0;i<4000 && (landmark.Visitors==0 || w.Buses.Boardings==0);i++) traffic.Step(.1f,residents);
                Check(landmark.Visitors>0 && budget.Tourism.pendingGuests>0 && budget.Tourism.pendingIncome==2*landmark.Visitors,"Actual tourist vehicles arrive, park and pay on arrival");
                Check(w.Buses.Boardings>0,"Example residents board the bus in live vehicle traffic");
                int income=budget.Tourism.pendingIncome; budget.Advance(30,w.Zoning.Marked,traffic.Streets);
                Check(budget.Tourism.lastIncome==income && budget.Tourism.pendingIncome==0,"Visitor admission posts once at settlement");
                var restored=w.Capture(default,36,traffic).Restore();
                Check(restored.SavedVehicles.cars.Length==67 && restored.SavedVehicles.cars.Any(c=>c.local && c.path.Length>2),"Preserve interstate visitors in motion");
                Check(restored.Budget.Tourism.totalGuests==budget.Tourism.totalGuests && restored.Signals.Save().Length==1 &&
                    restored.Zoning.Marked.Single(l=>l.Use==BuildTool.Statue).Visitors==landmark.Visitors,"Save carries attractions, visitor receipts and signal configuration");
            }
            finally
            {
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh!=null) UnityEngine.Object.DestroyImmediate(mf.sharedMesh);
                UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(material);
            }
            Debug.Log("EXAMPLE TOWN, LIVE TOURIST ARRIVALS, ADMISSION RECEIPTS AND JUNCTION SIGNALS VERIFIED");
        }
    }
}
#endif
