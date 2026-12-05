using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal sealed class WaterQuality
    {
        internal readonly struct Discharge
        {
            public readonly float Z,Strength;
            public Discharge(float z,float strength) { Z=z; Strength=strength; }
        }
        readonly List<Discharge> outlets=new();
        public IReadOnlyList<Discharge> Outlets=>outlets;
        public int ExposedHomes {get;private set;}
        public int WorstIntake {get;private set;}
        public int Revision {get;private set;}
        int signature;
        public const int ReclaimedCapacity=180;
        public static bool Treats(BuildTool use)=>use==BuildTool.Sewage || use==BuildTool.Reclamation;
        public static int Capacity(BuildTool use)=>use==BuildTool.Reclamation?ReclaimedCapacity:CityServices.TreatmentCapacity;
        public float Sample(float z,float offshore=0)
        {
            float level=0;
            foreach (var s in outlets)
            {
                float downstream=z-s.Z;
                if (downstream<=-3 || downstream>=100) continue;
                float downstreamFalloff=downstream<0?1+downstream/3:1-downstream/100;
                level+=s.Strength*downstreamFalloff*Mathf.Clamp01(1-offshore/22);
            }
            return Mathf.Clamp(level,0,100);
        }
        // The coastal current carries residual discharge north. Each pipe network draws the
        // blend at its own intakes and from the water physically stored in its tanks.
        public void Survey(IReadOnlyList<BuildingLot> lots,Dictionary<BuildingLot,int> pipes,Func<int,int> treated,int pumpOutput)
        {
            outlets.Clear(); ExposedHomes=WorstIntake=0;
            var treatment=new Dictionary<int,int>();
            foreach (var site in lots)
                if (Treats(site.Use) && (site.Supply&Supply.Sewage)!=0 && pipes.TryGetValue(site,out int id))
                { treatment.TryGetValue(id,out int total); treatment[id]=total+Capacity(site.Use); }
            int hash=17;
            foreach (var site in lots)
            {
                if (!Treats(site.Use) || (site.Supply&Supply.Sewage)==0 || !pipes.TryGetValue(site,out int id)) continue;
                float flow=treated(id)*(float)Capacity(site.Use)/treatment[id];
                if (flow<=0) continue;
                float strength=Mathf.Min(95,flow*2.2f)*(site.Use==BuildTool.Reclamation?.085f:1f);
                outlets.Add(new Discharge(site.Center.z,strength)); hash=unchecked(hash*31+site.Center.z.GetHashCode()+strength.GetHashCode());
            }
            var inputs=new Dictionary<int,(double mass,int units)>();
            var raw=new Dictionary<int,(double mass,int units)>();
            foreach (var site in lots)
            {
                site.WaterPollution=0;
                if (!pipes.TryGetValue(site,out int id)) continue;
                inputs.TryGetValue(id,out var total);
                if (site.Use==BuildTool.Water && (site.Supply&Supply.Water)!=0)
                {
                    int level=Mathf.RoundToInt(Sample(site.Center.z)); WorstIntake=Mathf.Max(WorstIntake,level);
                    raw.TryGetValue(id,out var previous);
                    raw[id]=(previous.mass+pumpOutput*level,previous.units+pumpOutput);
                }
                else if (site.Use==BuildTool.WaterTower && site.StorageFlow<0 && site.Reserve>0)
                {
                    int delivered=-site.StorageFlow;
                    inputs[id]=(total.mass+delivered*site.StoredContaminant/site.Reserve,total.units+delivered);
                }
            }
            foreach (var site in lots)
            {
                if (!pipes.TryGetValue(site,out int id) || (site.Supply&Supply.Water)==0) continue;
                raw.TryGetValue(id,out var pumps); inputs.TryGetValue(id,out var tanks);
                site.RefillPollution=pumps.units>0?(float)(pumps.mass/pumps.units):0;
                int total=pumps.units+tanks.units;
                site.WaterPollution=total==0?0:Mathf.RoundToInt((float)((pumps.mass+tanks.mass)/total));
                if (site.Use==BuildTool.Water) site.WaterPollution=Mathf.RoundToInt(Sample(site.Center.z));
                if (site.WaterPollution>=20) ExposedHomes+=UrbanDensity.Homes(site.Use);
            }
            foreach (var site in lots)
            {
                if (site.Use==BuildTool.Water || Treats(site.Use) || site.WaterPollution>=20)
                    hash=unchecked(hash*31+site.Center.GetHashCode()+(site.WaterPollution>=20?1:0));
            }
            if (hash!=signature) { signature=hash; Revision++; }
        }
        public static string Level(int pollution)=>pollution<8?"Clean":pollution<20?"Trace discharge":pollution<45?"Contaminated":"Heavily contaminated";
    }
}
