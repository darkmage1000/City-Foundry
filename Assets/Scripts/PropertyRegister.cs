using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    internal static class PropertyRegister
    {
        public static readonly string[] Groups={"All properties","Needs attention","Housing","Workplaces","Civic sites"};
        public static string Name(BuildTool use)
        {
            if (CityHarbor.NewPier(use)) return CityHarbor.Name(use);
            if (Recreation.Park(use) || CityProjects.IsProject(use)) return Recreation.Name(use);
            if (CityEducation.IsSchool(use)) return CityEducation.Name(use);
            if (CitySafety.IsStation(use)) return CitySafety.Name(use);
            if (Offices.IsOffice(use)) return Offices.Name(use);
            if (CityTrade.IsSource(use)) return CityTrade.SiteName(use);
            return use switch { BuildTool.Residential=>"House",BuildTool.Commercial=>"Shop",BuildTool.Industrial=>"Factory",
                BuildTool.ShoppingCenter=>"Shopping center",BuildTool.Power=>"Power plant",BuildTool.Water=>"Water intake",
                BuildTool.Sewage=>"Sewage works",BuildTool.WaterTower=>"Water tower",BuildTool.Reclamation=>"Water reclamation plant",
                BuildTool.Battery=>"Battery station",BuildTool.WindTurbine=>"Wind turbine",BuildTool.SolarArray=>"Solar array",_=>use.ToString() };
        }
        public static bool Trouble(BuildingLot lot)
        {
            if (!lot.Completed) return false;
            if (CitySafety.IsStation(lot.Use)) return !CitySafety.Online(lot);
            if (CityEducation.IsSchool(lot.Use)) return !CityEducation.Open(lot);
            if (lot.Use==BuildTool.Warehouse) return !Warehousing.Online(lot);
            if (CitySanitation.IsFacility(lot.Use)) return !CitySanitation.Online(lot);
            if (lot.Use==BuildTool.Water || WaterQuality.Treats(lot.Use))
                return (lot.Supply&Supply.Power)==0;
            return CityBudget.IsZone(lot.Use) && (lot.Supply!=Supply.All || lot.Incident!=Incident.None ||
                lot.FreightIdle || lot.Trash>=12 || lot.WaterPollution>=20);
        }
        public static int Group(BuildingLot lot)=>UrbanDensity.IsHome(lot.Use)?2:CityBudget.IsZone(lot.Use)?3:4;
        public static string District(CityDistricts districts,BuildingLot lot)
        {
            int id=districts.At(lot.Center);
            return id<0?"Outside districts":districts.All[id].Name;
        }
        public static bool Match(BuildingLot lot,CityDistricts districts,int filter,string query)
        {
            if (filter==1 && !Trouble(lot) || filter>=2 && Group(lot)!=filter) return false;
            if (string.IsNullOrWhiteSpace(query)) return true;
            bool Contains(string value)=>value!=null && value.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0;
            return Contains(Name(lot.Use)) || Contains(lot.PropertyName) || Contains(lot.AddressLabel) || Contains(District(districts,lot));
        }
        public static int Color(BuildingLot lot)=>!lot.Completed?0xb7ac97:Trouble(lot)?0xd07964:
            Group(lot)==2?0x77b686:Group(lot)==3?0xe2b16f:0x7daec9;
    }

    internal sealed partial class RoadHud
    {
        public BuildingLot Property;
        public int PropertyFilter;
        readonly List<BuildingLot> register=new();
        string propertySearch="",lastQuery;
        int registerPage,registerRevision=-1,lastFilter=-1,registerCount=-1;
        public void RefreshRegister()
        {
            var sites=Operations.Zoning.Marked; var budget=Operations.Budget;
            if (registerRevision==budget.Quality.Revision && registerCount==sites.Count && lastQuery==propertySearch && lastFilter==PropertyFilter) return;
            if (lastQuery!=propertySearch || lastFilter!=PropertyFilter) registerPage=0;
            lastFilter=PropertyFilter; lastQuery=propertySearch; registerRevision=budget.Quality.Revision; registerCount=sites.Count;
            register.Clear();
            foreach (var site in sites)
                if (PropertyRegister.Match(site,budget.Districts,PropertyFilter,propertySearch.Trim())) register.Add(site);
            register.Sort((a,b)=>string.Compare(a.AddressLabel??PropertyRegister.Name(a.Use),b.AddressLabel??PropertyRegister.Name(b.Use),StringComparison.OrdinalIgnoreCase));
            if (!register.Contains(Property)) Property=register.Count>0?register[0]:null;
        }
        public void OpenProperty(BuildingLot site)
        {
            propertySearch=""; PropertyFilter=0; Property=site; RefreshRegister(); registerPage=Mathf.Max(0,register.IndexOf(site))/6;
        }
        PlanningAction DrawPropertyCare(float x,float y)
        {
            var site=Property; float left=x+22;
            if (ToolButton(new Rect(x+571,y+102,232,30),"Back to property register",false)) return PlanningAction.Register;
            if (site==null) return PlanningAction.None;
            GUI.Label(new Rect(left,y+102,536,32),"Property designation",darkNumber);
            GUI.Label(new Rect(left,y+156,780,26),PropertyRegister.Name(site.Use)+"   ·   "+(site.AddressLabel??"Civic grounds"),darkText);
            GUI.Label(new Rect(left,y+211,157,26),"Building name",darkText);
            string name=GUI.TextField(new Rect(x+184,y+204,466,33),site.PropertyName??"",36);
            if (name!=(site.PropertyName??"")) { site.PropertyName=name; registerRevision=-1; }
            if (ToolButton(new Rect(left,y+272,274,35),site.Preserved?"Protected   ·   Release":"Protect this property",site.Preserved))
            {
                site.Preserved=!site.Preserved;
                var label=string.IsNullOrWhiteSpace(site.PropertyName)?site.AddressLabel??PropertyRegister.Name(site.Use):site.PropertyName;
                Operations.Charter.Log(Operations.Budget.Month,label+(site.Preserved?" received protected status.":" was released from protection."),site.Center);
            }
            GUI.Label(new Rect(left,y+334,780,30),"Protection prevents bulldozing and conversion to a higher-density building.",darkText);
            GUI.Label(new Rect(left,y+375,780,28),"The property continues to operate, pay taxes and gain building levels.",darkText);
            return PlanningAction.None;
        }
        PlanningAction DrawRegister(float x,float y)
        {
            float left=x+21;
            GUI.Label(new Rect(left,y+101,225,28),"Property register",darkNumber);
            GUI.Label(new Rect(x+240,y+108,62,22),"Search",darkText);
            propertySearch=GUI.TextField(new Rect(x+304,y+102,274,28),propertySearch,36);
            if (ToolButton(new Rect(x+592,y+102,211,28),PropertyRegister.Groups[PropertyFilter]+"   ›",false)) PropertyFilter=(PropertyFilter+1)%PropertyRegister.Groups.Length;
            RefreshRegister(); int pages=Mathf.Max(1,(register.Count+5)/6);
            registerPage=Mathf.Clamp(registerPage,0,pages-1);
            GUI.Label(new Rect(left,y+141,780,23),$"{register.Count} matches   ·   Search by street address, building type or district",darkSmall);
            for (int i=0;i<6 && registerPage*6+i<register.Count;i++)
            {
                var site=register[registerPage*6+i]; float top=y+173+i*32;
                bool picked=ToolButton(new Rect(left,top,362,29),string.IsNullOrWhiteSpace(site.PropertyName)?site.AddressLabel??PropertyRegister.Name(site.Use):site.PropertyName,Property==site);
                Box(new Rect(left,top,6,29),MapMesh.Tint(PropertyRegister.Color(site)));
                if (picked) Property=site;
            }
            if (register.Count==0) GUI.Label(new Rect(left,y+184,770,35),"No properties match this search.",darkText);
            if (Property!=null)
            {
                var s=Property; float detail=x+405;
                GUI.Label(new Rect(detail,y+171,401,28),PropertyRegister.Name(s.Use),darkNumber);
                GUI.Label(new Rect(detail,y+204,402,23),!string.IsNullOrWhiteSpace(s.PropertyName)?s.AddressLabel??PropertyRegister.District(Operations.Budget.Districts,s):PropertyRegister.District(Operations.Budget.Districts,s),darkText);
                string state=!s.Completed?"Under construction":CitySafety.IsStation(s.Use)?Operations.Safety.Describe(s):CityEducation.IsSchool(s.Use)?Operations.Education.Describe(s):s.Use==BuildTool.Warehouse && !Warehousing.Online(s)?"Offline · needs road access and electricity":s.Use==BuildTool.Warehouse?Warehousing.Describe(s):CityServices.Status(s);
                GUI.Label(new Rect(detail,y+232,403,44),state,darkText);
                if (s.Completed && CityBudget.IsZone(s.Use))
                {
                    GUI.Label(new Rect(detail,y+270,403,22),$"Level {s.Level}   ·   {s.Happiness}% happiness   ·   {CityBudget.Money(s.Value.Assessed)} value",darkText);
                    GUI.Label(new Rect(detail,y+298,403,22),$"{s.Trash} bins   ·   {s.Noise}/100 noise   ·   Water quality {((s.Supply&Supply.Water)!=0?(100-s.WaterPollution)+"%":"unserved")}",darkText);
                    GUI.Label(new Rect(detail,y+327,400,40),s.Incident!=Incident.None?Operations.Safety.Describe(s):s.FreightIdle?"Waiting for freight supplies":UrbanDensity.IsHome(s.Use)?$"{UrbanDensity.Homes(s.Use)} households":"Employees   "+s.Employees,darkText);
                }
                if (ToolButton(new Rect(detail,y+352,398,26),s.Preserved?"Name & protection   ·   Protected":"Name & protection",false)) return PlanningAction.PropertyCare;
                if (ToolButton(new Rect(detail,y+384,188,31),"Locate property",false)) return PlanningAction.LocateProperty;
            }
            if (ToolButton(new Rect(left,y+384,74,31),"Prev",false)) registerPage=(registerPage+pages-1)%pages;
            GUI.Label(new Rect(left+88,y+390,86,23),$"{registerPage+1} / {pages}",darkText);
            if (ToolButton(new Rect(left+163,y+384,78,31),"Next",false)) registerPage=(registerPage+1)%pages;
            if (ToolButton(new Rect(x+602,y+384,201,31),"Land use map",false)) return PlanningAction.PropertyMap;
            return PlanningAction.None;
        }
    }
}
