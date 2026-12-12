using System;
using System.Collections.Generic;
using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed class ToolFinder
    {
        internal enum Page { All, Build, Transport, Services, Maps, Finance, City }
        internal enum Shortcut { None, Budget, Demand, Land, Photo, Loans, Trade, Funding }
        internal sealed class Entry
        {
            public Page Group;
            public BuildTool? Tool;
            public RoadType? Road;
            public PlanningAction Action;
            public Shortcut Special;
            public string Name,Detail;
            public int Unlock=>Tool==BuildTool.Incinerator ? CitySanitation.UnlockSize :
                Tool.HasValue && CityProjects.IsProject(Tool.Value) ? CityProjects.For(Tool.Value).Milestone : 0;
            public bool Matches(string[] words)
            {
                foreach (var word in words)
                    if (Name.IndexOf(word,StringComparison.OrdinalIgnoreCase)<0 && Detail.IndexOf(word,StringComparison.OrdinalIgnoreCase)<0 &&
                        Group.ToString().IndexOf(word,StringComparison.OrdinalIgnoreCase)<0 && (Tool==null || Tool.Value.ToString().IndexOf(word,StringComparison.OrdinalIgnoreCase)<0))
                        return false;
                return true;
            }
        }
        public static readonly List<Entry> Items=Directory();
        static List<Entry> Directory()
        {
            var all=new List<Entry>();
            void Go(Page p,string title,string tip,PlanningAction action)=>all.Add(new Entry {Group=p,Name=title,Detail=tip,Action=action});
            void Open(Page p,string title,string tip,Shortcut special)=>all.Add(new Entry {Group=p,Name=title,Detail=tip,Special=special});
            void Tool(Page p,BuildTool t,string name,string detail)=>all.Add(new Entry {Group=p,Tool=t,Name=name,Detail=detail});
            void Build(Page p,params BuildTool[] types)
            {
                foreach (var t in types)
                {
                    string info=t switch {
                        BuildTool.Residential=>"Low density housing", BuildTool.Apartments=>"High density housing",
                        BuildTool.Industrial=>"Industrial goods", BuildTool.Commercial=>"Shopping & retail",
                        BuildTool.OfficeTower=>"High rise jobs",BuildTool.Office=>"Educated jobs",
                        BuildTool.Landfill=>"Garbage dump",BuildTool.Incinerator=>"Burn trash",
                        BuildTool.Trench=>"Water & sewer pipes",BuildTool.Line=>"Electricity cable",
                        BuildTool.Water or BuildTool.Sewage or BuildTool.Reclamation=>"Shoreline road",
                        BuildTool.Track or BuildTool.RailStation=>"Train service",
                        BuildTool.Power or BuildTool.WindTurbine or BuildTool.SolarArray=>"Electricity",
                        BuildTool.Warehouse=>"Store freight",BuildTool.Clinic=>"Health care",
                        BuildTool.Playground or BuildTool.Plaza or BuildTool.Garden or BuildTool.SportsCourt=>"Park",
                        _ when CityProjects.IsProject(t)=>"Landmark",
                        _ when CityHarbor.NewPier(t)=>"Waterfront",
                        _ when CityEducation.IsSchool(t)=>"School",
                        _=>p.ToString()
                    };
                    string name=t switch { BuildTool.Line=>"Power lines", BuildTool.Trench=>"Pipe trench", BuildTool.Track=>"Rail track",
                        BuildTool.Walkway=>"Pedestrian path",BuildTool.RailStation=>"Train station",_=>PropertyRegister.Name(t) };
                    bool span=t is BuildTool.Track or BuildTool.Walkway or BuildTool.Line or BuildTool.Trench;
                    Tool(p,t,name,info+"   /   "+CityBudget.Money(CityBudget.UnitPrice(t))+(span?"/m":""));
                }
            }
            Go(Page.City,"Tour the city","Drone, street view and ride along",PlanningAction.Tour);
            Go(Page.City,"What if?","Trial, compare and rewind",PlanningAction.Trial);
            Go(Page.Transport,"Underground metro","Draw a subway line",PlanningAction.Metro);
            Go(Page.Finance,"Cash flow","Treasury statement and low cash pause",PlanningAction.Ledger);
            Open(Page.Finance,"Budget & taxes","Revenue and expenses",Shortcut.Budget);
            Open(Page.City,"City demand","Advisor, growth and alerts",Shortcut.Demand);
            Go(Page.City,"City council","Resident requests and pledges",PlanningAction.Council);
            Go(Page.Maps,"Service coverage","Find unserved properties",PlanningAction.Coverage);
            Go(Page.Transport,"Cycle network","Build bike lanes for bicycles",PlanningAction.BikeMap);
            Go(Page.Transport,"Bus loop","Choose stops on streets",PlanningAction.Stops);
            Open(Page.Build,"Buy land","Expand the city map",Shortcut.Land);
            Go(Page.City,"City files","Save, load or open example towns",PlanningAction.Files);
            Tool(Page.Build,BuildTool.ReplaceRoad,"Resize roads","Upgrade or downgrade streets");
            Tool(Page.Build,BuildTool.Layout,"Road layouts","Street grids and blocks");
            Tool(Page.Build,BuildTool.Bulldoze,"Bulldoze","Demolish buildings and roads");
            for (int i=0;i<RoadProfile.Count;i++)
            {
                var road=(RoadType)i;
                all.Add(new Entry {Group=Page.Build,Name=RoadProfile.For(road).Name,Detail="Road   /   "+CityBudget.Money(CityBudget.UnitPrice(BuildTool.Road,road))+"/m",Road=road});
            }
            Build(Page.Build,BuildTool.Residential,BuildTool.Apartments,BuildTool.Commercial,BuildTool.ShoppingCenter,BuildTool.Office,
                BuildTool.OfficeTower,BuildTool.Industrial,BuildTool.Warehouse,BuildTool.Farm,BuildTool.Logging,BuildTool.Mine,BuildTool.OilField,
                BuildTool.Park,BuildTool.Playground,BuildTool.Plaza,BuildTool.SportsCourt,BuildTool.Garden);
            foreach (var project in CityProjects.All) Build(Page.Build,project.Tool);
            Build(Page.Services,BuildTool.Power,BuildTool.WindTurbine,BuildTool.SolarArray,BuildTool.Line,BuildTool.Water,BuildTool.Sewage,
                BuildTool.Reclamation,BuildTool.Trench,BuildTool.Battery,BuildTool.WaterTower,BuildTool.Landfill,BuildTool.Incinerator,
                BuildTool.Firehouse,BuildTool.Police,BuildTool.Clinic,BuildTool.Cemetery,BuildTool.Elementary,BuildTool.Middle,BuildTool.High,BuildTool.College);
            Go(Page.Services,"Dispatch","Emergency crews and practice drills",PlanningAction.Dispatch);
            Go(Page.Services,"Utility reserves","Storage policies",PlanningAction.Reserves);
            Go(Page.Transport,"Transport lines","Metro and bus service",PlanningAction.Transit);
            Go(Page.Transport,"Rail services","Trains, tickets and fares",PlanningAction.RailDesk);
            Go(Page.Transport,"Regional rail branch","Start track at the regional line",PlanningAction.BeginBranch);
            Go(Page.Transport,"Station operations","Platforms, cargo and timetables",PlanningAction.StationOperations);
            Go(Page.Transport,"Airport flights","Passenger aircraft and air freight",PlanningAction.Airport);
            Go(Page.Transport,"Harbor","Sea freight, ferries and tourism",PlanningAction.Harbor);
            Build(Page.Transport,BuildTool.Walkway,BuildTool.Track,BuildTool.RailStation,BuildTool.FerryPier,BuildTool.CargoPier,BuildTool.CruisePier);
            Go(Page.Maps,"Road traffic","Congestion and traffic lights",PlanningAction.Traffic);
            Go(Page.Maps,"Level crossings","Trains and road delays",PlanningAction.Crossings);
            Go(Page.Maps,"Pollution forecast","Air quality and wind drift",PlanningAction.Plume);
            Go(Page.Maps,"Walking access","Walkability, footpaths & nearby services",PlanningAction.WalkMap);
            Go(Page.Maps,"Coastal floods","Storm drains, seawalls & rain",PlanningAction.FloodMap);
            Go(Page.Maps,"Water quality","Drinking water contamination",PlanningAction.WaterMap);
            Go(Page.Maps,"Happiness","Resident wellbeing",PlanningAction.Happiness);
            Go(Page.Maps,"Noise","Sound exposure",PlanningAction.Noise);
            Go(Page.Maps,"Building levels","Development progress",PlanningAction.Levels);
            Go(Page.Maps,"Natural resources","Farms, forests, mines and oil",PlanningAction.Resources);
            Go(Page.Maps,"Measure distance","Survey ruler",PlanningAction.Ruler);
            Tool(Page.Maps,BuildTool.Values,"Land value","Property values and parks");
            Tool(Page.Maps,BuildTool.Pollution,"Industrial pollution","Inspect emissions");
            Tool(Page.Maps,BuildTool.Education,"School seats","Education and enrollment");
            Tool(Page.Maps,BuildTool.Safety,"Public safety","Crime, fires and illness");
            Tool(Page.Maps,BuildTool.Sanitation,"Sanitation","Garbage collection and trash");
            Go(Page.City,"Travel diary","Search residents by name, job or address",PlanningAction.Diary);
            Tool(Page.City,BuildTool.People,"People","Follow residents and their jobs");
            Open(Page.Finance,"City loans","Borrow and repay debt",Shortcut.Loans);
            Open(Page.Finance,"Trade ledger","Imports, exports and production",Shortcut.Trade);
            Open(Page.Finance,"Service funding","Department budgets",Shortcut.Funding);
            Go(Page.Finance,"City charter","Milestones and grants",PlanningAction.Charter);
            Go(Page.Finance,"Freight","Warehouses and logistics",PlanningAction.Logistics);
            Go(Page.City,"Districts","Paint areas and set local policies",PlanningAction.Districts);
            Go(Page.City,"Calendar","Weather and events",PlanningAction.Calendar);
            Go(Page.City,"City atlas","Minimap & growth history replay",PlanningAction.Atlas);
            Go(Page.City,"Statistics","Monthly history and graphs",PlanningAction.Statistics);
            Go(Page.City,"Street directory","Rename roads or plant trees",PlanningAction.Street);
            Go(Page.City,"Property register","Addresses, care and preservation",PlanningAction.Register);
            Go(Page.City,"Neighborhoods","Quality of life",PlanningAction.Environment);
            Go(Page.City,"City settings","Rename city, pause and autosaves",PlanningAction.Settings);
            Go(Page.City,"Viewpoints","Camera bookmarks",PlanningAction.Views);
            Open(Page.City,"Photo mode","Hide menus and take screenshots",Shortcut.Photo);
            return all;
        }
    }
}
