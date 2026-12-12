using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        public enum Action { None, Road, Residential, Commercial, Industrial, Power, Water, Sewage, Line, Trench, Undo, ChooseRoad, Utilities, Park, Values,
            Firehouse, Police, Clinic, Cemetery, Safety, Locate, Education, School, Projects, Rail, ProjectTool, Coast, Sanitation, Landfill, Incinerator, People, NextResident, FindPerson, FindHome, Office, OfficeTower, DemandBuild, Source, Pollution, Land, BuyLand, ViewLand, NewRoad, ReplaceRoad, PlanningDesk, Apartments, ShoppingCenter, Wind, Solar, Bulldoze, Walkway, Layout, ScaleLayout, StreetDirectory, Calendar, Leisure, Crossings, StationOperations, RegionalTrack, RailDesk, Battery, WaterTower, Reserves, Reclamation, ZoneBrush, FollowResident, FindWork, Trial, Find, Council, Ledger, Tour, Diary }
        enum BudgetPage { Taxes, Loans, Trade, Services }
        BudgetPage budgetPage;
        public BuildTool ChosenIndustry { get; private set; }
        public bool RoadMenu, UtilityMenu, BudgetOpen;
        public RoadType ChosenRoad;
        public BuildTool ChosenSchool, ChosenProject;
        public bool ProjectMenu, RailMenu;
        static Rect ProjectBar => new((TimePanel.xMax + Counter.x - 288) / 2, 20, 288, 59);
        Rect ProjectPanel => new(ProjectBar.x, 120, ProjectBar.width, ProjectMenu ? 253 : 241);
        static readonly Color Ink = Tint(0x12283d), Paper = Tint(0xf5f8fc), Mint = Tint(0x61e1c5);
        GUIStyle title, costLabel, body, small, darkText, darkSmall, darkNumber, footer, buttonLight, buttonDark;
        static float Scale => Mathf.Clamp(Mathf.Min(Screen.width / 1180f, Screen.height / 680f), .42f, 3.25f);
        static float W => Screen.width / Scale;
        static float H => Screen.height / Scale;
        static Rect Brand => new(20, 20, 218, 59);
        static Rect TimePanel => new(244, 20, 232, 59);
        static Rect Counter => new(W - 393, 20, 373, 59);
        static Rect Services => new(W - 393, 84, 373, 85);
        static Rect Treasury => new(20, 85, 282, 67);
        Rect BudgetPanel => new(20, 156, 512, 264);
        static Rect Tray => new((W - 640) / 2, H - 98, 640, 62);
        static Rect Palette => new(Tray.x, Tray.y - 187, Tray.width, 183);
        static Rect UtilityPalette => new(Tray.x, Tray.y - 182, Tray.width, 179);
        public bool FollowingResident;
        bool shoreTool, peopleOpen, housingOpen, businessOpen, industryOpen;
        static Rect BusinessPalette => new(Tray.x,Tray.y-43,Tray.width,39);
        Rect PeoplePanel => new(Treasury.x, BudgetOpen ? BudgetPanel.yMax+4 : shoreTool ? ShorePanel.yMax+4 : Treasury.yMax+4, Treasury.width, peopleOpen ? 202 : 31);
        static Rect ShorePanel => new(Treasury.x,Treasury.yMax+4,Treasury.width,48);
        bool safetyOpen;
        public bool FocusMode;
        bool ShowPeople=>!FocusMode || peopleOpen;
        bool ShowServices=>!FocusMode || safetyOpen || educationOpen || sanitationOpen;
        bool ShowProjects=>!FocusMode || ProjectMenu || RailMenu;
        Rect SafetyPanel => new(Services.x, Services.yMax + 4, Services.width, safetyOpen ? 88 : 31);
        bool educationOpen, sanitationOpen;
        Rect SanitationPanel => new(Services.x, (educationOpen ? EducationPanel.yMax : SafetyPanel.yMax)+4, Services.width, sanitationOpen ? 158 : 31);
        Rect EducationPanel => new(Services.x, SafetyPanel.yMax + 4, Services.width, 186);
        static Rect Hint => new((W - 640) / 2, H - 36, 640, 18);

        public bool Covers(Vector3 screenPoint)
        {
            Vector2 pos = new(screenPoint.x / Scale, (Screen.height - screenPoint.y) / Scale);
            if (LandOpen || DemandOpen) return true;
            if (FindButton.Contains(pos) || TrialButton.Contains(pos) || PlanButton.Contains(pos) || LandButton.Contains(pos) ||
                Brand.Contains(pos) || TimePanel.Contains(pos) || Treasury.Contains(pos) || Compass.Contains(pos) ||
                Tray.Contains(pos) || Hint.Contains(pos)) return true;
            if (!FocusMode && (DemandCard.Contains(pos) || (noticeVisible && NoticeCard.Contains(pos)))) return true;
            if (ShowPeople && PeoplePanel.Contains(pos)) return true;
            if (ShowServices && (SanitationPanel.Contains(pos) || SafetyPanel.Contains(pos) || Counter.Contains(pos) ||
                Services.Contains(pos) || (educationOpen && EducationPanel.Contains(pos)))) return true;
            if (ShowProjects && (ProjectBar.Contains(pos) || ((ProjectMenu || RailMenu) && ProjectPanel.Contains(pos)))) return true;
            return (zoneBrushOpen && BrushPanel.Contains(pos)) ||
                ((layoutOpen || parkOpen || housingOpen || businessOpen || industryOpen) && BusinessPalette.Contains(pos)) ||
                (shoreTool && !BudgetOpen && ShorePanel.Contains(pos)) || (UtilityMenu && UtilityPalette.Contains(pos)) ||
                (BudgetOpen && BudgetPanel.Contains(pos)) || (RoadMenu && Palette.Contains(pos));
        }

        static GUIStyle Text(int size, Color color, bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                alignment = align, padding = new RectOffset(0, 0, 0, 0), clipping = TextClipping.Clip
            };
            style.normal.textColor = color;
            return style;
        }

        void Init()
        {
            if (title != null) return;
            title = Text(23, Paper, true);
            InitTheme();
            small = Text(12, Mint, true);
            body = Text(13, Paper);
            costLabel = Text(12, Mint, true, TextAnchor.MiddleRight);
            darkText = Text(15, Ink);
            darkSmall = Text(12, Tint(0x344f65), true);
            darkNumber = Text(22, Ink, true);
            footer = Text(13, Paper, false, TextAnchor.MiddleCenter);
            buttonLight = Text(14, Paper, true, TextAnchor.MiddleCenter);
            buttonDark = Text(14, Ink, true, TextAnchor.MiddleCenter);
        }

        bool RoadButton(Rect cell, RoadType type, bool selected)
        {
            var profile = RoadProfile.For(type);
            ButtonSurface(cell,selected);
            float center = cell.y + 13;
            float pavement = profile.Pavement * 1.7f;
            Rect sample = new(cell.x + 14, center - pavement / 2, cell.width - 28, pavement);
            Box(new Rect(sample.x, center - profile.Radius * 1.7f, sample.width, profile.Radius * 3.4f), Tint(profile.Shoulder));
            Box(sample, Tint(profile.Surface));
            if (type != RoadType.Alley && type != RoadType.Gravel)
            {
                for (int lane = 1; lane < profile.Lanes; lane++)
                {
                    float offset = (lane - profile.Lanes * .5f) * profile.LaneWidth;
                    if (offset == 0 && profile.Median > 0)
                    {
                        float width = Mathf.Max(1, profile.Median * 1.7f);
                        Box(new Rect(sample.x, center - width / 2, sample.width, width),
                            Tint(type == RoadType.Boulevard ? 0x829d6a : 0xb8b89e));
                        continue;
                    }
                    float y = center + (offset + Mathf.Sign(offset) * (offset == 0 ? 0 : profile.Median / 2)) * 1.7f;
                    Color paint = Tint(offset == 0 && !profile.OneWay ? 0xf3dfa4 : 0xe7e6d9);
                    for (float x = sample.x + 4; x < sample.xMax - 6; x += 15)
                        Box(new Rect(x, y, 7, 1), paint);
                }
            }
            Caption(new Rect(cell.x, cell.y + 24, cell.width, 22), profile.Name, selected ? buttonDark : buttonLight);
            return GUI.Button(cell, GUIContent.none, GUIStyle.none);
        }

        void DrawClock(CityClock clock)
        {
            Rect r = TimePanel;
            Box(r, Ink);
            Caption(new Rect(r.x + 8, r.y + 3, 215, 17),
                clock.TimeLabel+"   ·   "+(clock.Paused?"Paused":clock.Speed+"×")+"   ·   "+Operations.Zoning.Utilities.Weather.Name+"  ▾", small);
            if (ToolButton(new Rect(r.x + 7, r.y + 23, 95, 28), clock.Paused ? "Play" : "Pause", false))
                clock.TogglePause();
            void SpeedButton(float x, int speed)
            {
                if (ToolButton(new Rect(r.x + x, r.y + 23, 38, 28), $"{speed}×", !clock.Paused && clock.Speed == speed))
                    clock.Play(speed);
            }
            SpeedButton(106, 1);
            SpeedButton(147, 2);
            SpeedButton(188, 4);
        }

        void DrawBudget(CityBudget budget, CityClock clock)
        {
            Rect r = Treasury;
            Box(r, Ink);
            Caption(new Rect(r.x + 12, r.y + 5, 160, 16), $"TREASURY   /   MONTH {budget.Month}", small);
            Caption(new Rect(r.x + 12, r.y + 22, 173, 37), CityBudget.Money(budget.Cash), title);
            if (ToolButton(new Rect(r.xMax - 99, r.y + 21, 87, 31), "B   Budget", BudgetOpen))
                ToggleBudget();
            if (!BudgetOpen) return;

            r = BudgetPanel;
            Box(r, Paper);
            if (ToolButton(new Rect(r.x+6, r.y+5, 60, 24), "Taxes", budgetPage == BudgetPage.Taxes)) budgetPage = BudgetPage.Taxes;
            if (ToolButton(new Rect(r.x+69, r.y+5, 59, 24), "Loans", budgetPage == BudgetPage.Loans)) budgetPage = BudgetPage.Loans;
            if (ToolButton(new Rect(r.x+131, r.y+5, 59, 24), "Trade", budgetPage == BudgetPage.Trade)) budgetPage = BudgetPage.Trade;
            if (ToolButton(new Rect(r.x+193,r.y+5,82,24),"Services",budgetPage==BudgetPage.Services)) budgetPage=BudgetPage.Services;
            if (ToolButton(new Rect(r.x+299,r.y+5,205,24),"Monthly cash flow",false)) reviewStatement=true;
            r.y += 32;
            if (budgetPage==BudgetPage.Taxes || budgetPage==BudgetPage.Loans) DrawCashSummary(r,budget);
            if (budgetPage==BudgetPage.Services) { DrawServiceBudget(r,budget); return; }
            if (budgetPage == BudgetPage.Trade)
            {
                DrawTrade(r, budget.Trade);
                return;
            }
            if (budgetPage == BudgetPage.Loans)
            {
                DrawLoans(r, budget);
                return;
            }
            Caption(new Rect(r.x + 12, r.y + 6, 90, 19), "TAX RATES", darkSmall);
            Caption(new Rect(r.x + 193, r.y + 6, 85, 19), "TAX / MONTH", darkSmall);
            string[] names = { "Homes", "Business", "Industry" };
            for (int i = 0; i < CityBudget.Sectors.Length; i++)
            {
                BuildTool sector = CityBudget.Sectors[i];
                float y = r.y + 28 + i * 29;
                Caption(new Rect(r.x + 12, y, 65, 23), names[i], darkText);
                if (ToolButton(new Rect(r.x + 82, y, 25, 23), "−", false)) budget.ChangeRate(sector, -1);
                Caption(new Rect(r.x + 111, y, 40, 23), $"{budget.Rate(sector)}%", darkText);
                if (ToolButton(new Rect(r.x + 151, y, 25, 23), "+", false)) budget.ChangeRate(sector, 1);
                Caption(new Rect(r.x + 193, y, 83, 23), CityBudget.Money(budget.Revenue(sector)), darkText);
            }
            Box(new Rect(r.x + 12, r.y + 117, 258, 1), Tint(0xc9d8e5));
            Caption(new Rect(r.x + 12, r.y + 122, 260, 20), $"Monthly upkeep    {CityBudget.Money(budget.OperatingExpenses)}", darkText);
            Caption(new Rect(r.x + 12, r.y + 143, 260, 20), $"Base monthly net    {CityBudget.Money(budget.ProjectedNet)}", darkText);
            Caption(new Rect(r.x + 12, r.y + 169, 264, 18),
                $"{(clock.Paused ? "Paused" : "Next settlement")} · {budget.SecondsLeft}s left   ·   Last net {CityBudget.Money(budget.LastNet)}", darkSmall);
            Caption(new Rect(r.x + 12, r.y + 190, 264, 18), "Only completed, fully serviced lots pay tax.", darkSmall);
            Caption(new Rect(r.x + 12, r.y + 207, 264, 18), $"Fares & visits so far   {CityBudget.Money(budget.PendingFares+budget.Tourism.pendingIncome+budget.Events.Pending)}", darkSmall);
        }

        void DrawTrade(Rect r, CityTrade trade)
        {
            void Cell(float x, float y, float width, string value, GUIStyle style) =>
                Caption(new Rect(r.x+x, r.y+y, width, 21), value, style);
            Cell(12, 3, 475, trade.Month == 0 ? "FREIGHT LEDGER   /   AWAITING FIRST SETTLEMENT" :
                $"FREIGHT LEDGER   /   MONTH {trade.Month}   /   UNITS", darkSmall);
            string[] headers = { "Commodity", "Made", "Used locally", "Imported", "Exported", "Stored" };
            int[] columns = { 12, 133, 193, 281, 364, 445 };
            for (int i = 0; i < headers.Length; i++) Cell(columns[i], 25, i == 0 ? 120 : 87, headers[i], darkSmall);
            for (int i = 0; i < CityTrade.CargoNames.Length; i++)
            {
                float y = 46 + i*21;
                if (i % 2 == 0) Box(new Rect(r.x+7, r.y+y, r.width-14, 21), Tint(0xe2ebf3));
                Cell(columns[0], y, 120, CityTrade.CargoNames[i], darkText);
                Cell(columns[1], y, 58, trade.Made[i].ToString(), darkText);
                Cell(columns[2], y, 76, trade.Local[i].ToString(), darkText);
                Cell(columns[3], y, 76, trade.Imported[i].ToString(), darkText);
                Cell(columns[4], y, 75, trade.Exported[i].ToString(), darkText);
                Cell(columns[5], y, 58, trade.Stored[i].ToString(), darkText);
            }
            Cell(12, 157, 160, $"Import bill   {CityBudget.Money(trade.ImportCost)}", darkText);
            Cell(181, 157, 159, $"Export sales   {CityBudget.Money(trade.ExportIncome)}", darkText);
            Cell(347, 157, 160, $"Net   {CityBudget.Money(trade.ExportIncome-trade.ImportCost)}", darkText);
            Cell(12, 184, 490, $"Idle last month   ·   {trade.IdleSources} resource sites     {trade.IdleFactories} factories     {trade.IdleShops} shops", darkSmall);
            Cell(12, 206, 490, "Factories use raw materials. Shops use finished goods. Surplus goes to export.", darkSmall);
        }

        void DrawLoans(Rect r, CityBudget budget)
        {
            float x = r.x + 12;
            void Label(int y, string text) => Caption(new Rect(x, r.y + y, 264, 20), text, darkText);
            Label(2, $"City size     {budget.CitySize} completed lots");
            Label(24, $"Debt     {CityBudget.Money(budget.Debt)}  /  {CityBudget.Money(budget.LoanLimit)} limit");
            Label(46, $"Monthly principal    {CityBudget.Money(budget.MonthlyPrincipal)}");
            Label(68, $"Monthly interest     {CityBudget.Money(budget.MonthlyInterest)}");
            Caption(new Rect(x, r.y + 94, 260, 19), "$5,000 more credit per 5 homes or workplaces.", darkSmall);
            Caption(new Rect(x, r.y + 112, 260, 19), "Each settlement repays $500 per loan", darkSmall);
            Caption(new Rect(x, r.y + 128, 260, 19), "plus 1% interest on the unpaid balance.", darkSmall);
            Rect borrow = new(x, r.y + 152, 258, 30);
            if (budget.CanBorrow)
            {
                if (ToolButton(borrow, "Borrow $5,000", false)) budget.Borrow();
            }
            else Caption(borrow, "Credit limit reached", darkText);
            Rect pay = new(x, r.y + 187, 258, 30);
            if (budget.Payoff > 0 && budget.Cash >= budget.Payoff)
            {
                if (ToolButton(pay, $"Pay off oldest   {CityBudget.Money(budget.Payoff)}", false)) budget.PayOffOldest();
            }
            else if (budget.Payoff > 0) Caption(pay, $"Early payoff needs {CityBudget.Money(budget.Payoff)}", darkText);
        }

        public void ToggleBudget()
        {
            BudgetOpen = !BudgetOpen;
            if (BudgetOpen) ProjectMenu = RailMenu = RoadMenu = UtilityMenu = false;
        }

        Action DrawEducation(BuildTool tool, CityEducation education)
        {
            Rect r = EducationPanel;
            Action action = Action.None;
            Box(r, Paper);
            Caption(new Rect(r.x+9,r.y+4,160,20), $"EDUCATION   /   TERM {education.Term}", darkSmall);
            Caption(new Rect(r.x+170,r.y+4,65,20), "STUDENTS", darkSmall);
            Caption(new Rect(r.x+238,r.y+4,65,20), "ENROLLED", darkSmall);
            Caption(new Rect(r.x+322,r.y+4,50,20), "SEATS", darkSmall);
            for (int i = 0; i < CityEducation.Levels.Length; i++)
            {
                BuildTool level = CityEducation.Levels[i];
                float y = r.y+27+i*30;
                if (ToolButton(new Rect(r.x+8,y,152,26), CityEducation.Name(level), level == tool))
                {
                    ChosenSchool = level;
                    action = Action.School;
                }
                Caption(new Rect(r.x+171,y,54,26), education.Demand(level).ToString(), darkText);
                Caption(new Rect(r.x+240,y,65,26), education.Enrolled(level).ToString(), darkText);
                Caption(new Rect(r.x+323,y,48,26), education.Capacity(level).ToString(), darkText);
            }
            Caption(new Rect(r.x+10,r.y+149,354,22),
                $"Term ends in {education.SecondsLeft}s   ·   College graduates   {education.Graduates}", darkText);
            return action;
        }

        Action DrawProjects(BuildTool tool, LotZoning zoning)
        {
            Rect r = ProjectBar;
            Box(r, Ink);
            Caption(new Rect(r.x+9,r.y+2,269,18), $"CITY PROJECTS    ·    {(zoning.Rail.Trains.Count==0?"Regional line open":$"{1+zoning.Rail.Trains.Count} trains in service")}", small);
            Action action = Action.None;
            if (ToolButton(new Rect(r.x+6,r.y+24,150,28), "G   Landmarks", ProjectMenu || CityProjects.IsProject(tool))) action = Action.Projects;
            if (ToolButton(new Rect(r.x+160,r.y+24,122,28), "T   Railway", RailMenu || CityRail.IsTool(tool))) action = Action.Rail;
            if (!ProjectMenu && !RailMenu) return action;
            r = ProjectPanel;
            if (Event.current.type == EventType.MouseDown && !r.Contains(Event.current.mousePosition) &&
                !ProjectBar.Contains(Event.current.mousePosition)) { ProjectMenu = RailMenu = false; return action; }
            Box(r, Paper);
            if (ProjectMenu)
            {
                Caption(new Rect(r.x+9,r.y+4,270,19), $"MILESTONES   /   {zoning.PeakSize} completed lots at peak", darkSmall);
                Caption(new Rect(r.x+9,r.y+23,270,19), "Develop homes and workplaces to unlock projects.", darkSmall);
                for (int i=0; i<CityProjects.All.Length; i++)
                {
                    var p = CityProjects.All[i];
                    float y = r.y+45+i*34;
                    Rect button = new(r.x+7,y,157,29);
                    if (zoning.Unlocked(p.Tool))
                    {
                        if (ToolButton(button,p.Name,tool==p.Tool)) { ChosenProject = p.Tool; action = Action.ProjectTool; }
                    }
                    else
                    {
                        Box(button,Tint(0xc9d8e5));
                        Caption(button,p.Name,buttonDark);
                    }
                    string label = zoning.Unlocked(p.Tool) ? CityBudget.Money(p.Cost) : $"Unlock at {p.Milestone} lots";
                    Caption(new Rect(r.x+172,y,110,29), label, darkText);
                }
            }
            else
            {
                var rail = zoning.Rail;
                Caption(new Rect(r.x+9,r.y+4,272,21), $"RAILWAY   /   Stops {rail.Stations.Count}   ·   Arrivals {rail.Arrivals+rail.Region.Calls}", darkSmall);
                if (ToolButton(new Rect(r.x+7,r.y+32,133,31),"Lay track",tool==BuildTool.Track))
                { ChosenProject = BuildTool.Track; action = Action.ProjectTool; }
                if (ToolButton(new Rect(r.x+146,r.y+32,135,31),"Build station",tool==BuildTool.RailStation))
                { ChosenProject = BuildTool.RailStation; action = Action.ProjectTool; }
                Caption(new Rect(r.x+9,r.y+69,270,21), "$30 per metre    ·    $1,500 per station", darkText);
                Caption(new Rect(r.x+9,r.y+94,270,20), "Connect a station to the western turnout.", darkText);
                if (ToolButton(new Rect(r.x+8,r.y+115,272,25),"Start track at outside connection",false)) action=Action.RegionalTrack;
                if (ToolButton(new Rect(r.x+8,r.y+146,272,25),"Passenger services & fares",false)) action=Action.RailDesk;
                if (ToolButton(new Rect(r.x+8,r.y+177,272,25),"Station operations & arrivals",false)) action=Action.StationOperations;
                if (ToolButton(new Rect(r.x+8,r.y+208,272,25),"Inspect level crossings",false)) action=Action.Crossings;
            }
            return action;
        }

        Action DrawSanitation(BuildTool tool, CitySanitation waste, int peakSize)
        {
            Rect r = SanitationPanel;
            Box(r, Ink);
            Action action = Action.None;
            if (ToolButton(new Rect(r.x+4,r.y+3,134,25),"J   Sanitation",sanitationOpen)) action = Action.Sanitation;
            Caption(new Rect(r.x+149,r.y+4,215,22), $"{waste.Waiting} bins awaiting pickup", body);
            if (!sanitationOpen) return action;
            Caption(new Rect(r.x+9,r.y+33,357,21), $"Landfills   {waste.Stored} / {waste.Capacity} bins stored",body);
            Caption(new Rect(r.x+9,r.y+56,357,21), $"Last pickup   {waste.Collected} collected   ·   {waste.Burned} burned   ·   {waste.ActiveBurners} furnaces online",body);
            int landfillPrice = CityBudget.UnitPrice(BuildTool.Landfill);
            int incineratorPrice = CityBudget.UnitPrice(BuildTool.Incinerator);
            if (ToolButton(new Rect(r.x+7,r.y+84,169,31),$"Landfill   {CityBudget.Money(landfillPrice)}",tool==BuildTool.Landfill)) action = Action.Landfill;
            Rect furnace = new(r.x+180,r.y+84,185,31);
            if (peakSize >= CitySanitation.UnlockSize)
            {
                if (ToolButton(furnace,$"Incinerator   {CityBudget.Money(incineratorPrice)}",tool==BuildTool.Incinerator)) action = Action.Incinerator;
            }
            else
            {
                Box(furnace,Tint(0xc9d8e5));
                Caption(furnace,$"Incinerator   {peakSize}/{CitySanitation.UnlockSize} lots",buttonDark);
            }
            Caption(new Rect(r.x+9,r.y+119,358,17),$"Monthly upkeep   {CityBudget.Money(CityBudget.Maintenance(landfillPrice))} per landfill   ·   {CityBudget.Money(CityBudget.Maintenance(incineratorPrice))} per incinerator",body);
            Caption(new Rect(r.x+9,r.y+137,358,17),"Bins fill every 10 city seconds. Trucks collect by road.",small);
            return action;
        }

        Action DrawPeople(Residents residents)
        {
            Rect r=PeoplePanel;
            Box(r,Ink);
            Action a=Action.None;
            if (ToolButton(new Rect(r.x+4,r.y+3,103,25),"I   People",peopleOpen)) a=Action.People;
            if (ToolButton(new Rect(r.x+112,r.y+3,166,25),$"Travel diary   /   {residents.People.Count}",false)) a=Action.Diary;
            if (!peopleOpen) return a;
            var person=residents.Selected;
            if (person==null)
            {
                Caption(new Rect(r.x+10,r.y+43,263,22),residents.People.Count==0 ? "Build a home and start city time." : "Click a person, their car, or their home.",body);
            }
            else
            {
                Caption(new Rect(r.x+10,r.y+31,262,30),person.Name,title);
                Caption(new Rect(r.x+10,r.y+64,263,19),person.Address + "   ·   " + Offices.Credential(person.Home),small);
                Caption(new Rect(r.x+10,r.y+84,266,20),person.Occupation + (person.Work==null ? "" : "   ·   "+residents.Workplace(person)),body);
                Caption(new Rect(r.x+10,r.y+107,266,20),person.Task,body);
                if (ToolButton(new Rect(r.x+8,r.y+135,77,27),"Home",false)) a=Action.FindHome;
                if (ToolButton(new Rect(r.x+89,r.y+135,86,27),"Locate",false)) a=Action.FindPerson;
                if (ToolButton(new Rect(r.x+8,r.y+166,138,27),FollowingResident?"Stop following":"Follow journey",FollowingResident)) a=Action.FollowResident;
                if (person.Work!=null && ToolButton(new Rect(r.x+150,r.y+166,123,27),"Workplace",false)) a=Action.FindWork;
            }
            if (residents.People.Count>0 && ToolButton(new Rect(r.x+181,r.y+135,92,27),"Next",false)) a=Action.NextResident;
            return a;
        }

        public Action Draw(BuildTool tool, RoadType roadType, string prompt, string price, CityBudget budget, CityClock clock, RoadNetwork roads, LotZoning zoning, CitySafety safety, CityEducation education, CitySanitation sanitation, Residents residents, CityDemand demand)
        {
            Init();
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
            if (LandOpen)
            {
                var choice = DrawLand(roads.Land, budget);
                DrawExpanded(); GUI.matrix = old;
                return choice;
            }
            if (DemandOpen)
            {
                var demandAction=DrawDemand(demand);
                DrawExpanded(); GUI.matrix=old;
                return demandAction;
            }
            if (RoadMenu && Event.current.type == EventType.MouseDown &&
                !Palette.Contains(Event.current.mousePosition) && !Tray.Contains(Event.current.mousePosition))
                RoadMenu = false;
            if (UtilityMenu && Event.current.type == EventType.MouseDown &&
                !UtilityPalette.Contains(Event.current.mousePosition) && !Tray.Contains(Event.current.mousePosition))
                UtilityMenu = false;
            Rect r = Brand;
            Box(r, Ink);
            Action action=Action.None;
            Fill(new Rect(r.x+10,r.y+6,5,14),Mint);
            Fill(new Rect(r.x+15,r.y+6,10,4),Mint);
            Fill(new Rect(r.x+15,r.y+12,7,3),Paper);
            Caption(new Rect(r.x+33,r.y+2,178,21),Operations.Views.Name,nav);
            if (ToolButton(new Rect(r.x+6,r.y+25,103,28),FocusMode?"F4   Restore":"F4   Focus",FocusMode)) FocusMode=!FocusMode;
            if (ToolButton(new Rect(r.x+114,r.y+25,98,28),"F6   Tour",false)) action=Action.Tour;
            DrawClock(clock); DrawCompass();
            if (GUI.Button(new Rect(TimePanel.x+4,TimePanel.y+2,TimePanel.width-8,19),GUIContent.none,GUIStyle.none)) action=Action.Calendar;
            DrawBudget(budget, clock);
            if (reviewStatement) { reviewStatement=false; action=Action.Ledger; }
            safetyOpen = tool == BuildTool.Safety;
            educationOpen = tool == BuildTool.Education || CityEducation.IsSchool(tool);
            sanitationOpen = CitySanitation.IsView(tool);
            if (ShowServices)
            {
                r = Counter;
                Box(r, Paper);
                Caption(new Rect(r.x + 14, r.y + 6, 112, 16), "ROADS", darkSmall);
                Caption(new Rect(r.x + 13, r.y + 20, 112, 32), $"{roads.TotalLength:0} m", darkNumber);
                void CountAt(float x, string label, BuildTool use)
                {
                    Box(new Rect(x - 12, r.y + 10, 1, 39), Tint(0xc9d8e5));
                    Caption(new Rect(x, r.y + 6, 75, 16), label, darkSmall);
                    Caption(new Rect(x, r.y + 20, 75, 32), (zoning.Count(use) + (use==BuildTool.Commercial ? zoning.Count(BuildTool.Office)+zoning.Count(BuildTool.OfficeTower)+zoning.Count(BuildTool.ShoppingCenter) : use==BuildTool.Residential ? 4*zoning.Count(BuildTool.Apartments) : 0)).ToString(), darkNumber);
                }
                CountAt(r.x + 124, "HOMES", BuildTool.Residential);
                CountAt(r.x + 209, "BUSINESS", BuildTool.Commercial);
                CountAt(r.x + 294, "FACTORIES", BuildTool.Industrial);

                r = Services;
                Box(r, Paper);
                Caption(new Rect(r.x+14,r.y+3,150,17), "CITY UTILITIES   ▾", darkSmall);
                if (GUI.Button(new Rect(r.x+4,r.y+1,155,20),GUIContent.none,GUIStyle.none)) action=Action.Reserves;
                Caption(new Rect(r.x+170,r.y+3,195,17), "SERVED  /  NEED  /  LIMIT", darkSmall);
                void ServiceRow(string name, int row, CityServices.Meter meter)
                {
                    float y = r.y+21+row*19;
                    bool shortage=meter.Served<meter.Demand;
                    Color accent=Tint(shortage?0xba3c35:row==0?0xbf8206:row==1?0x197fbc:0x7252b4);
                    Box(new Rect(r.x+14,y+4,6,10),accent);
                    Box(new Rect(r.x+170,y+15,180,3),Tint(0xd4e0eb));
                    if (meter.Demand>0) Box(new Rect(r.x+170,y+15,180*Mathf.Clamp01((float)meter.Demand/Mathf.Max(1,meter.Capacity)),3),accent);
                    Caption(new Rect(r.x+28,y,145,18),name,darkSmall);
                    Caption(new Rect(r.x+170,y-2,185,16),$"{meter.Served}   /   {meter.Demand}   /   {meter.Capacity}",darkSmall);
                }
                ServiceRow("ELECTRICITY",0,zoning.Utilities.Power);
                ServiceRow("WATER",1,zoning.Utilities.Water);
                ServiceRow("SEWAGE",2,zoning.Utilities.Sewage);

                r = SafetyPanel;
                Box(r, Ink);
                if (ToolButton(new Rect(r.x+4,r.y+3,134,25), "H   Public safety", safetyOpen)) action = Action.Safety;
                Caption(new Rect(r.x+149,r.y+4,215,22), $"{safety.Active} active   ·   {safety.Deaths} total deaths", body);
                if (safetyOpen)
                {
                    Caption(new Rect(r.x+10,r.y+30,355,22), $"Fires {safety.Count(Incident.Fire)}    Crime {safety.Count(Incident.Crime)}    Ill {safety.Count(Incident.Illness)}    Deathcare {safety.Count(Incident.Death)}", body);
                    Caption(new Rect(r.x+10,r.y+55,165,24), $"Under repair   {safety.Count(Incident.Repairs)}", body);
                    if (safety.Active > 0 && ToolButton(new Rect(r.x+191,r.y+55,171,25), "Find next incident", false)) action = Action.Locate;
                }
                if (educationOpen)
                {
                    var choice = DrawEducation(tool, education);
                    if (choice != Action.None) action = choice;
                }
                Action wasteAction = DrawSanitation(tool,sanitation,zoning.PeakSize);
                if (wasteAction != Action.None) action = wasteAction;
            }
            shoreTool = Waterfront.Required(tool);
            if (shoreTool && !BudgetOpen)
            {
                Rect shore = ShorePanel;
                Box(shore,Ink);
                Caption(new Rect(shore.x+8,shore.y+3,167,20),"WATERFRONT SITE",small);
                Caption(new Rect(shore.x+8,shore.y+21,178,22),"Place on a highlighted curb lot.",body);
                if (ToolButton(new Rect(shore.xMax-98,shore.y+9,90,29),"View coast",false)) action = Action.Coast;
            }
            peopleOpen = tool==BuildTool.People;
            var personAction = ShowPeople ? DrawPeople(residents) : Action.None;
            if (personAction!=Action.None) action=personAction;
            var projectAction = ShowProjects ? DrawProjects(tool,zoning) : Action.None;
            if (projectAction != Action.None) action = projectAction;
            r = Tray;
            Box(r, Ink);
            for (int i=0;i<5;i++) Box(new Rect(r.x+new[]{13,111,226,327,428}[i], r.y, new[]{84,101,87,87,122}[i], 3),Tint(TrayColors[i]));
            if (ToolButton(new Rect(r.x+8, r.y+6, 94, 29), "1  Roads ▾", tool == BuildTool.Road || tool == BuildTool.ReplaceRoad)) action = Action.Road;
            if (ToolButton(new Rect(r.x+106, r.y+6, 111, 29), "2  Housing ▴", UrbanDensity.IsHome(tool))) action = Action.Residential;
            if (ToolButton(new Rect(r.x+221, r.y+6, 97, 29), "3  Business ▴", UrbanDensity.IsRetail(tool) || Offices.IsOffice(tool))) action = Action.Commercial;
            if (ToolButton(new Rect(r.x+322, r.y+6, 97, 29), "4  Industrial", CityTrade.IsIndustry(tool) || tool == BuildTool.Pollution)) action = Action.Industrial;
            bool utility = CityServices.IsFacility(tool) || UtilityLinks.IsLink(tool) || CitySafety.IsStation(tool) || educationOpen || sanitationOpen || tool == BuildTool.Park || tool == BuildTool.Values;
            string utilitiesLabel = tool switch {
                BuildTool.Reclamation=>"Reclamation",BuildTool.Battery=>"Battery", BuildTool.WaterTower=>"Water tower", BuildTool.WindTurbine => "Wind turbine", BuildTool.SolarArray => "Solar array", BuildTool.Power => "Power plant", BuildTool.Water => "Water works", BuildTool.Sewage => "Treatment",
                BuildTool.Line => "Power line", BuildTool.Trench => "Pipe trench", BuildTool.Park => "Pocket park",
                BuildTool.Sanitation => "Sanitation", BuildTool.Landfill => "Landfill", BuildTool.Incinerator => "Incinerator",
                BuildTool.Values => "Property values", BuildTool.Education => "Education", _ => CityEducation.IsSchool(tool) ? CityEducation.Name(tool) :
                    CitySafety.IsStation(tool) ? CitySafety.Name(tool) : "City services"
            };
            if (ToolButton(new Rect(r.x+423, r.y+6, 132, 29), utilitiesLabel + "  ▾", utility || UtilityMenu))
                action = Action.Utilities;
            housingOpen=UrbanDensity.IsHome(tool) && !UtilityMenu && !RoadMenu && !ProjectMenu && !RailMenu;
            businessOpen=(UrbanDensity.IsRetail(tool) || Offices.IsOffice(tool)) && !UtilityMenu && !RoadMenu && !ProjectMenu && !RailMenu;
            industryOpen = (CityTrade.IsIndustry(tool) || tool==BuildTool.Warehouse || tool == BuildTool.Pollution) && !UtilityMenu && !RoadMenu && !ProjectMenu && !RailMenu;
            if (industryOpen)
            {
                Rect b = BusinessPalette;
                Box(b, Ink);
                for (int i = 0; i < CityTrade.IndustryTools.Length; i++)
                {
                    var choice = CityTrade.IndustryTools[i];
                    if (!ToolButton(new Rect(b.x+6+i*89, b.y+5, 86, 29), CityTrade.IndustryNames[i], tool==choice)) continue;
                    ChosenIndustry = choice;
                    action = Action.Source;
                }
                if (ToolButton(new Rect(b.x+452,b.y+5,91,29),"Warehouse",tool==BuildTool.Warehouse)) { ChosenIndustry=BuildTool.Warehouse; action=Action.Source; }
                if (ToolButton(new Rect(b.x+547, b.y+5, 87, 29), "Pollution", tool == BuildTool.Pollution)) action = Action.Pollution;
            }
            if (housingOpen)
            {
                Rect b=BusinessPalette; Box(b,Ink);
                if (ToolButton(new Rect(b.x+6,b.y+5,304,29),"Houses   $180",tool==BuildTool.Residential)) action=Action.Residential;
                if (ToolButton(new Rect(b.x+315,b.y+5,319,29),"Apartments   ·   4 homes   $750",tool==BuildTool.Apartments)) action=Action.Apartments;
            }
            if (businessOpen)
            {
                Rect b=BusinessPalette;
                Box(b,Ink);
                if (ToolButton(new Rect(b.x+6,b.y+5,112,29),"3   Shops",tool==BuildTool.Commercial)) action=Action.Commercial;
                if (ToolButton(new Rect(b.x+122,b.y+5,169,29),"Shopping center",tool==BuildTool.ShoppingCenter)) action=Action.ShoppingCenter;
                if (ToolButton(new Rect(b.x+295,b.y+5,138,29),"O   Offices",tool==BuildTool.Office)) action=Action.Office;
                if (ToolButton(new Rect(b.x+437,b.y+5,197,29),"Y   High-rise offices",tool==BuildTool.OfficeTower)) action=Action.OfficeTower;
            }
            if (UtilityMenu)
            {
                Rect menu = UtilityPalette;
                Box(menu, Ink);
                if (ToolButton(new Rect(menu.x+300,menu.y+145,166,28),"Reclamation  $4,600",tool==BuildTool.Reclamation)) action=Action.Reclamation;
                if (ToolButton(new Rect(menu.x+6,menu.y+145,143,28),"Battery  $1,800",tool==BuildTool.Battery)) action=Action.Battery;
                if (ToolButton(new Rect(menu.x+153,menu.y+145,143,28),"Tower  $1,400",tool==BuildTool.WaterTower)) action=Action.WaterTower;
                if (ToolButton(new Rect(menu.x+470,menu.y+145,163,28),"Utility reserves",false)) action=Action.Reserves;
                if (ToolButton(new Rect(menu.x+6,menu.y+110,305,29),"Wind turbine   $950",tool==BuildTool.WindTurbine)) action=Action.Wind;
                if (ToolButton(new Rect(menu.x+315,menu.y+110,318,29),"Solar array   $1,450",tool==BuildTool.SolarArray)) action=Action.Solar;
                if (ToolButton(new Rect(menu.x+6, menu.y+75, 152, 29), "F   Fire station", tool==BuildTool.Firehouse)) action=Action.Firehouse;
                if (ToolButton(new Rect(menu.x+162, menu.y+75, 152, 29), "L   Police station", tool==BuildTool.Police)) action=Action.Police;
                if (ToolButton(new Rect(menu.x+318, menu.y+75, 152, 29), "C   Clinic", tool==BuildTool.Clinic)) action=Action.Clinic;
                if (ToolButton(new Rect(menu.x+474, menu.y+75, 159, 29), "M   Cemetery", tool==BuildTool.Cemetery)) action=Action.Cemetery;
                if (ToolButton(new Rect(menu.x+6, menu.y+40, 160, 30), "P   Pocket park", tool==BuildTool.Park)) action=Action.Park;
                if (ToolButton(new Rect(menu.x+170, menu.y+40, 160, 30), "V   Property values", tool==BuildTool.Values)) action=Action.Values;
                if (ToolButton(new Rect(menu.x+487, menu.y+40, 146, 30), "J   Sanitation", sanitationOpen)) action=Action.Sanitation;
                if (ToolButton(new Rect(menu.x+334, menu.y+40, 149, 30), "E   Schools", educationOpen)) action=Action.Education;
                if (ToolButton(new Rect(menu.x+6, menu.y+5, 120, 30), "5  Power plant", tool==BuildTool.Power)) action=Action.Power;
                if (ToolButton(new Rect(menu.x+129, menu.y+5, 122, 30), "6  Water works", tool==BuildTool.Water)) action=Action.Water;
                if (ToolButton(new Rect(menu.x+254, menu.y+5, 140, 30), "7  Treatment", tool==BuildTool.Sewage)) action=Action.Sewage;
                if (ToolButton(new Rect(menu.x+397, menu.y+5, 115, 30), "8  Power line", tool==BuildTool.Line)) action=Action.Line;
                if (ToolButton(new Rect(menu.x+515, menu.y+5, 119, 30), "9  Pipe trench", tool==BuildTool.Trench)) action=Action.Trench;
            }
            Caption(new Rect(r.x+407, r.y+36, 224, 24), price, costLabel);
            zoneBrushOpen=CityBudget.IsZone(tool) && !RoadMenu && !UtilityMenu && !ProjectMenu && !RailMenu;
            if (zoneBrushOpen && DrawZoneBrush()) action=Action.ZoneBrush;
            parkOpen=Recreation.Park(tool) && !RoadMenu && !UtilityMenu;
            if (parkOpen) { var leisure=DrawLeisure(tool); if (leisure!=Action.None) action=leisure; }
            layoutOpen=tool==BuildTool.Layout && !RoadMenu;
            if (layoutOpen) { var shapeAction=DrawLayoutOptions(roadType); if (shapeAction!=Action.None) action=shapeAction; }
            if (RoadMenu)
            {
                Rect menu = Palette;
                Box(menu, Ink);
                if (ToolButton(new Rect(menu.x+10,menu.y+6,142,26),"Build new road",tool==BuildTool.Road)) action=Action.NewRoad;
                if (ToolButton(new Rect(menu.x+157,menu.y+6,185,26),"X   Replace existing road",tool==BuildTool.ReplaceRoad)) action=Action.ReplaceRoad;
                if (ToolButton(new Rect(menu.x+347,menu.y+6,139,26),"Walking path",tool==BuildTool.Walkway)) action=Action.Walkway;
                if (ToolButton(new Rect(menu.x+491,menu.y+6,139,26),"Del   Bulldoze",tool==BuildTool.Bulldoze)) action=Action.Bulldoze;
                for (int shape=0;shape<3;shape++)
                    if (ToolButton(new Rect(menu.x+10+shape*156,menu.y+39,152,28),RoadLayout.Names[shape],tool==BuildTool.Layout && (int)ChosenLayout==shape))
                    { ChosenLayout=(LayoutShape)shape; action=Action.Layout; }
                if (ToolButton(new Rect(menu.x+478,menu.y+39,152,28),"Street directory",false)) action=Action.StreetDirectory;
                for (int i = 0; i < RoadProfile.Count; i++)
                {
                    RoadType type = (RoadType)i;
                    Rect cell = new(menu.x + 10 + (i % 4) * 156, menu.y + 77 + (i / 4) * 51, 152, 48);
                    if (RoadButton(cell, type, roadType == type))
                    {
                        ChosenRoad = type;
                        action = Action.ChooseRoad;
                    }
                }
            }
            Rect undo = new(r.xMax - 80, r.y + 6, 72, 29);
            if (budget.CanUndo)
            {
                if (ToolButton(undo, "Undo   Z", false)) action = Action.Undo;
            }
            else Caption(undo, "Undo   Z", footer);
            Caption(new Rect(r.x + 10, r.y + 36, 434, 24), prompt, body);
            r = Hint;
            Box(r, Tint(0x26445c));
            string hint = CityServices.IsFacility(tool)
                ? "Roads carry utilities    ·    Green border: supplied    ·    Red border: missing service"
                : "WASD / arrows   Pan    ·    Middle drag   Pan    ·    Wheel / ±   Zoom    ·    Esc   Cancel";
            if (tool==BuildTool.Layout) hint="R  Road palette    ·    [ / ]  Pavement type    ·    Esc  Cancel layout    ·    Z  Undo complete layout";
            if (tool == BuildTool.Road) hint = "1 / R   Roads    ·    X   Replace    ·    [ / ]   Road type    ·    WASD   Pan    ·    Wheel   Zoom";
            if (tool==BuildTool.Bulldoze) hint="Click a building or an empty street to clear it    ·    Z restores the last demolition";
            if (tool == BuildTool.ReplaceRoad) hint = "Click a segment to replace it    ·    [ / ]   Change type    ·    X   Build new roads    ·    Z   Undo";
            if (shoreTool) hint = "Lay a zoning road within 8 m of the eastern shore   ·   Both works need electricity";
            if (tool == BuildTool.Trench) hint = "Underground view    ·    Blue: water    ·    Purple: sewer    ·    Streets include both";
            if (tool == BuildTool.Line) hint = "Overhead lines carry electricity    ·    Gold dots mark facility sockets";
            if (CitySafety.IsStation(tool))
                hint = tool == BuildTool.Cemetery ? "Deathcare reopens bereaved homes   ·   Connected street required" :
                    $"Needs {CitySafety.Required(tool)}   ·   Green border: covered   ·   Rust border: outside service";
            if (tool == BuildTool.Safety) hint = "Orange: fire   ·   Blue: crime   ·   Red: illness   ·   Purple: deathcare   ·   Gray: repairs";
            if (sanitationOpen) hint = tool == BuildTool.Incinerator ? "Needs electricity   ·   Spare capacity burns waste from connected landfills" : "Green: clear   ·   Rust: garbage waiting   ·   Full landfills stop collecting";
            if (peopleOpen) hint = "Home   Locate their house     ·     Locate   Find the resident     ·     Space   Pause to inspect";
            if (educationOpen) hint = "Green: enrolled   ·   Rust: needs a seat   ·   Schools need a connected street and all three utilities";
            if (tool == BuildTool.Park) hint = "Park benefits taper with distance   ·   Nearest open park sets the bonus   ·   $10 monthly upkeep";
            if (tool == BuildTool.Values) hint = "Value versus base    ·    Green: above    ·    Gold: at base    ·    Rust: below";
            if (CityTrade.IsIndustry(tool)) hint = "Dashed ring shows pollution reach at full production    ·    K   Inspect pollution";
            if (tool == BuildTool.Pollution) hint = "Gold  1–24 low    ·    Orange  25–59 moderate    ·    Red  60–100 high    ·    K   Return to industry";
            Caption(r, hint, footer);
            if (!FocusMode) DemandButton(demand);
            if (ToolButton(FindButton,"Find   Ctrl K",false)) action=Action.Find;
            if (ToolButton(TrialButton,TrialBadge,Trial.Active)) action=Action.Trial;
            if (ToolButton(PlanButton, Operations.Charter.Available>0?$"City hall   ·   {Operations.Charter.Available} grants":"Tab   City hall", false)) action = Action.PlanningDesk;
            if (ToolButton(LandButton, $"U   Land   {roads.Land.OwnedCount}/{CityLand.Count}", false)) action = Action.Land;
            DrawExpanded();
            GUI.matrix = old;
            return action;
        }
    }
}
