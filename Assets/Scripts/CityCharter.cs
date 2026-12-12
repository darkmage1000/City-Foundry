using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal sealed class CityCharter
    {
        internal readonly struct Grant
        {
            public readonly string Name,Rule; public readonly int Target,Award;
            public Grant(string name,string rule,int target,int award) { Name=name; Rule=rule; Target=target; Award=award; }
        }
        public static readonly Grant[] Grants={
            new("First neighborhood","Fully service four households.",4,1800),
            new("Main street","Employ four residents in local workplaces.",4,1200),
            new("Clean water","Serve twelve households with clean water and sewer.",12,2000),
            new("Transit connections","Carry twenty passengers by bus, metro or train.",20,1600),
            new("Made locally","Supply five local factory or shop inputs in one month.",5,2200),
            new("First responders","Resolve five actual emergency calls.",5,1500),
            new("Freight railway","Deliver sixteen units of goods by rail.",16,2400),
            new("School district","Educate eight graduates.",8,1800),
            new("City celebrations","Welcome eight guests at one public event.",8,1200),
            new("Growing neighborhoods","Raise six properties to level two or three.",6,2200),
            new("Energy security","Store 500 units of electricity at once.",500,1400),
            new("Regional center","Grow to sixty-four residents.",64,4500)
        };
        [Serializable] internal struct Entry { public int month; public string text; public Vector3 point; public bool locate; }
        [Serializable] internal sealed class Saved { public int earned,claimed,conditions,month; public bool observed; public int[] best; public Entry[] journal; }
        readonly List<Entry> journal=new();
        readonly int[] best=new int[Grants.Length];
        public IReadOnlyList<Entry> Journal=>journal;
        int earned,claimed,conditions,knownMonth;
        bool observed;
        public int Progress(int i)=>best[i];
        public bool Earned(int i)=>(earned&(1<<i))!=0;
        public bool Claimed(int i)=>(claimed&(1<<i))!=0;
        public int Available { get { int n=0; for (int i=0;i<Grants.Length;i++) if (Earned(i) && !Claimed(i)) n++; return n; } }
        internal void Log(int month,string text,Vector3? point=null)
        {
            journal.Insert(0,new Entry {month=month,text=text,locate=point.HasValue,point=point??default});
            if (journal.Count>48) journal.RemoveAt(48);
        }
        void Measure(int id,int value,int month)
        {
            var grant=Grants[id]; best[id]=Mathf.Max(best[id],Mathf.Min(grant.Target,value));
            if (!Earned(id) && best[id]>=grant.Target) { earned|=1<<id; Log(month,grant.Name+" grant available   ·   "+CityBudget.Money(grant.Award)); }
        }
        public void Observe(CitySave.World w)
        {
            var budget=w.Budget; int month=budget.Month,supplied=0,clean=0,jobs=0,local=0,freight=0,power=0,guests=0;
            Vector3? exposedHome=null;
            foreach (var lot in w.Zoning.Marked)
            {
                if (!lot.Completed) continue;
                int homes=UrbanDensity.Homes(lot.Use);
                if (homes>0 && lot.WaterPollution>=20 && exposedHome==null) exposedHome=lot.Center;
                if (lot.Supply==Supply.All) supplied+=homes;
                if ((lot.Supply&(Supply.Water|Supply.Sewage))==(Supply.Water|Supply.Sewage) && lot.WaterPollution<8) clean+=homes;
                if (lot.Use==BuildTool.Battery) power+=lot.Reserve;
            }
            foreach (var r in w.People.People) if (r.Work!=null) jobs++;
            foreach (var n in budget.Trade.Local) local+=n;
            foreach (var n in w.RailCargo.Delivered) freight+=n;
            foreach (var e in budget.Events.History) guests=Mathf.Max(guests,e.residents+e.visitors);
            Measure(0,supplied,month); Measure(1,jobs,month); Measure(2,clean,month);
            Measure(3,w.Buses.Boardings+w.RailPeople.Boardings,month); Measure(4,local,month); Measure(5,w.Fleet.Resolved,month);
            Measure(6,freight,month); Measure(7,w.Education.Graduates,month); Measure(8,Mathf.Max(guests,budget.Events.Attended),month);
            Measure(9,budget.Quality.Levels[1]+budget.Quality.Levels[2],month); Measure(10,power,month); Measure(11,w.People.People.Count,month);
            var util=w.Zoning.Utilities; int next=0;
            void Condition(int bit,bool active,string opened,string closed,Vector3? point=null)
            {
                if (active) next|=1<<bit;
                bool before=(conditions&(1<<bit))!=0;
                if (active!=before && (observed || active)) Log(month,active?opened:closed,active?point:null);
            }
            Condition(0,util.Power.Served<util.Power.Demand,"Electricity supply fell below demand.","Full electricity service restored.");
            Condition(1,util.Water.Served<util.Water.Demand,"Water supply fell below demand.","Water supply meets demand again.");
            Condition(2,util.Sewage.Served<util.Sewage.Demand,"Sewage treatment fell below demand.","Sewage treatment meets demand again.");
            Condition(3,util.Quality.ExposedHomes>0,"Contaminated water reached homes.","Household water contamination cleared.",exposedHome);
            Condition(4,budget.Events.Live,"A public event opened.","The public event closed.",budget.Events.Venue?.Center);
            Condition(5,w.Sanitation.Capacity>0 && w.Sanitation.Stored>=w.Sanitation.Capacity && w.Sanitation.Waiting>0,"Landfills are full and bins are waiting.","Landfill capacity or collection recovered.");
            if (knownMonth!=month)
            {
                var forecast=CoastalWeather.At(month);
                if (forecast.Kind==WeatherKind.Heat || forecast.Kind==WeatherKind.Storm || forecast.Kind==WeatherKind.Snow)
                    Log(month,forecast.Name+"   ·   "+forecast.Effect);
                knownMonth=month;
            }
            conditions=next; observed=true;
        }
        internal int Claim(int id)
        {
            if ((uint)id>=Grants.Length || !Earned(id) || Claimed(id)) return 0;
            claimed|=1<<id; return Grants[id].Award;
        }
        public Saved Save()=>new() {earned=earned,claimed=claimed,conditions=conditions,observed=observed,month=knownMonth,best=(int[])best.Clone(),journal=journal.ToArray()};
        public void Restore(Saved s)
        {
            if (s==null) return;
            if ((s.claimed&~s.earned)!=0 || s.journal?.Length>48) throw new ArgumentException("Invalid city charter");
            earned=s.earned; claimed=s.claimed; conditions=s.conditions; observed=s.observed; knownMonth=s.month;
            if (s.best!=null) Array.Copy(s.best,best,Math.Min(s.best.Length,best.Length));
            journal.AddRange(s.journal??Array.Empty<Entry>());
        }
    }
    internal sealed partial class CityBudget
    {
        internal void ClaimGrant(CityCharter charter,int id)
        {
            int award=charter.Claim(id); if (award<=0) return;
            MatchGrant(award); charter.Log(Month,$"{CityCharter.Grants[id].Name} grant received   ·   {Money(award)}");
        }
    }
}
