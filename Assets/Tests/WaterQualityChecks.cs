#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class WaterQualityChecks
    {
        [MenuItem("City Foundry/Tests/Check coastal water quality")]
        public static void Run()
        {
            void Check(bool yes,string why) { if (!yes) throw new Exception(why); }
            var lots=new List<BuildingLot>(); var net=new Dictionary<BuildingLot,int>(); var services=new CityServices();
            BuildingLot Add(BuildTool use,float z)
            {
                var s=new BuildingLot(new Vector3(73,0,z),Vector3.right,Vector3.forward,2,waterfrontFrontage:true);
                s.Mark(use,0); s.Grow(60); lots.Add(s); net[s]=1; return s;
            }
            Add(BuildTool.Power,0); var intake=Add(BuildTool.Water,10); var outfall=Add(BuildTool.Sewage,0);
            var tower=Add(BuildTool.WaterTower,8);
            for (int i=0;i<10;i++) Add(BuildTool.Apartments,-5);
            services.Recalculate(lots,net,net);
            int dirty=intake.WaterPollution;
            Check(dirty>50 && services.Quality.Sample(-10)==0 && services.Quality.ExposedHomes==40,"Current carries discharge downstream into an intake and homes");
            services.AdvanceReserves(2); Check(tower.StoredContaminant>0 && tower.Reserve>0,"Tank retains water quality at fill");
            net.Remove(intake); services.Recalculate(lots,net,net);
            Check(tower.StorageFlow<0 && lots[4].WaterPollution==dirty,"Stored water retains its quality during discharge");
            net[intake]=1; net.Remove(outfall); Add(BuildTool.Reclamation,0); services.Recalculate(lots,net,net);
            Check(intake.WaterPollution<10 && services.Quality.ExposedHomes==0 && services.Sewage.Capacity==WaterQuality.ReclaimedCapacity,"Advanced treatment protects downstream households");
            Check(Waterfront.Required(BuildTool.Reclamation),"Reclamation needs shoreline frontage");
            var upstream=Add(BuildTool.Water,-8); services.Recalculate(lots,net,net); Check(upstream.WaterPollution==0,"Upstream intake stays clean");
            Debug.Log("COASTAL CURRENT, INTAKE CONTAMINATION, TANK MIXING AND ADVANCED RECLAMATION VERIFIED");
        }
    }
}
#endif
