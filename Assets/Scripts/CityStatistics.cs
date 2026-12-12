using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal sealed class TrafficSurvey
    {
        internal struct Segment
        {
            public int Vehicles;
            public float MeanRatio;
            public int Flow=>Vehicles==0 ? 100 : Mathf.RoundToInt(100*MeanRatio);
        }
        Segment[] segments=System.Array.Empty<Segment>();
        public int PeakSegment { get; private set; }=-1;
        public int Vehicles { get; private set; }
        public int Flow { get; private set; }=100;
        float total;
        public Segment this[int i]=>i>=0 && i<segments.Length ? segments[i] : default;
        public void Begin(int count)
        {
            if (segments.Length!=count) segments=new Segment[count];
            else System.Array.Clear(segments,0,count);
            Vehicles=0; total=0; PeakSegment=-1;
        }
        public void Record(RoadNetwork roads,Vector3 point,float speed,float limit)
        {
            int i=roads.PickSegment(point);
            if (i<0 || i>=segments.Length || limit<=0) return;
            float ratio=Mathf.Clamp01(speed/limit);
            ref var s=ref segments[i];
            s.Vehicles++; s.MeanRatio+=(ratio-s.MeanRatio)/s.Vehicles;
            Vehicles++; total+=ratio;
        }
        public void Finish()
        {
            Flow=Vehicles>0 ? Mathf.RoundToInt(100*total/Vehicles) : 100;
            for (int i=0;i<segments.Length;i++)
                if (segments[i].Vehicles>0 && (PeakSegment<0 || segments[i].Flow<segments[PeakSegment].Flow))
                    PeakSegment=i;
        }
        public static Color ColorFor(Segment s)=>MapMesh.Tint(s.Vehicles==0 ? 0x82a69c :
            s.Flow<40 ? 0xba4e42 : s.Flow<75 ? 0xe6ad4d : 0x4eac83);
    }

    internal sealed partial class CityStatistics
    {
        [System.Serializable]
        internal struct RailwayReport
        {
            public int visitorsIn,visitorsOut,incomingCargo,outgoingCargo;
            public double queueSeconds;
            public RailwayReport Since(RailwayReport old)=>new RailwayReport {
                visitorsIn=visitorsIn-old.visitorsIn,visitorsOut=visitorsOut-old.visitorsOut,
                incomingCargo=incomingCargo-old.incomingCargo,outgoingCargo=outgoingCargo-old.outgoingCargo,
                queueSeconds=System.Math.Max(0,queueSeconds-old.queueSeconds)
            };
        }
        RailwayReport previousRegional;
        [System.Serializable]
        internal struct Month
        {
            public int Number, Population, Employed, Qualified, Tax, Expenses, Trips, Flow,Visitors,Happiness;
            public long Cash, Net, Trade;
            public string atlas;
            public bool hasRailReport;
            public RailwayReport railway;
            public int RailTrips, ResolvedCalls, BinsDelivered, FreightUnits, StoredPower, StoredWater, ExposedHomes;
        }
        readonly List<Month> months=new();
        int lastBoardings, lastRail, lastCalls, lastBins, lastFreight;
        public IReadOnlyList<Month> Months=>months;
        public void Record(int number,CityBudget budget,Residents residents,CityBuses buses,TrafficSurvey traffic,CitySave.World world=null)
        {
            if (months.Count>0 && months[^1].Number>=number) return;
            var m=new Month { Number=number, Population=residents.People.Count, Tax=budget.MonthlyTax, Expenses=budget.OperatingExpenses,
                Cash=budget.Cash, Net=budget.LastNet, Trade=budget.Trade.ExportIncome-budget.Trade.ImportCost,
                Trips=buses.Boardings-lastBoardings, Flow=traffic.Flow,Visitors=budget.Tourism.lastGuests,Happiness=budget.Quality.Average };
            if (world!=null)
            {
                m.atlas=CityAtlas.Pack(CityAtlas.Survey(world));
                int freight=0;
                foreach (int units in world.RailCargo.Delivered) freight+=units;
                int Delta(int current,ref int previous)
                {
                    int change=Mathf.Max(0,current-previous);
                    previous=current;
                    return change;
                }
                var regional=world.Zoning.Rail.Region;
                var totals=new RailwayReport {visitorsIn=regional.Arrived,visitorsOut=regional.Departed,
                    incomingCargo=regional.Delivered,outgoingCargo=regional.Collected,queueSeconds=world.Zoning.Rail.Crossings.QueuedSeconds};
                m.hasRailReport=true; m.railway=totals.Since(previousRegional); previousRegional=totals;
                m.RailTrips=Delta(world.RailPeople.Boardings,ref lastRail);
                m.ResolvedCalls=Delta(world.Fleet.Resolved,ref lastCalls);
                m.BinsDelivered=Delta(world.Fleet.BinsDelivered,ref lastBins);
                m.FreightUnits=Delta(freight,ref lastFreight);
                foreach (var lot in world.Zoning.Marked)
                {
                    if (lot.Use==BuildTool.Battery) m.StoredPower+=lot.Reserve;
                    if (lot.Use==BuildTool.WaterTower) m.StoredWater+=lot.Reserve;
                }
                m.ExposedHomes=world.Zoning.Utilities.Quality.ExposedHomes;
            }
            foreach (var r in residents.People)
            {
                if (r.Work!=null) m.Employed++;
                if (Offices.Qualification(r.Home)>0) m.Qualified++;
            }
            lastBoardings=buses.Boardings;
            if (months.Count==24) months.RemoveAt(0);
            months.Add(m);
        }
    }
}
