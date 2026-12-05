using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal enum CoverageLayer { Fire, Police, Health, Deathcare, Schools, Refuse }
    internal sealed class ServiceCoverage
    {
        internal static readonly string[] Names={"Fire","Police","Health","Deathcare","Schools","Refuse"};
        public readonly Dictionary<BuildingLot,bool> Access=new(),Providers=new();
        readonly List<BuildingLot> gaps=new();
        int cursor;
        public int Gaps=>gaps.Count;
        public void Survey(CitySave.World world,CoverageLayer layer)
        {
            Access.Clear(); Providers.Clear(); gaps.Clear();
            var station=BuildTool.Firehouse+(int)layer;
            foreach (var s in world.Zoning.Marked)
            {
                if (!s.Completed) continue;
                if (layer==CoverageLayer.Schools && CityEducation.IsSchool(s.Use)) Providers[s]=CityEducation.Open(s);
                else if (layer==CoverageLayer.Refuse && CitySanitation.IsFacility(s.Use))
                    Providers[s]=CitySanitation.Online(s) && !world.Fleet.Emptying(s) &&
                        s.Trash<(s.Use==BuildTool.Landfill?CitySanitation.DumpStorage:CitySanitation.BurnRate*3);
                else if (layer<=CoverageLayer.Deathcare && s.Use==station) Providers[s]=CitySafety.Online(s);
            }
            foreach (var lot in world.Zoning.Marked)
            {
                if (!lot.Completed || !CityBudget.IsZone(lot.Use) || layer==CoverageLayer.Schools && !UrbanDensity.IsHome(lot.Use)) continue;
                bool served;
                if (layer==CoverageLayer.Schools) served=lot.Campus!=null;
                else if (layer==CoverageLayer.Refuse)
                {
                    served=false;
                    foreach (var p in Providers)
                        if (p.Value && world.Fleet.Connected(p.Key,lot)) { served=true; break; }
                }
                else served=CitySafety.HasCover(lot,station);
                Access[lot]=served;
                if (!served) gaps.Add(lot);
            }
        }
        public BuildingLot NextGap()
        {
            if (gaps.Count==0) return null;
            cursor%=gaps.Count; return gaps[cursor++];
        }
    }
    internal sealed partial class RoadHud
    {
        public readonly ServiceCoverage Coverage=new();
        public CoverageLayer CoverageFilter;
        PlanningAction DrawCoverageBar(Rect b)
        {
            float x=b.x+8;
            for (int i=0;i<ServiceCoverage.Names.Length;i++)
                if (ToolButton(new Rect(x+i*82,b.y+7,78,29),ServiceCoverage.Names[i],CoverageFilter==(CoverageLayer)i))
                { CoverageFilter=(CoverageLayer)i; return PlanningAction.Coverage; }
            if (Coverage.Gaps>0 && ToolButton(new Rect(x+500,b.y+7,168,29),"Find gap   ·   "+Coverage.Gaps,false)) return PlanningAction.NextGap;
            GUI.Label(new Rect(b.x+12,b.y+39,b.width-24,23),PlanMessage,body);
            return PlanningAction.None;
        }
    }
}
