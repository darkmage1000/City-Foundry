using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal sealed partial class CityEducation
    {
        internal CityFunding Funding=new();
        public int FundedSeats(BuildTool school)=>Funding.Capacity(Department.Schools,Seats(school));
        public const int TermSeconds = 3 * CityBudget.MonthSeconds;
        public static readonly BuildTool[] Levels = { BuildTool.Elementary, BuildTool.Middle, BuildTool.High, BuildTool.College };
        static readonly string[] names = { "Elementary", "Middle school", "High school", "College" };
        static readonly int[] seats = { 12, 12, 16, 20 }, reach = { 32, 40, 52, 72 };
        readonly int[] demand = new int[4], enrolled = new int[4], capacity = new int[4];
        readonly List<BuildingLot> campuses = new(), pupils = new();
        double elapsed, lastCredit;
        int nextLevel;
        public int Term { get; private set; } = 1;
        public int Graduates { get; private set; }
        public int SecondsLeft => (int)Math.Ceiling(TermSeconds - elapsed);

        static int Index(BuildTool level) => (int)level - (int)BuildTool.Elementary;
        public static bool IsSchool(BuildTool tool) => tool >= BuildTool.Elementary && tool <= BuildTool.College;
        public static string Name(BuildTool level) => names[Index(level)];
        public static int Seats(BuildTool level) => seats[Index(level)];
        public static int Reach(BuildTool level) => reach[Index(level)];
        public int Demand(BuildTool level) => demand[Index(level)];
        public int Enrolled(BuildTool level) => enrolled[Index(level)];
        public int Capacity(BuildTool level) => capacity[Index(level)];
        public static bool Open(BuildingLot campus) => campus.Completed && campus.StreetDistrict != 0 && campus.Supply == Supply.All;

        void CreditAttendance()
        {
            double time = elapsed - lastCredit;
            foreach (var home in pupils)
                if (home.Campus != null) home.Attendance += time;
            lastCredit = elapsed;
        }

        public void Enroll(IReadOnlyList<BuildingLot> lots)
        {
            CreditAttendance();
            campuses.Clear();
            pupils.Clear();
            Array.Clear(demand, 0, demand.Length);
            Array.Clear(enrolled, 0, enrolled.Length);
            Array.Clear(capacity, 0, capacity.Length);
            foreach (var lot in lots)
            {
                if (!lot.Completed) continue;
                if (IsSchool(lot.Use))
                {
                    lot.SeatsUsed = 0;
                    if (!Open(lot)) continue;
                    campuses.Add(lot);
                    capacity[Index(lot.Use)] += FundedSeats(lot.Use);
                }
                else if (UrbanDensity.IsHome(lot.Use))
                {
                    if (!IsSchool(lot.StudentLevel))
                    {
                        lot.StudentLevel = Levels[nextLevel];
                        nextLevel = (nextLevel + 1) % Levels.Length;
                    }
                    pupils.Add(lot);
                }
            }
            foreach (var home in pupils)
            {
                int i = Index(home.StudentLevel);
                int students=UrbanDensity.Homes(home.Use);
                demand[i]+=students;
                home.Campus = null;
                float best = reach[i] * reach[i];
                foreach (var campus in campuses)
                {
                    if (campus.Use != home.StudentLevel || campus.StreetDistrict != home.StreetDistrict || campus.SeatsUsed+students > FundedSeats(campus.Use)) continue;
                    float distance = (campus.Center - home.Center).sqrMagnitude;
                    if (distance > best) continue;
                    home.Campus = campus;
                    best = distance;
                }
                if (home.Campus == null) continue;
                home.Campus.SeatsUsed+=students;
                enrolled[i]+=students;
            }
        }

        public bool Advance(float seconds, IReadOnlyList<BuildingLot> lots)
        {
            bool ended = false;
            double remaining = seconds;
            while (remaining > 0)
            {
                double step = Math.Min(remaining, TermSeconds - elapsed);
                elapsed += step;
                remaining -= step;
                if (elapsed < TermSeconds) break;
                CreditAttendance();
                foreach (var home in pupils)
                {
                    if (home.Attendance >= TermSeconds / 2)
                    {
                        if (home.StudentLevel == BuildTool.College)
                        {
                            Graduates+=UrbanDensity.Homes(home.Use);
                            home.Diploma = BuildTool.College;
                        }
                        else if (home.StudentLevel == BuildTool.High && home.Diploma != BuildTool.College)
                            home.Diploma = BuildTool.High;
                        home.StudentLevel = Levels[(Index(home.StudentLevel) + 1) % Levels.Length];
                    }
                    home.Attendance = 0;
                }
                elapsed = lastCredit = 0;
                Term++;
                Enroll(lots);
                ended = true;
            }
            return ended;
        }

        public string Describe(BuildingLot lot)
        {
            if (lot == null || !lot.Zoned) return "Select a school level to build, or hover over a home or campus.";
            if (!lot.Completed) return "Under construction";
            if (IsSchool(lot.Use))
                return Open(lot) ? $"{Name(lot.Use)} · {lot.SeatsUsed}/{FundedSeats(lot.Use)} seats filled"
                    : $"{Name(lot.Use)} offline · needs connected streets and all utilities";
            if (UrbanDensity.IsHome(lot.Use))
                return $"{UrbanDensity.Homes(lot.Use)} in {Name(lot.StudentLevel)} · {(lot.Campus != null ? "Enrolled" : "Needs an open seat in range")}";
            return "Students live in completed homes.";
        }
    }
}
