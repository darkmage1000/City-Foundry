using System;
using UnityEngine;

namespace CityFoundry
{
    internal enum Department { Electricity, Water, Sanitation, Emergency, Schools, Transit }
    internal sealed class CityFunding
    {
        public static readonly string[] Names={"Electricity","Water & sewage","Sanitation","Emergency services","Schools","Public transport"};
        readonly int[] rates={100,100,100,100,100,100};
        readonly int[] baseCosts=new int[6];
        public int Revision {get;private set;}
        public int Rate(Department d)=>rates[(int)d];
        public int Change(Department d,int steps)
        {
            int i=(int)d,old=rates[i];
            rates[i]=Mathf.Clamp(old+25*steps,50,150);
            if (rates[i]!=old) Revision++;
            return rates[i];
        }
        public int OutputPercent(Department d)
        {
            int rate=Rate(d);
            return rate<=100 ? rate : 100+(rate-100)/2;
        }
        public int Capacity(Department d,int baseline)=>Mathf.RoundToInt(baseline*OutputPercent(d)/100f);
        static Department? Group(BuildTool use)
        {
            if (use==BuildTool.Battery || Renewables.Generator(use) || use==BuildTool.Line) return Department.Electricity;
            if (use==BuildTool.WaterTower || use==BuildTool.Water || WaterQuality.Treats(use) || use==BuildTool.Trench) return Department.Water;
            if (CitySanitation.IsFacility(use)) return Department.Sanitation;
            if (CitySafety.IsStation(use)) return Department.Emergency;
            if (CityEducation.IsSchool(use)) return Department.Schools;
            return null;
        }
        public void Register(BuildTool use,int upkeep)
        {
            var d=Group(use); if (d.HasValue) baseCosts[(int)d.Value]+=upkeep;
        }
        public int Base(Department d,int buses)=>d==Department.Transit ? buses : baseCosts[(int)d];
        public int Charge(Department d,int buses)=>(Base(d,buses)*Rate(d)+50)/100;
        public int Adjustment(int buses)
        {
            int total=0;
            for (int i=0;i<rates.Length;i++) { var d=(Department)i; total+=Charge(d,buses)-Base(d,buses); }
            return total;
        }
        public int[] Save()=>(int[])rates.Clone();
        public void Restore(int[] saved)
        {
            if (saved==null || saved.Length==0) return;
            if (saved.Length!=rates.Length || Array.Exists(saved,n=>n<50 || n>150 || n%25!=0)) throw new ArgumentException("Invalid service funding");
            saved.CopyTo(rates,0);
        }
    }
}
