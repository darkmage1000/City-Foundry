#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class CityDispatchChecks
    {
        [MenuItem("City Foundry/Tests/Check municipal dispatch")]
        public static void Run()
        {
            void Check(bool yes,string why) { if (!yes) throw new Exception(why); }
            var w=ExampleTown.Create(); var streets=new StreetRoutes();
            w.Buses.Attach(streets); streets.Rebuild(w.Roads,w.Zoning);
            var lots=w.Zoning.Marked; var fleet=w.Fleet;
            fleet.Bind(streets,lots); w.Safety.Fleet=w.Sanitation.Fleet=fleet; w.Safety.Refresh(lots);
            var station=lots.First(site=>site.Use==BuildTool.Firehouse);
            var a=lots.First(site=>CityBudget.IsZone(site.Use) && CitySafety.HasCover(site,BuildTool.Firehouse));
            w.Safety.SetIncident(a,Incident.Fire); w.Safety.Refresh(lots);
            fleet.Step(0,null); Check(fleet.Units.Count==0,"Pause prevents truck dispatch");
            fleet.Step(.05f,null); var engine=fleet.Units.Single();
            Check(engine.Home==station && engine.To==a && a.Incident==Incident.Fire,"Connected fire crew dispatched to active call");
            var snap=w.Capture(Vector3.zero,30);
            var loaded=JsonUtility.FromJson<CitySave>(JsonUtility.ToJson(snap)).Restore();
            var restored=loaded.Fleet.Units.Single();
            Check(restored.Id==engine.Id && (engine.Position-restored.Position).sqrMagnitude<.00001f && restored.To.Responder==restored.Home,"Saved en-route response");
            var delayedTarget=restored.To;
            loaded.Safety.Advance(35,loaded.Zoning.Marked);
            Check(restored.To.Incident==Incident.Repairs,"An engine delayed en route cannot prevent fire damage");
            for (int i=0;i<2000 && loaded.Fleet.LateArrivals==0;i++) loaded.Fleet.Step(.05f,null);
            Check(loaded.Fleet.LateArrivals==1 && delayedTarget.Incident==Incident.Repairs,"Report a late response without clearing repairs");
            for (int i=0;i<2000 && fleet.Units.Count>0;i++) fleet.Step(.05f,null);
            Check(fleet.Resolved==1 && fleet.Arrivals==1 && fleet.ResponseTotal>0 && a.Incident==Incident.None && fleet.Assigned(station)==0,"Travel, treatment, return and released bay");
            Check(fleet.Practice(station)==null && fleet.Practice(station)!=null,"A practice run occupies exactly one crew");
            for (int i=0;i<2000 && fleet.Units.Count>0;i++) fleet.Step(.05f,null);
            Check(fleet.Exercises==1 && fleet.Resolved==1,"Practice does not count as an emergency");
            a.Trash=14;
            var land=lots.First(site=>site.Use==BuildTool.Landfill);
            for (int i=0;i<3000 && fleet.BinsDelivered==0;i++) fleet.Step(.05f,null);
            Check(a.Trash==0 && land.Trash==14 && fleet.BinsDelivered==14 && fleet.LoadsDelivered==1,"Bins travel aboard a refuse truck to storage");
            fleet.ToggleEmpty(land); a.Trash=8;
            for (int i=0;i<100;i++) fleet.Step(.05f,null);
            Check(a.Trash==8 && fleet.Assigned(land)==0,"An emptying landfill withdraws collection");
            var saved=w.Capture(Vector3.zero,30).Restore();
            Check(saved.Fleet.Emptying(saved.Zoning.Marked.First(site=>site.Use==BuildTool.Landfill)) && saved.Fleet.Exercises==1 && saved.Fleet.BinsDelivered==14,"Operational history and depot instructions persist");
            // Delete the destination mid-trip. Detection releases its reservation and the station's bay.
            fleet.ToggleEmpty(land); fleet.Step(1,null); Check(fleet.Units.Count==1,"Collection restarted");
            fleet.Bind(streets,lots.Where(p=>p!=a).ToArray());
            Check(fleet.Units.Count==0,"Removing a target recalls the unit");
            Debug.Log("MUNICIPAL DISPATCH, PRACTICE, REFUSE TRUCKS AND PERSISTENCE VERIFIED");
        }
    }
}
#endif
