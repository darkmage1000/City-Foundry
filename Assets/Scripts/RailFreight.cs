using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CityFoundry
{
    internal sealed class RailFreight
    {
        internal sealed class Shipment
        {
            public RailShuttle Train;
            public BuildingLot Source,Destination;
            public Cargo Type;
            public int Count;
        }
        [Serializable] internal sealed class Saved
        {
            public int[] delivered;
            public Record[] manifests;
        }
        [Serializable] internal struct Record { public int train,source,destination,count; public Cargo cargo; }
        readonly Dictionary<BuildingLot,Vector2Int> terminals=new();
        readonly Dictionary<RailShuttle,Shipment> manifests=new();
        readonly List<RailShuttle> recalled=new();
        public const int WagonCapacity=8;
        public readonly int[] Delivered=new int[5];
        public IEnumerable<Shipment> Shipments=>manifests.Values;
        public int Count=>manifests.Count;
        public bool Stop(BuildingLot site,out Vector2Int cell)=>terminals.TryGetValue(site,out cell);
        public void Bind(CityRail rail,IReadOnlyList<BuildingLot> lots)
        {
            terminals.Clear();
            foreach (var lot in lots)
            {
                if (lot.Use!=BuildTool.Warehouse || !Warehousing.Online(lot)) continue;
                float best=Warehousing.RailReach*Warehousing.RailReach;
                foreach (var cell in rail.Stations)
                {
                    float distance=(RoadNetwork.World(cell)-lot.Center).sqrMagnitude;
                    if (distance>best || !rail.Trains.Any(train=>train.Serves(cell))) continue;
                    best=distance; terminals[lot]=cell;
                }
            }
            recalled.Clear();
            foreach (var entry in manifests)
            {
                var s=entry.Value;
                if (!terminals.TryGetValue(s.Source,out var a) || !terminals.TryGetValue(s.Destination,out var b) ||
                    a==b || !entry.Key.Serves(a) || !entry.Key.Serves(b) || !rail.Trains.Contains(entry.Key))
                    recalled.Add(entry.Key);
            }
            foreach (var train in recalled) Release(manifests[train],false);
            rail.Freight=this;
        }
        public Shipment Aboard(RailShuttle t)=>manifests.TryGetValue(t,out var job)?job:null;
        void Book(RailShuttle t,BuildingLot source,BuildingLot to,int amount)
        {
            source.FreightStock-=amount; source.OutgoingCargo+=amount; to.IncomingCargo+=amount;
            manifests.Add(t,new Shipment {Train=t,Source=source,Destination=to,Count=amount,Type=source.WarehouseCargo});
        }
        void Release(Shipment s,bool arrived)
        {
            s.Source.OutgoingCargo-=s.Count; s.Destination.IncomingCargo-=s.Count;
            if (arrived) { s.Destination.FreightStock+=s.Count; Delivered[(int)s.Type]+=s.Count; }
            else s.Source.FreightStock+=s.Count;
            manifests.Remove(s.Train);
        }
        public void Arrive(RailShuttle train,Vector2Int station)
        {
            if (manifests.TryGetValue(train,out var current))
            {
                if (terminals[current.Destination]!=station) return;
                Release(current,true);
            }
            foreach (var origin in terminals)
            {
                var from=origin.Key;
                if (origin.Value!=station || from.FreightStock<=0 || from.WarehouseMode!=WarehouseMode.Ship) continue;
                BuildingLot selected=null; int largest=0;
                foreach (var dest in terminals)
                {
                    var to=dest.Key;
                    if (dest.Value==station || !train.Serves(dest.Value) || to.WarehouseMode!=WarehouseMode.Receive || to.WarehouseCargo!=from.WarehouseCargo) continue;
                    int room=Warehousing.Space(to);
                    if (room<=largest) continue;
                    largest=room; selected=to;
                }
                if (selected==null) continue;
                Book(train,from,selected,Mathf.Min(WagonCapacity,Mathf.Min(largest,from.FreightStock))); return;
            }
        }
        internal Saved Save(CityRail rail,Dictionary<BuildingLot,int> ids)
        {
            var trains=rail.Trains.ToList();
            return new Saved {delivered=(int[])Delivered.Clone(),manifests=manifests.Values.Select(s=>new Record {train=trains.IndexOf(s.Train),
                source=ids[s.Source],destination=ids[s.Destination],count=s.Count,cargo=s.Type}).ToArray()};
        }
        internal void Restore(Saved data,CityRail rail,IReadOnlyList<BuildingLot> lots)
        {
            Bind(rail,lots);
            if (data==null) return;
            if (data.delivered!=null && data.delivered.Length!=0)
            {
                if (data.delivered.Length!=Delivered.Length || data.delivered.Any(n=>n<0)) throw new ArgumentException("Invalid rail deliveries");
                data.delivered.CopyTo(Delivered,0);
            }
            foreach (var s in data.manifests??Array.Empty<Record>())
            {
                if (s.count<1 || s.count>WagonCapacity || (uint)s.train>=rail.Trains.Count || (uint)s.source>=lots.Count ||
                    (uint)s.destination>=lots.Count || (uint)s.cargo>4) throw new ArgumentException("Invalid rail manifest");
                var from=lots[s.source]; var to=lots[s.destination]; var train=rail.Trains[s.train];
                if (!Stop(from,out var a) || !Stop(to,out var b) || a==b || !train.Serves(a) || !train.Serves(b) ||
                    from.WarehouseCargo!=s.cargo || to.WarehouseCargo!=s.cargo || Warehousing.Space(to)<s.count || Warehousing.Space(from)<s.count)
                    throw new ArgumentException("Unreachable rail manifest");
                // The saved stock already excludes freight riding the train.
                from.FreightStock+=s.count;
                Book(train,from,to,s.count);
            }
        }
    }
}
