using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal enum Petition { Utilities, Employment, GreenSpace, Care, CleanAir, Quiet, CleanWater, Waste }
    internal sealed class CityCouncil
    {
        public static readonly string[] Titles={"Basic utilities","Local jobs","Nearby parks","Health coverage","Cleaner air","Quieter homes","Safe drinking water","Clean streets"};
        public static readonly string[] Requests={
            "Connect our homes to electricity, water and sewage.",
            "Help us find work. Add workplaces we qualify for.",
            "Bring a park or a recreation site close enough to benefit our homes.",
            "Give our homes coverage from an operating clinic.",
            "Cut industrial pollution at our homes below 25.",
            "Bring noise below 45. Trees and quieter roads can help.",
            "Bring water contamination below 15 while keeping the taps on.",
            "Keep uncollected garbage at our homes below three bins."
        };
        [Serializable] internal sealed class Record
        {
            public Petition issue;
            public int[] signers=Array.Empty<int>();
            public int started,done,missed,streak,checkedMonth,earned;
            public int[] reopen=new int[Titles.Length];
            public string last="";
        }
        internal Record Data=new();
        public bool Active=>Data.signers.Length>0;
        public int Deadline=>Data.started+6;
        public int Goal=>Target(Data.signers.Length);
        public static int Target(int count)=>Mathf.Clamp((count+1)/2,1,6);
        public static int Reward(int target)=>500+target*150;
        public static bool Needs(Resident person,Petition kind)
        {
            var h=person.Home;
            return kind switch {
                Petition.Utilities=>h.Supply!=Supply.All,
                Petition.Employment=>person.Work==null,
                Petition.GreenSpace=>h.Value.ParkBonus==0,
                Petition.Care=>!CitySafety.HasCover(h,BuildTool.Clinic),
                Petition.CleanAir=>h.Pollution>=25,
                Petition.Quiet=>h.Noise>=45,
                Petition.CleanWater=>h.WaterPollution>=15 || (h.Supply&Supply.Water)==0,
                Petition.Waste=>h.Trash>=3,
                _=>false
            };
        }
        public bool Signed(Resident person)=>Array.BinarySearch(Data.signers,person.Id)>=0;
        public int Served(IReadOnlyList<Resident> people)
        {
            int served=0;
            foreach (var p in people) if (Signed(p) && !Needs(p,Data.issue)) served++;
            return served;
        }
        public bool Sign(Petition issue,CitySave.World w)
        {
            int month=w.Budget.Month;
            if (Active || month<Data.reopen[(int)issue]) return false;
            var list=new List<int>();
            foreach (var p in w.People.People) if (Needs(p,issue)) list.Add(p.Id);
            if (list.Count==0) return false;
            list.Sort(); Data.signers=list.ToArray(); Data.started=Data.checkedMonth=month;
            Data.issue=issue; Data.streak=0;
            return true;
        }
        public string Review(CitySave.World w)
        {
            int month=w.Budget.Month;
            if (!Active || month<=Data.checkedMonth) return null;
            Data.streak=Served(w.People.People)>=Goal ? (month==Data.checkedMonth+1?Data.streak+1:1) : 0;
            Data.checkedMonth=month;
            if (Data.streak<2 && month<Deadline) return null;
            string name=Titles[(int)Data.issue];
            if (Data.streak>=2)
            {
                int amount=Reward(Goal);
                w.Budget.MatchGrant(amount); Data.earned+=amount; Data.done++;
                Data.last=name+" delivered. City received "+CityBudget.Money(amount)+".";
            }
            else { Data.missed++; Data.last=name+" expired before two successful reviews."; }
            Data.reopen[(int)Data.issue]=month+6;
            Data.signers=Array.Empty<int>(); Data.streak=0;
            return Data.last;
        }
        public Record Save()=>JsonUtility.FromJson<Record>(JsonUtility.ToJson(Data));
        public void Restore(Record value)
        {
            if (value==null) return;
            if (value.signers==null || value.reopen?.Length!=Titles.Length || (uint)value.issue>=Titles.Length)
                throw new ArgumentException("Invalid council request");
            Data=JsonUtility.FromJson<Record>(JsonUtility.ToJson(value));
            Array.Sort(Data.signers);
        }
    }
}
