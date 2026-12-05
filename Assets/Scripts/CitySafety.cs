using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal enum Incident { None, Fire, Crime, Illness, Death, Repairs }

    internal sealed partial class CitySafety
    {
        public const float Reach = 36;
        internal MunicipalFleet Fleet;
        internal CityFunding Funding=new();
        public float Radius=>Reach*Funding.OutputPercent(Department.Emergency)/100f;
        const int TickSeconds = 5;
        readonly System.Random random;
        readonly List<BuildingLot> stations = new(), calls = new();
        readonly HashSet<BuildingLot> busy = new();
        readonly int[] counts = new int[(int)Incident.Repairs + 1];
        double remainder;
        int tick;
        public int Deaths { get; private set; }
        public int Active { get; private set; }
        public int Count(Incident kind) => counts[(int)kind];
        public CitySafety() : this(new System.Random()) { }
        internal CitySafety(System.Random random) { this.random = random; }

        public static bool IsStation(BuildTool tool) => tool >= BuildTool.Firehouse && tool <= BuildTool.Cemetery;
        public static string Name(BuildTool tool) => tool switch {
            BuildTool.Firehouse => "Fire station", BuildTool.Police => "Police station", BuildTool.Clinic => "Clinic",
            BuildTool.Cemetery => "Cemetery", _ => tool.ToString()
        };
        public static string Label(Incident kind) => kind switch {
            Incident.Death => "Awaiting deathcare", Incident.Repairs => "Fire damage under repair",
            Incident.None => "No active incident", _ => kind.ToString()
        };
        internal static BuildTool Needed(Incident kind) => kind switch {
            Incident.Fire => BuildTool.Firehouse, Incident.Crime => BuildTool.Police,
            Incident.Illness => BuildTool.Clinic, Incident.Death => BuildTool.Cemetery, _ => BuildTool.Road
        };
        public static Supply Required(BuildTool tool) => tool switch {
            BuildTool.Firehouse => Supply.Power | Supply.Water, BuildTool.Police => Supply.Power,
            BuildTool.Clinic => Supply.All, _ => Supply.None
        };
        public static bool Online(BuildingLot lot) => lot.Completed && lot.StreetDistrict != 0 &&
            (lot.Supply & Required(lot.Use)) == Required(lot.Use);

        bool Covers(BuildingLot station, BuildingLot lot) => station.Use == Needed(lot.Incident) &&
            station.StreetDistrict == lot.StreetDistrict && (station.Center - lot.Center).sqrMagnitude <= Radius * Radius;

        public void Refresh(IReadOnlyList<BuildingLot> lots)
        {
            stations.Clear();
            foreach (var lot in lots)
                if (IsStation(lot.Use) && Online(lot)) stations.Add(lot);
            foreach (var lot in lots)
            {
                if (!lot.Completed || !CityBudget.IsZone(lot.Use)) continue;
                lot.Coverage = 0;
                foreach (var station in stations)
                    if (station.StreetDistrict == lot.StreetDistrict && (station.Center - lot.Center).sqrMagnitude <= Radius * Radius &&
                        (Fleet==null || Fleet.Connected(station,lot)))
                        lot.Coverage |= 1 << (station.Use - BuildTool.Firehouse);
                if (lot.Responder != null && (!stations.Contains(lot.Responder) || !Covers(lot.Responder, lot)))
                    lot.Responder = null;
            }
            Recount(lots);
        }

        internal void Recount(IReadOnlyList<BuildingLot> lots)
        {
            Array.Clear(counts, 0, counts.Length);
            Active = 0;
            foreach (var lot in lots)
                if (lot.Incident != Incident.None) { counts[(int)lot.Incident]++; Active++; }
        }

        public static bool HasCover(BuildingLot lot, BuildTool station) =>
            (lot.Coverage & (1 << (station - BuildTool.Firehouse))) != 0;

        public string Describe(BuildingLot lot)
        {
            if (IsStation(lot.Use))
            {
                if (!lot.Completed) return Name(lot.Use) + " under construction";
                if (lot.StreetDistrict == 0) return Name(lot.Use) + " needs street access";
                if (Online(lot) && Fleet!=null) return $"{Name(lot.Use)} · {Fleet.Assigned(lot)}/1 crew dispatched · {Radius:0} m reach";
                if (Online(lot)) return $"{Name(lot.Use)} online · one crew · {Radius:0} m reach";
                return $"{Name(lot.Use)} offline · needs {Required(lot.Use) & ~lot.Supply}";
            }
            if (lot.Incident == Incident.None && lot.Completed && CityBudget.IsZone(lot.Use))
            {
                if (lot.Coverage == 0) return "No active incident · no local emergency coverage";
                string coverage = (HasCover(lot, BuildTool.Firehouse) ? "Fire  " : "") +
                    (HasCover(lot, BuildTool.Police) ? "Police  " : "") + (HasCover(lot, BuildTool.Clinic) ? "Clinic  " : "") +
                    (HasCover(lot, BuildTool.Cemetery) ? "Deathcare" : "");
                return "No active incident · Covered by " + coverage.TrimEnd();
            }
            if (lot.Incident == Incident.None || lot.Incident == Incident.Repairs) return Label(lot.Incident);
            string service = Name(Needed(lot.Incident));
            var crew=Fleet?.Responding(lot);
            string response = crew!=null ? $"{MunicipalFleet.Name(crew.Home.Use)} #{crew.Id} · {crew.Job}" : lot.Responder != null ? service + " responding" :
                HasCover(lot, Needed(lot.Incident)) ? "Waiting for a free crew" : "Needs " + service.ToLowerInvariant() + " coverage";
            return Label(lot.Incident) + " · " + response;
        }

        internal void SetIncident(BuildingLot lot, Incident kind)
        {
            lot.Incident = kind;
            lot.IncidentTick = tick;
            lot.Responder = null;
            if (kind == Incident.None) lot.NextRiskTick = tick + 6;
            if (kind == Incident.Death) Deaths++;
        }

        Incident NewIncident(BuildingLot lot)
        {
            bool home = UrbanDensity.IsHome(lot.Use);
            double fire = CityTrade.IsIndustry(lot.Use) && lot.Use != BuildTool.Farm ? .018 : .005;
            if ((lot.Supply & Supply.Water) == 0) fire *= 2;
            double crime = UrbanDensity.IsRetail(lot.Use) ? .018 : .008;
            double illness = home ? ((lot.Supply & (Supply.Water | Supply.Sewage)) == (Supply.Water | Supply.Sewage) ? .009 : .035) : 0;
            if (home) illness += .0007*lot.WaterPollution + .0006 * lot.Pollution + .00035 * Math.Max(0,lot.Noise-35);
            if (home && (lot.Policies & LocalPolicy.SmokeAlarms)!=0) fire *= .5;
            if (home && (lot.Policies & LocalPolicy.HealthOutreach)!=0) illness *= .65;
            if (HasCover(lot, BuildTool.Firehouse)) fire *= .3;
            if (HasCover(lot, BuildTool.Police)) crime *= .3;
            if (HasCover(lot, BuildTool.Clinic)) illness *= .3;
            double roll = random.NextDouble();
            if (roll < fire) return Incident.Fire;
            if (roll < fire + crime) return Incident.Crime;
            if (roll < fire + crime + illness) return Incident.Illness;
            return home && roll < fire + crime + illness + .0015 ? Incident.Death : Incident.None;
        }

        public bool Advance(float seconds, IReadOnlyList<BuildingLot> lots)
        {
            remainder += seconds;
            bool changed = false;
            while (remainder >= TickSeconds)
            {
                remainder -= TickSeconds;
                tick++;
                changed |= Step(lots);
            }
            if (changed) Recount(lots);
            return changed;
        }

        bool Step(IReadOnlyList<BuildingLot> lots)
        {
            bool changed = false;
            busy.Clear();
            calls.Clear();
            foreach (var lot in lots)
            {
                if (!lot.Completed || !CityBudget.IsZone(lot.Use)) continue;
                Incident before = lot.Incident;
                int age = tick - lot.IncidentTick;
                if (before == Incident.None)
                {
                    if (tick < lot.NextRiskTick) continue;
                    var kind = NewIncident(lot);
                    if (kind != Incident.None) SetIncident(lot, kind);
                }
                else if (lot.Responder!=null && Fleet?.Responding(lot)?.Phase==CrewPhase.Working) continue;
                else if (lot.Responder!=null && Fleet==null)
                {
                    if (tick - lot.DispatchTick >= (Funding.Rate(Department.Emergency)<100?3:2)) SetIncident(lot, Incident.None);
                    else busy.Add(lot.Responder);
                }
                else if (before == Incident.Fire && age >= 7) SetIncident(lot, Incident.Repairs);
                else if (before == Incident.Repairs && age >= 9 || before == Incident.Crime && age >= 8)
                    SetIncident(lot, Incident.None);
                else if (before == Incident.Illness && age >= 9)
                    SetIncident(lot, random.NextDouble() < (lot.Supply == Supply.All ? .15 : .45) ? Incident.Death : Incident.None);
                changed |= before != lot.Incident;
                if (Needed(lot.Incident) != BuildTool.Road && lot.Responder == null) calls.Add(lot);
            }
            if (Fleet!=null) return changed;
            // Oldest pending call has first choice of the nearest available matching crew.
            calls.Sort((a,b) => a.IncidentTick.CompareTo(b.IncidentTick));
            foreach (var lot in calls)
            {
                float best = float.PositiveInfinity;
                foreach (var station in stations)
                {
                    if (busy.Contains(station) || !Covers(station, lot)) continue;
                    float distance = (station.Center - lot.Center).sqrMagnitude;
                    if (distance >= best) continue;
                    lot.Responder = station;
                    best = distance;
                }
                if (lot.Responder == null) continue;
                busy.Add(lot.Responder);
                lot.DispatchTick = tick;
                changed = true;
            }
            return changed;
        }
    }
}
