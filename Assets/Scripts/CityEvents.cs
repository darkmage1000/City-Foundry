using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CityFoundry
{
    internal static class Recreation
    {
        public static bool Park(BuildTool use)=>use==BuildTool.Park || use==BuildTool.Playground || use==BuildTool.SportsCourt || use==BuildTool.Plaza || use==BuildTool.Garden;
        public static readonly BuildTool[] Tools={BuildTool.Park,BuildTool.Playground,BuildTool.SportsCourt,BuildTool.Plaza,BuildTool.Garden};
        public static string Name(BuildTool use)=>use switch {
            BuildTool.Park=>"Pocket park",BuildTool.Playground=>"Playground",BuildTool.SportsCourt=>"Sports court",
            BuildTool.Plaza=>"Market plaza",BuildTool.Garden=>"Botanical garden",_=>CityProjects.For(use).Name };
        public static bool Venue(BuildTool use)=>Park(use) || CityProjects.IsProject(use) && use!=BuildTool.Airport;
        public static string Program(BuildTool use)=>use switch {
            BuildTool.Playground=>"Family fun day",BuildTool.SportsCourt or BuildTool.Stadium=>"City sports meet",BuildTool.Garden=>"Garden show",
            BuildTool.Plaza=>"Farmers market",BuildTool.Museum=>"Museum open house",BuildTool.Dock=>"Harbor fair",BuildTool.LaunchPad=>"Launch viewing",_=>"Neighborhood festival" };
        public static int Capacity(BuildTool use)=>use switch {BuildTool.Stadium=>90,BuildTool.LaunchPad=>70,BuildTool.Plaza or BuildTool.Dock=>48,BuildTool.SportsCourt or BuildTool.Museum=>40,BuildTool.Garden=>32,_=>22};
        public static int Fee(BuildTool use)=>Capacity(use)*3;
    }
    internal sealed class CityEvents
    {
        [Serializable] internal sealed class Result
        {
            public string name;
            public int start,end,residents,visitors,takings,fee;
        }
        [Serializable] internal sealed class Snapshot
        {
            public bool booked;
            public int venue,start,price,residents,visitors,takings,pending,last;
            public int[] guests;
            public Result[] history;
        }
        readonly List<Result> history=new();
        readonly HashSet<int> guests=new();
        public IReadOnlyList<Result> History=>history;
        public BuildingLot Venue {get;private set;}
        public int Start {get;private set;}
        public int End=>Start+2;
        public int Month {get;private set;}=1;
        public int Price {get;private set;}
        public int Residents {get;private set;}
        public int Visitors {get;private set;}
        public int Pending {get;private set;}
        public int LastReceipts {get;private set;}
        public int Takings {get;private set;}
        public int Attended=>Residents+Visitors;
        public bool Live=>Venue!=null && Month>=Start && Month<End;
        public bool HasRoom=>Live && Attended<Recreation.Capacity(Venue.Use);
        public bool Interested(int resident)=>HasRoom && !guests.Contains(resident) && (Price<16 || resident%3!=0);
        public bool Promote(int serial)=>HasRoom && Venue.VisitorAccess && serial%(Price>=16?3:Price>0?2:1)==0;
        internal void Schedule(BuildingLot venue,int start,int price)
        {
            Venue=venue; Start=start; Price=price; Residents=Visitors=Takings=0; guests.Clear();
        }
        public void Admit(BuildingLot site,int party,int resident=-1)
        {
            if (site!=Venue || !HasRoom || party<=0) return;
            if (resident>=0 && !guests.Add(resident)) return;
            int count=Math.Min(party,Recreation.Capacity(Venue.Use)-Attended);
            if (resident>=0) Residents+=count; else Visitors+=count;
            Takings+=count*Price; Pending+=count*Price;
        }
        void Close(int month)
        {
            history.Insert(0,new Result {name=Recreation.Program(Venue.Use),start=Start,end=month,residents=Residents,
                visitors=Visitors,takings=Takings,fee=Recreation.Fee(Venue.Use)});
            if (history.Count>6) history.RemoveAt(6);
            Clear();
        }
        internal void Clear() { Venue=null; guests.Clear(); }
        public int Settle(int nextMonth)
        {
            LastReceipts=Pending; Pending=0; Month=nextMonth;
            if (Venue!=null && nextMonth>=End) Close(nextMonth-1);
            return LastReceipts;
        }
        internal int CheckVenue(IReadOnlyList<BuildingLot> sites)
        {
            if (Venue==null || sites.Contains(Venue)) return 0;
            if (Month<Start) { int refund=Recreation.Fee(Venue.Use); Clear(); return refund; }
            Close(Month); return 0;
        }
        internal Snapshot Save(Dictionary<BuildingLot,int> ids)=>new() {booked=Venue!=null,venue=Venue==null?-1:ids[Venue],start=Start,
            price=Price,residents=Residents,visitors=Visitors,takings=Takings,pending=Pending,last=LastReceipts,guests=guests.ToArray(),history=history.ToArray()};
        internal void Restore(Snapshot s,int month,IReadOnlyList<BuildingLot> sites)
        {
            Month=month; if (s==null) return;
            if (s.booked)
            {
                if ((uint)s.venue>=sites.Count || !Recreation.Venue(sites[s.venue].Use) || s.start+2<=month ||
                    (s.price!=0 && s.price!=8 && s.price!=16) || s.residents<0 || s.visitors<0) throw new ArgumentException("Invalid city event");
                Schedule(sites[s.venue],s.start,s.price);
                Residents=s.residents; Visitors=s.visitors; Takings=s.takings;
                foreach (int id in s.guests??Array.Empty<int>()) guests.Add(id);
            }
            Pending=s.pending; LastReceipts=s.last;
            history.AddRange(s.history??Array.Empty<Result>());
        }
    }
    internal sealed partial class CityBudget
    {
        public readonly CityEvents Events=new();
        public string BookEvent(BuildingLot site,int start,int price)
        {
            if (Events.Venue!=null) return "A city event is already booked.";
            if (site==null || !site.Completed || !Recreation.Venue(site.Use) || (!site.VisitorAccess && site.StreetDistrict==0)) return "The venue needs a working street connection.";
            if (start<=Month || start>Month+3 || (price!=0 && price!=8 && price!=16)) return "Choose an upcoming month and a ticket price.";
            int fee=Recreation.Fee(site.Use); if (Cash<fee) return $"Booking needs {Money(fee)}.";
            Cash-=fee; Ledger.current.bookings+=fee; Events.Schedule(site,start,price); return null;
        }
        public bool CancelEvent()
        {
            if (Events.Venue==null || Month>=Events.Start) return false;
            ReturnFee(Recreation.Fee(Events.Venue.Use)); Events.Clear(); return true;
        }
        public void CheckEventVenue(IReadOnlyList<BuildingLot> sites)=>ReturnFee(Events.CheckVenue(sites));
    }
}
