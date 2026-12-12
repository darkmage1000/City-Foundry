using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        public Petition Requested;
        public Resident Sponsor;
        readonly int[] waiting=new int[CityCouncil.Titles.Length];
        int sponsorIndex;
        PlanningAction DrawCouncil(float x,float y)
        {
            var council=Operations.Council;
            var record=council.Data;
            var people=Operations.People.People;
            int month=Operations.Budget.Month;
            float left=x+22,right=x+298;
            void Metric(int index,string label,string value)
            {
                float at=left+index*197;
                Fill(new Rect(at,y+91,190,65),Ink,8);
                Caption(new Rect(at+13,y+96,164,21),label,small);
                Caption(new Rect(at+13,y+115,164,34),value,title);
            }
            Metric(0,"RESIDENTS",people.Count.ToString());
            Metric(1,"HAPPINESS",people.Count==0?"—":Operations.Budget.Quality.Average+"%");
            Metric(2,"KEPT / MISSED",record.done+" / "+record.missed);
            Metric(3,"GRANTS EARNED",CityBudget.Money(record.earned));
            if (people.Count==0 && !council.Active)
            {
                Caption(new Rect(left,y+186,765,36),"Welcome to "+Operations.Views.Name,darkNumber);
                Caption(new Rect(left,y+235,765,53),"Start with a street, add housing along it and press Play. Residents will bring their needs here. Pick one request and deliver it within six months for a matching grant.",darkText);
                if (ToolButton(new Rect(left,y+318,239,38),"Find building tools",true)) return PlanningAction.Find;
                if (ToolButton(new Rect(left+250,y+318,234,38),"Open an example city",false)) return PlanningAction.Files;
                if (ToolButton(new Rect(left+495,y+318,241,38),"Review city grants",false)) return PlanningAction.Charter;
                Caption(new Rect(left,y+389,780,33),"Use Space to pause while you plan. The city starts paused.",subtle);
                return PlanningAction.None;
            }
            System.Array.Clear(waiting,0,waiting.Length);
            foreach (var person in people)
                for (int i=0;i<waiting.Length;i++)
                    if (CityCouncil.Needs(person,(Petition)i)) waiting[i]++;
            if (council.Active) Requested=record.issue;
            int count=0;
            if (!council.Active && (waiting[(int)Requested]==0 || month<record.reopen[(int)Requested]))
                for (int i=0;i<waiting.Length;i++)
                    if (waiting[i]>0 && month>=record.reopen[i]) { Requested=(Petition)i; break; }

            Caption(new Rect(left,y+163,246,23),"REQUESTS    /    RESIDENTS",darkSmall);
            for (int i=0;i<waiting.Length;i++)
            {
                if (waiting[i]==0 && (!council.Active || (int)Requested!=i)) continue;
                bool active=(int)Requested==i;
                var row=new Rect(left,y+190+count*30,254,27);
                bool canPick=!council.Active && month>=record.reopen[i];
                Fill(row,active?Mint:canPick && row.Contains(Event.current.mousePosition)?Tint(0xc3f3ec):Mist,5);
                Caption(new Rect(row.x+9,row.y,172,27),CityCouncil.Titles[i],active?navActive:darkText);
                Caption(new Rect(row.x+178,row.y,69,27),month<record.reopen[i]?"M"+record.reopen[i]:waiting[i].ToString(),buttonDark);
                if (canPick && GUI.Button(row,GUIContent.none,GUIStyle.none)) { Requested=(Petition)i; sponsorIndex=0; }
                count++;
            }
            int n=(int)Requested;
            if (!council.Active && (count==0 || month<record.reopen[n]))
            {
                Caption(new Rect(right,y+201,493,35),count==0?"All requests met":"No open votes",darkNumber);
                Caption(new Rect(right,y+255,484,55),count==0?"No residents currently need any of these improvements.":"Requests with a month shown can be taken up again that month.",darkText);
            }
            else
            {
                int goal=council.Active?council.Goal:CityCouncil.Target(waiting[n]);
                int served=council.Active?council.Served(people):0;
                int unresolved=council.Active?record.signers.Length-served:waiting[n];
                bool Match(Resident p)=>CityCouncil.Needs(p,Requested) && (!council.Active || council.Signed(p));
                int candidates=0;
                foreach (var p in people) if (Match(p)) candidates++;
                Sponsor=null;
                if (candidates>0)
                {
                    sponsorIndex%=candidates;
                    int at=0;
                    foreach (var p in people) if (Match(p) && at++==sponsorIndex) { Sponsor=p; break; }
                }
                Caption(new Rect(right,y+163,401,25),Sponsor==null?(unresolved>0?"No remaining signers here":"All signers served"):Sponsor.Name+"    /    "+Sponsor.Address,navActive);
                if (candidates>1 && ToolButton(new Rect(x+707,y+162,96,26),"Next",false)) sponsorIndex++;
                Caption(new Rect(right,y+193,500,50),CityCouncil.Requests[n],darkText);
                Fill(new Rect(right,y+248,504,106),Mist,7);
                string reward=CityBudget.Money(CityCouncil.Reward(goal));
                Caption(new Rect(right+12,y+252,481,27),council.Active?$"{served} / {goal} signers helped    ·    {record.streak} / 2 reviews    ·    {reward}":$"Help {goal} of {waiting[n]} signers for a {reward} grant",navActive);
                Caption(new Rect(right+12,y+282,478,44),council.Active?$"Pass two month-end reviews in a row by month {council.Deadline}. Only the original signers count.":"Pass two consecutive month-end reviews within six months. You can make one pledge at a time.",darkText);
                Fill(new Rect(right+13,y+337,478,7),Tint(0xc3d3e0),3);
                Fill(new Rect(right+13,y+337,478*Mathf.Clamp01((float)served/goal),7),Tint(0x078066),3);
                if (!council.Active && ToolButton(new Rect(right,y+367,184,36),"Make pledge",true)) return PlanningAction.SignPetition;
                if (Sponsor!=null)
                {
                    if (ToolButton(new Rect(right+192,y+367,149,36),"Visit home",false)) return PlanningAction.FindSigner;
                    if (ToolButton(new Rect(right+349,y+367,154,36),"Plan help",false)) return PlanningAction.HelpSigner;
                }
            }
            Caption(new Rect(left,y+433,780,26),string.IsNullOrEmpty(record.last)?"The council reviews returning topics six months after a pledge ends.":record.last,subtle);
            return PlanningAction.None;
        }
    }
    public sealed partial class RoadSandbox
    {
        void VisitSigner(bool help)
        {
            var person=hud.Sponsor;
            if (person==null) return;
            ChangePlan(PlanningView.Closed);
            mapCamera.Restore(person.Home.Center,Mathf.Min(23,mapCamera.Zoom),mapCamera.Yaw,mapCamera.Pitch);
            if (!help)
            {
                SetTool(BuildTool.People); residents.Select(person); residentDrawing.Mark(person); return;
            }
            switch (hud.Requested)
            {
                case Petition.Employment: SetTool(BuildTool.Commercial); break;
                case Petition.GreenSpace: SetTool(BuildTool.Playground); break;
                case Petition.Care: SetTool(BuildTool.Clinic); break;
                case Petition.CleanAir: SetTool(BuildTool.Pollution); break;
                case Petition.Quiet: ChangePlan(PlanningView.Noise); break;
                case Petition.CleanWater: ChangePlan(PlanningView.WaterMap); break;
                case Petition.Waste: SetTool(BuildTool.Sanitation); break;
                default: hud.UtilityMenu=true; break;
            }
        }
    }
}
