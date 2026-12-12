using System;
using UnityEngine;

namespace CityFoundry
{
    // A serialized checkpoint keeps mutable simulation state out of the baseline.
    // Restoring uses the same schema, validation and scene startup as a manual load.
    internal sealed class CityTrial
    {
        string original;
        double until;
        public bool Active=>original!=null;
        public bool Reviewed { get; private set; }
        public int Months=1;
        public long[] Before { get; private set; }
        public int Remaining(double now)=>Mathf.Max(0,Mathf.CeilToInt((float)(until-now)));
        public static long[] Measure(CitySave.World city)
        {
            int jobs=0,served=0;
            foreach (var person in city.People.People)
            {
                if (person.Work!=null) jobs++;
                if (person.Home.Supply==Supply.All) served++;
            }
            var budget=city.Budget;
            return new long[]{budget.Cash,budget.ProjectedNet,city.People.People.Count,jobs,served,
                budget.Quality.Average,city.Buses.Boardings+city.RailPeople.Boardings,budget.Debt};
        }
        public void Begin(CitySave checkpoint,CitySave.World city)
        {
            if (Active) throw new InvalidOperationException("Trial already active");
            var json=JsonUtility.ToJson(checkpoint);
            // Never offer a rollback that cannot be loaded.
            JsonUtility.FromJson<CitySave>(json).Restore();
            Before=Measure(city);
            until=city.Clock.Elapsed+Months*CityBudget.MonthSeconds;
            Reviewed=false;
            original=json;
        }
        public bool CheckDeadline(double now)
        {
            if (!Active || Reviewed || now<until) return false;
            return Reviewed=true;
        }
        public CitySave Original()=>JsonUtility.FromJson<CitySave>(original);
        public void End() { original=null; Before=null; Reviewed=false; }
    }

    public sealed partial class RoadSandbox
    {
        void BeginTrial()
        {
            try
            {
                hud.Trial.Begin(Snapshot(),world);
                ChangePlan(PlanningView.Closed);
                Tell("Trial started. Build first, then press Play. Saving is on hold.");
            }
            catch (Exception e) { hud.PlanMessage="Cannot start a trial. "+e.Message; }
        }
        void RestoreTrial()
        {
            if (!hud.Trial.Active) return;
            try
            {
                var data=hud.Trial.Original();
                pendingCity=data.Restore(); pendingFocus=data.focus; pendingZoom=data.zoom;
                pendingYaw=data.yaw; pendingPitch=data.pitch;
                ReloadMap();
            }
            catch (Exception e) { pendingCity=null; hud.PlanMessage="Cannot restore this trial. "+e.Message; }
        }
    }

    internal sealed partial class RoadHud
    {
        public readonly CityTrial Trial=new();
        PlanningAction confirmTrial;
        static readonly string[] Measures={"Treasury","Base monthly net","Residents","Employed","Fully serviced residents","Happiness","Bus, metro & rail rides","Outstanding loans"};
        string TrialBadge=>!Trial.Active?"What if?":Trial.Reviewed?"Review trial":$"Trial  {Trial.Remaining(Operations.Clock.Elapsed)}s";

        PlanningAction DrawTrial(float x,float y)
        {
            float left=x+22;
            if (!Trial.Active)
            {
                Caption(new Rect(left,y+100,730,36),"Try a different future",darkNumber);
                Caption(new Rect(left,y+142,780,30),"Test streets, taxes or a whole new district with the real city budget. Start paused and play when ready.",darkText);
                Caption(new Rect(left,y+192,642,24),"PAUSE FOR REVIEW AFTER",darkSmall);
                for (int i=0;i<3;i++)
                {
                    int m=i==0?1:i==1?3:6;
                    if (ToolButton(new Rect(left+i*171,y+221,164,34),m+" month"+(m==1?"":"s"),Trial.Months==m)) Trial.Months=m;
                }
                Caption(new Rect(left,y+272,766,54),"Compare the results, keep your changes or rewind to the start. Saving and loading are disabled during trials. Save first if you want a copy that survives closing the game.",darkText);
                if (ToolButton(new Rect(left,y+347,230,39),"Start trial",true)) return PlanningAction.BeginTrial;
                if (ToolButton(new Rect(left+240,y+347,188,39),"City files",false)) return PlanningAction.Files;
                Caption(new Rect(left,y+397,778,29),PlanMessage,darkText);
                return PlanningAction.None;
            }

            var current=CityTrial.Measure(Operations);
            Caption(new Rect(left,y+95,265,26),Trial.Reviewed?"TRIAL REVIEW":TrialBadge+" LEFT",darkSmall);
            Caption(new Rect(left+281,y+95,145,26),"BEFORE",darkSmall);
            Caption(new Rect(left+455,y+95,145,26),"NOW",darkSmall);
            Caption(new Rect(left+633,y+95,125,26),"CHANGE",darkSmall);
            for (int i=0;i<Measures.Length;i++)
            {
                float top=y+123+27*i;
                if (i%2==0) Box(new Rect(left-4,top,786,26),MapMesh.Tint(0xe0eaf2));
                string Format(long n)=>i<=1 || i==7 ? CityBudget.Money(n) : n.ToString("N0")+(i==5?"%":"");
                long delta=current[i]-Trial.Before[i];
                Caption(new Rect(left+6,top,267,26),Measures[i],darkText);
                Caption(new Rect(left+281,top,166,26),Format(Trial.Before[i]),darkText);
                Caption(new Rect(left+455,top,166,26),Format(current[i]),darkText);
                if (delta!=0) Box(new Rect(left+618,top+6,6,14),MapMesh.Tint((delta>0)!=(i==7)?0x057b67:0xc15833));
                Caption(new Rect(left+633,top,144,26),delta==0?"—":(delta>0?"+":"")+Format(delta),darkText);
            }
            bool keep=confirmTrial==PlanningAction.AcceptTrial,undo=confirmTrial==PlanningAction.RestoreTrial;
            Caption(new Rect(left,y+346,775,30),PlanMessage!=""?PlanMessage:keep?"Keep the trial city and discard the checkpoint? Save manually afterwards.":undo?"Discard the trial and reload the original city paused? Trial edits will be lost.":"Saving is on hold. The checkpoint lasts until you finish this trial or close the game.",darkText);
            if (ToolButton(new Rect(left,y+390,186,36),keep?"Confirm keep":"Keep changes",true))
            { if (keep) return PlanningAction.AcceptTrial; confirmTrial=PlanningAction.AcceptTrial; }
            if (ToolButton(new Rect(left+193,y+390,178,36),undo?"Confirm rewind":"Rewind",false))
            { if (undo) return PlanningAction.RestoreTrial; confirmTrial=PlanningAction.RestoreTrial; }
            if (!Trial.Reviewed && ToolButton(new Rect(left+378,y+390,194,36),"Run trial at 4×",false)) return PlanningAction.RunTrial;
            if (ToolButton(new Rect(left+579,y+390,201,36),"Back to city",false)) return PlanningAction.Close;
            return PlanningAction.None;
        }
    }
}
