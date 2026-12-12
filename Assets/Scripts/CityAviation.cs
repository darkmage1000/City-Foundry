using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal sealed class CityAviation
    {
        public enum Route { Shuttle, Holiday, Freight }
        public static readonly string[] Names={"Bay shuttle","Island charter","Cargo express"};
        public static int Party(Route route)=>route switch {Route.Shuttle=>8,Route.Holiday=>18,_=>0};
        public static int Capacity(Route route)=>route switch {Route.Shuttle=>3,Route.Freight=>10,_=>0};
        public static int Interval(Route route)=>route switch {Route.Holiday=>52,Route.Freight=>34,_=>30};
        [Serializable] internal sealed class Terminal : FreightTerminal
        {
            public Vector3 center;
            public Route active,scheduled;
            public float time;
            public int arrivals,guests,imports,exports,admissions,party;
            public int[] onboard=new int[5];
            public SightseeingTrip tour;
            [NonSerialized] public BuildingLot lot;
            public bool Connected=>lot!=null && lot.VisitorAccess && lot.Incident==Incident.None;
            public override int ExportCapacity=>Capacity(scheduled);
            public bool Flying=>Connected && time<26;
            public string Phase=>!Connected?"Needs interstate access":time<7?"Approach":time<10?"Landing":time<16?"At gate":time<19?"Takeoff":time<26?"Departing":"Awaiting flight";
            public Vector3 Position
            {
                get
                {
                    float t=time;
                    float runway=t<7?-12-(7-t)*12:t<10?-12*Mathf.Pow((10-t)/3,2):t<16?0:
                        t<19?12*Mathf.Pow((t-16)/3,2):12+(t-19)*12;
                    float air=Mathf.Max(0,Mathf.Abs(runway)-12);
                    return center+new Vector3(runway,.29f+air*.39f,-2.04f);
                }
            }
        }
        [Serializable] internal sealed class Record
        {
            public List<Terminal> fields=new();
            public int[] pending=new int[5];
        }
        public Record Data=new();
        readonly CityBudget budget;
        StreetRoutes streets;
        LevelCrossings crossings;
        public CityAviation(CityBudget b) { budget=b; }
        public Record Save()=>JsonUtility.FromJson<Record>(JsonUtility.ToJson(Data));
        public void Restore(Record saved)
        {
            if (saved==null) return;
            if (saved.pending?.Length!=5 || saved.fields==null) throw new ArgumentException("Invalid flight manifest");
            foreach (var entry in saved.fields)
                if (entry.onboard?.Length!=5 || entry.outbound?.Length!=5 || entry.otherInputs?.Length!=3 ||
                    (uint)entry.order>4 || (uint)entry.active>2 || (uint)entry.scheduled>2 || entry.time<0 || entry.time>=Interval(entry.active) || !float.IsFinite(entry.time))
                    throw new ArgumentException("Invalid airport");
            Data=JsonUtility.FromJson<Record>(JsonUtility.ToJson(saved));
        }
        public void Bind(LotZoning zoning,StreetRoutes routes)
        {
            streets=routes; crossings=zoning.Rail.Crossings;
            foreach (var field in Data.fields) field.lot=null;
            foreach (var site in zoning.Marked)
            {
                if (!site.Completed || site.Use!=BuildTool.Airport) continue;
                var f=Data.fields.Find(t=>t.center==site.Center);
                if (f==null) { f=new Terminal {center=site.Center}; Data.fields.Add(f); }
                f.lot=site;
                if (f.tour!=null)
                {
                    var copy=f.tour;
                    f.tour=routes.Feet.Excursion(site.VisitorEntrance,0,copy.venue,copy.use,site);
                    f.tour?.Resume(copy);
                }
            }
            Data.fields.RemoveAll(t=>t.lot==null);
        }
        public Terminal Transfer(BuildingLot site,StreetRoutes routes,Cargo item,bool export)
        {
            if (routes==null) return null;
            foreach (var f in Data.fields)
                if (f.Connected && (export?f.WaitingCargo<f.ExportCapacity:f.Stock(item)>0) &&
                    routes.RoundTrip(f.lot.VisitorEntrance,site.StreetAddress)) return f;
            return null;
        }
        public int SettleExports(int item)
        {
            int units=Data.pending[item];
            Data.pending[item]=0; return units;
        }
        void Arrive(Terminal f)
        {
            int seats=Party(f.active);
            f.arrivals++; f.guests+=seats;
            if (seats>0)
            {
                budget.Tourism.totalGuests+=seats; budget.Tourism.pendingGuests+=seats;
                budget.Tourism.pendingIncome+=seats*CityTourism.Admission(BuildTool.Airport);
                f.lot.Visitors+=seats;
                if (f.tour==null)
                {
                    f.party=seats;
                    f.tour=streets.Feet.Excursion(f.lot.VisitorEntrance,f.arrivals-1,null,default,f.lot);
                }
            }
            int slots=Capacity(f.active);
            f.Adjust(f.order,Math.Max(0,Math.Min(slots,12-f.Stock(f.order))));
            for (int i=0;i<5 && slots>0;i++)
            {
                int n=Math.Min(slots,f.outbound[i]);
                f.onboard[i]+=n; f.outbound[i]-=n; slots-=n;
            }
        }
        public void Step(float dt)
        {
            if (dt<=0) return;
            foreach (var f in Data.fields)
            {
                if (!f.Connected) continue;
                float remaining=dt;
                while (remaining>0)
                {
                    int interval=Interval(f.active);
                    float end=f.time<10?10:f.time<26?26:interval;
                    float step=Mathf.Min(remaining,end-f.time);
                    if (f.tour!=null && f.tour.Advance(step,f.party,budget,ref f.admissions,crossings)) f.tour=null;
                    remaining-=step;
                    f.time+=step;
                    if (f.time<end) break;
                    if (end==10) Arrive(f);
                    else if (end==26)
                    {
                        for (int i=0;i<5;i++)
                        { Data.pending[i]+=f.onboard[i]; f.exports+=f.onboard[i]; f.onboard[i]=0; }
                    }
                    else { f.time=0; f.active=f.scheduled; }
                }
            }
        }
    }
}
