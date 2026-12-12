using System;
using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    public sealed partial class RoadSandbox
    {
        bool homeScreen;
        static bool startingCity;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ClearSceneTransition()
        {
            startingCity=false; pendingCity=null;
        }
        void PrepareHome()
        {
            homeScreen=!startingCity && pendingCity==null;
            startingCity=false;
            if (!homeScreen) return;
            // The title scene is a disposable copy. It never reads a player city
            // into the simulation or advances a real treasury.
            try
            {
                pendingCity=ExampleTown.Meridian();
                pendingFocus=new Vector3(-11,0,-3); pendingYaw=24; pendingPitch=50; pendingZoom=47;
            }
            catch (Exception e)
            {
                homeScreen=false;
                Debug.LogWarning("Starting a fresh city because the preview failed. "+e.Message);
            }
        }
        void UpdateHome()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) hud.HomeBack();
            float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);
            world.Signals.Time+=dt;
            traffic.Step(dt,residents); residentDrawing.Pose(residents);
            world.Aviation.Step(dt); civic.Aircraft(world.Aviation);
            railDrawing.DrawTrains(zoning.Rail); civic.Pose();
            Shader.SetGlobalFloat(NightTint,0);
            Shader.SetGlobalFloat("_FoundryTime",Time.unscaledTime);
            Shader.SetGlobalVector("_FoundryLight",new Vector4(-.48f,.55f,0,0));
            heading=Mathf.Repeat(heading+dt*1.75f,360);
            eye=lookAt-Quaternion.Euler(elevation,heading,0)*Vector3.forward*radius;
            horizonRoot.position=eye;
            mapCamera.Tour(eye,Quaternion.Euler(elevation,heading-13,0));
        }
    }

    internal sealed partial class RoadHud
    {
        enum HomePage { Start, Examples, Load, Help }
        HomePage homePage;
        GUIStyle logo,menuLabel,menuTitle;
        static readonly (string city,string info,PlanningAction action)[] Examples={
            ("Meridian","Flights, metro & cycling",PlanningAction.Meridian),
            ("Juniper Square","Neighborhoods, buses & parks",PlanningAction.ExampleTown),
            ("Gull Harbor","Ferries, ocean trade & storm protection",PlanningAction.HarborTown),
            ("Founders Crossing","Regional trains & level crossings",PlanningAction.CrossingTown),
            ("Cedar Junction","Warehousing & freight",PlanningAction.FreightTown)
        };
        public void HomeBack() { homePage=HomePage.Start; PlanMessage=""; }
        public PlanningAction HomeMenu()
        {
            Init();
            logo??=Text(43,Paper,true);
            menuTitle??=Text(25,Paper,true);
            menuLabel??=Text(17,Paper,true);
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1));
            var result=HomeContent();
            DrawExpanded();
            GUI.matrix=old;
            return result;
        }
        PlanningAction HomeContent()
        {
            float x=46,y=(H-570)/2;
            float left=x+27;
            Fill(new Rect(x+2,y+6,425,570),new Color(.02f,.06f,.11f,.27f),17);
            Fill(new Rect(x,y,425,570),new Color(.041f,.115f,.182f,.965f),17);
            Fill(new Rect(left,y+35,9,44),Mint,1);
            Fill(new Rect(left+9,y+35,31,9),Mint,1);
            Fill(new Rect(left+9,y+53,22,8),Paper,1);
            Caption(new Rect(left+54,y+23,313,64),"City Foundry",logo);
            Fill(new Rect(left,y+106,371,1),Slate);
            bool Card(float at,string label,string note,bool main=false)
            {
                Rect r=new(left,y+at,371,63);
                bool hover=r.Contains(Event.current.mousePosition);
                Fill(r,main?(hover?Tint(0x93efd8):Mint):hover?Hover:Tint(0x223f58),8);
                Caption(new Rect(left+15,r.y+6,309,26),label,main?Sized(navActive,17):menuLabel);
                Caption(new Rect(left+15,r.y+30,317,26),note,main?Sized(darkText,14):Sized(muted,14));
                Caption(new Rect(r.xMax-35,r.y+5,22,51),"›",main?darkNumber:title);
                if (!GUI.Button(r,GUIContent.none,GUIStyle.none)) return false;
                CitySound.Tap(); return true;
            }
            if (homePage==HomePage.Start)
            {
                Caption(new Rect(left,y+127,366,26),"COASTAL REGION     /     CITY BUILDER",small);
                if (Card(169,"New city","Start paused with $50,000 and a highway link",true)) return PlanningAction.NewCity;
                if (Card(242,"Play Meridian","Run a city with an airport and metro")) return PlanningAction.Meridian;
                if (Card(315,"Explore example cities","Choose from five working cities")) homePage=HomePage.Examples;
                if (Card(388,"Load city","Manual saves and automatic backups")) { RefreshFiles(); RefreshAutos(); homePage=HomePage.Load; }
                if (ToolButton(new Rect(left,y+477,371,43),"How to play",false)) homePage=HomePage.Help;
            }
            else
            {
                string heading=homePage==HomePage.Examples?"Example cities":homePage==HomePage.Load?"Load a city":"Your first neighborhood";
                Caption(new Rect(left,y+120,369,42),heading,menuTitle);
                if (homePage==HomePage.Examples)
                {
                    for (int i=0;i<Examples.Length;i++)
                        if (Card(168+68*i,Examples[i].city,Examples[i].info,i==0)) return Examples[i].action;
                }
                else if (homePage==HomePage.Load)
                {
                    for (int i=0;i<fileLabels.Length;i++)
                    {
                        string text=fileLabels[i];
                        if (Card(167+70*i,"City "+(i+1),text))
                        {
                            if (occupied[i]) { FileSlot=i+1; return PlanningAction.Load; }
                            PlanMessage="This slot is empty.";
                        }
                    }
                    if (autos.Count>0)
                    {
                        if (Card(387,"Autosave "+(autoIndex+1)+" of "+autos.Count,autos[autoIndex].label,true)) return PlanningAction.ResumeAuto;
                        if (autos.Count>1 && ToolButton(new Rect(left,y+458,370,34),"Next autosave",false)) autoIndex=(autoIndex+1)%autos.Count;
                    }
                    else Caption(new Rect(left,y+398,365,60),"Enable automatic saves in City hall under Settings.",muted);
                }
                else
                {
                    void Tip(int i,string title,string detail)
                    {
                        float top=y+171+i*67;
                        Caption(new Rect(left,top,355,23),title,menuLabel);
                        Caption(new Rect(left,top+23,365,41),detail,muted);
                    }
                    Tip(0,"1    Extend the starter road","Choose Roads. Click its end near the highway and another grid point. Drag with the middle mouse to pan.");
                    Tip(1,"2    Give people a place to live","Choose Housing and click a curb lot. Place a shop nearby for jobs. Space starts or pauses time.");
                    Tip(2,"3    Connect utilities","Use City services. Water and sewage need shoreline streets. Roads carry utilities between connected lots.");
                    Tip(3,"4    Hear from residents","Open City hall with Tab. Choose a council pledge or use Ctrl K to find a tool by name.");
                    Tip(4,"5    Keep an experiment safe","What if? lets you rewind a trial. Use F5 to save and F9 to load. F6 takes you on a tour.");
                }
                if (ToolButton(new Rect(left,y+511,371,36),"Back",false)) HomeBack();
            }
            if (PlanMessage!="")
            {
                var notice=new Rect(x+442,y,Mathf.Min(563,W-504),68);
                Box(notice,Ink); Caption(new Rect(notice.x+13,notice.y+5,notice.width-26,58),PlanMessage,body);
            }
            if (ToolButton(new Rect(W-266,72,233,35),ReadingLens?"F8   Magnifier on":"F8   Enlarge on hover",ReadingLens)) ReadingLens=!ReadingLens;
            if (ToolButton(new Rect(W-266,29,233,37),CitySound.Label,CitySound.Level!=0)) CitySound.Cycle();
            var badge=new Rect(W-302,H-81,269,50);
            Box(badge,Ink);
            Fill(new Rect(badge.x+15,badge.y+20,10,10),Mint,5);
            Caption(new Rect(badge.x+36,badge.y+5,215,40),"Live preview    /    Meridian",nav);
            return PlanningAction.None;
        }
    }
}
