using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class CivicDrawing
    {
        readonly MapMesh floodWorks;
        static void Wall(MapMesh mesh,Vector3 c,Color color)
        {
            Vector3 Top(float z)=>new(Waterfront.BankX(z)+.7f,.66f,z);
            for (int i=-12;i<12;i+=2)
            {
                var a=Top(c.z+i); var b=Top(c.z+i+2);
                mesh.Quad(a,b,b-Vector3.up,a-Vector3.up,Tint(0x485867));
                mesh.Quad(b,a,a-Vector3.up,b-Vector3.up,Tint(0x485867));
                mesh.Strip(a,b,.77f,color);
                if (i%4==0) mesh.Disc(a+Vector3.up*.05f,.48f,Tint(0x293f51),8);
            }
        }
        public void Defences(FloodProtection flood)
        {
            floodWorks.Clear();
            foreach (var d in flood.Works)
            {
                if (d.wall) Wall(floodWorks,d.center,Tint(0xe6d6bc));
                else
                {
                    var p=d.center+Vector3.up*.19f;
                    floodWorks.Disc(p,.51f,Tint(0x293f51),10);
                    for (int i=-2;i<=2;i++)
                        floodWorks.Strip(p+new Vector3(-.29f,.01f,i*.12f),p+new Vector3(.29f,.01f,i*.12f),.065f,Tint(0x85b4bb));
                }
            }
            floodWorks.Apply();
        }
        public void FloodMap(FloodProtection flood,LotZoning zoning,float reach)
        {
            overlay.Clear();
            for (int z=RoadNetwork.MinZ*4;z<RoadNetwork.MaxZ*4;z+=4)
            for (int j=0;j<reach;j+=4)
            {
                var p=new Vector3(Waterfront.BankX(z+2)-j-2,0,z+2);
                var level=flood.Risk(p,reach);
                var color=Tint(level==2?0xea6d4d:level==1?0xf9c367:0x28b993);
                overlay.Strip(p+new Vector3(0,.22f,-1.72f),p+new Vector3(0,.22f,1.72f),.27f,color);
                overlay.Strip(p+new Vector3(-1.72f,.22f,0),p+new Vector3(1.72f,.22f,0),.27f,color);
            }
            foreach (var lot in zoning.Marked)
            {
                if (!FloodProtection.Exposed(lot) || FloodProtection.Potential(lot.Center,reach)==0) continue;
                int risk=flood.Risk(lot.Center,reach);
                Outline(lot,Tint(risk==2?0xbf302d:risk==1?0xf19623:0x0aba82));
            }
            overlay.Apply();
        }
        public void PreviewDefence(FloodProtection.Defence? candidate)
        {
            pointer.Clear();
            if (candidate.HasValue)
            {
                var d=candidate.Value;
                if (d.wall) Wall(pointer,d.center,Tint(0x61e1c5));
                else
                {
                    var c=d.center+Vector3.up*.32f;
                    Vector3 At(int i)=>c+Quaternion.Euler(0,i*9,0)*Vector3.right*FloodProtection.DrainRadius;
                    for (int i=0;i<40;i++) pointer.Strip(At(i),At(i+1),.32f,Tint(0x0f786a));
                    pointer.Disc(c,.78f,Tint(0x61e1c5),10);
                }
            }
            pointer.Apply();
        }
    }
    internal sealed partial class RoadHud
    {
        public bool SimulateStorm,WallTool;
        public float FloodReach=>SimulateStorm?27:FloodProtection.Reach(Operations.Budget.Month);
        public int FloodBill,AtRisk,Avoided;
        static Rect FloodKey=>new(20,78,313,172);
        PlanningAction FloodBar(Rect b)
        {
            var key=FloodKey;
            Box(key,Ink);
            float at=key.x+13;
            string label=SimulateStorm?"STORM PREVIEW":"NOW   /   "+CoastalWeather.At(Operations.Budget.Month).Name;
            Caption(new Rect(at,key.y+8,285,21),label,small);
            Caption(new Rect(at,key.y+32,285,25),$"{AtRisk} exposed   /   {CityBudget.Money(FloodBill)} cleanup",nav);
            Caption(new Rect(at,key.y+59,285,22),CityBudget.Money(Avoided)+" avoided with current protection",body);
            Caption(new Rect(at,key.y+83,285,22),"Red   $160       Amber   $60       Green   Safe",body);
            Caption(new Rect(at,key.y+111,285,21),"Last bill   "+CityBudget.Money(Operations.Budget.Flood.LastBill)+"    /    Saved   "+CityBudget.Money(Operations.Budget.Flood.Prevented),muted);
            Caption(new Rect(at,key.y+137,285,24),"Treasury    "+CityBudget.Money(Operations.Budget.Cash),nav);
            if (ToolButton(new Rect(b.x+8,b.y+7,107,29),"Now",!SimulateStorm)) { SimulateStorm=false; return PlanningAction.RefreshFlood; }
            if (ToolButton(new Rect(b.x+121,b.y+7,152,29),"Test a storm",SimulateStorm)) { SimulateStorm=true; return PlanningAction.RefreshFlood; }
            if (ToolButton(new Rect(b.x+288,b.y+7,195,29),"Drain    $480",!WallTool)) WallTool=false;
            if (ToolButton(new Rect(b.x+489,b.y+7,194,29),"Seawall    $1,250",WallTool)) WallTool=true;
            Caption(new Rect(b.x+12,b.y+39,b.width-26,23),PlanMessage!=""?PlanMessage:
                WallTool?"Click the shore to protect a 24 m section. Construction is real in both views.":
                "Click a street. A drain reduces risk by one level within 16 m. Construction is real in both views.",body);
            return PlanningAction.None;
        }
    }
    public sealed partial class RoadSandbox
    {
        void DrawFloodRisk()
        {
            hud.FloodBill=budget.Flood.Estimate(zoning.Marked,hud.FloodReach,out hud.AtRisk,out hud.Avoided);
            civic.FloodMap(budget.Flood,zoning,hud.FloodReach);
        }
        void FloodInput(Vector3? point)
        {
            hud.PlanMessage="";
            if (!point.HasValue) { civic.PreviewDefence(null); return; }
            var reason=budget.Flood.Site(point.Value,hud.WallTool,roads,out var proposal);
            civic.PreviewDefence(reason==null?proposal:null);
            if (reason!=null) { hud.PlanMessage=reason; return; }
            if (budget.Cash<proposal.Cost) { hud.PlanMessage="Not enough cash for this defence."; return; }
            int saved=0;
            foreach (var lot in zoning.Marked)
            {
                if (!FloodProtection.Exposed(lot) || !proposal.Covers(lot.Center)) continue;
                int risk=budget.Flood.Risk(lot.Center,hud.FloodReach);
                if (risk==0) continue;
                int after=proposal.wall?0:FloodProtection.Potential(lot.Center,hud.FloodReach)-1;
                saved+=FloodProtection.Bill(risk)-FloodProtection.Bill(after);
            }
            hud.PlanMessage=$"Click to build   ·   {CityBudget.Money(proposal.Cost)} + {CityBudget.Money(CityBudget.Maintenance(proposal.Cost))}/mo   ·   Cleanup avoided in this view   {CityBudget.Money(saved)}";
            if (Input.GetMouseButtonDown(0) && budget.Protect(proposal))
            {
                budget.Assess(zoning.Marked); civic.Defences(budget.Flood); DrawFloodRisk();
            }
        }
    }
}
