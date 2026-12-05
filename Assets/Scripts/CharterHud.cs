using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        bool journalOpen;
        int charterPage;
        public int GrantId;
        public Vector3 JournalPoint;
        PlanningAction DrawCharter(float x,float y)
        {
            var charter=Operations.Charter; float left=x+21;
            GUI.Label(new Rect(left,y+99,280,31),"City charter",darkNumber);
            if (ToolButton(new Rect(x+332,y+103,173,29),"Development grants",!journalOpen) && journalOpen) { journalOpen=false; charterPage=0; }
            if (ToolButton(new Rect(x+511,y+103,145,29),"City journal",journalOpen) && !journalOpen) { journalOpen=true; charterPage=0; }
            int size=journalOpen?6:4,count=journalOpen?charter.Journal.Count:CityCharter.Grants.Length;
            int pages=Mathf.Max(1,(count+size-1)/size); charterPage=Mathf.Clamp(charterPage,0,pages-1);
            if (journalOpen && count==0) GUI.Label(new Rect(left,y+182,780,45),"Service changes, city grants, major weather and public events appear here.",darkText);
            for (int row=0;row<size && charterPage*size+row<count;row++)
            {
                int id=charterPage*size+row;
                if (journalOpen)
                {
                    var e=charter.Journal[id]; float top=y+153+row*38;
                    Box(new Rect(left,top,783,34),row%2==0?Tint(0xe5e9df):Paper);
                    GUI.Label(new Rect(left+9,top+7,74,22),"M"+e.month,darkSmall);
                    GUI.Label(new Rect(left+74,top+5,624,27),e.text,darkText);
                    if (e.locate && ToolButton(new Rect(x+713,top+3,86,27),"Locate",false)) { JournalPoint=e.point; return PlanningAction.FindEntry; }
                }
                else
                {
                    var grant=CityCharter.Grants[id]; float top=y+151+row*55;
                    Box(new Rect(left,top,783,51),row%2==0?Tint(0xe5e9df):Paper);
                    GUI.Label(new Rect(left+10,top+4,271,22),grant.Name,darkText);
                    GUI.Label(new Rect(left+10,top+26,473,21),grant.Rule,darkSmall);
                    GUI.Label(new Rect(x+493,top+15,89,23),$"{charter.Progress(id)}/{grant.Target}",darkText);
                    GUI.Label(new Rect(x+581,top+15,95,23),CityBudget.Money(grant.Award),darkText);
                    if (charter.Claimed(id)) GUI.Label(new Rect(x+698,top+15,102,23),"Received",darkSmall);
                    else if (charter.Earned(id) && ToolButton(new Rect(x+685,top+10,112,30),"Claim grant",true)) { GrantId=id; return PlanningAction.ClaimGrant; }
                }
            }
            if (ToolButton(new Rect(left,y+394,82,29),"Prev",false)) charterPage=(charterPage+pages-1)%pages;
            GUI.Label(new Rect(x+117,y+399,82,23),$"{charterPage+1} / {pages}",darkText);
            if (ToolButton(new Rect(x+189,y+394,82,29),"Next",false)) charterPage=(charterPage+1)%pages;
            GUI.Label(new Rect(x+309,y+400,494,22),journalOpen?"Newest entries first. The journal keeps the last 48 updates.":$"{charter.Available} grants ready to claim. Each grant pays once per city.",darkSmall);
            return PlanningAction.None;
        }
    }
}
