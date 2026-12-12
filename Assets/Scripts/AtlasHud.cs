using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        static readonly string[] AtlasGroups={"Streets","Local rail","Homes","Shops","Industry","Offices","Parks","Civic sites","Metro"};
        Texture2D atlasImage;
        string atlasKey;
        int atlasMonth;
        bool replayAtlas,atlasMissing;
        float nextFrame,centerNorth;
        public Vector3 AtlasPoint;

        public void OpenAtlas()
        {
            replayAtlas=false; atlasMonth=0; atlasKey=null;
            centerNorth=Mathf.Clamp(Navigation.Focus.z,-120,120);
        }
        void AtlasImage(string snapshot)
        {
            const int w=CityAtlas.Width,h=CityAtlas.Height;
            if (atlasImage==null)
                atlasImage=new Texture2D(w,h,TextureFormat.RGBA32,false) {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            byte[] pixels=snapshot==null?CityAtlas.Survey(Operations):CityAtlas.Read(snapshot);
            atlasMissing=pixels==null;
            if (atlasMissing) return;
            var colors=new Color32[pixels.Length];
            var key=System.Array.ConvertAll(CityAtlas.Colors,rgb=>(Color32)Tint(rgb));
            for (int i=0;i<pixels.Length;i++) colors[i]=key[pixels[i]];
            atlasImage.SetPixels32(colors); atlasImage.Apply(false);
        }
        PlanningAction DrawAtlas(float x,float y)
        {
            var archive=Operations.Statistics.Months;
            int first=0;
            while (first<archive.Count && string.IsNullOrEmpty(archive[first].atlas)) first++;
            int count=archive.Count-first;
            int at=archive.Count;
            if (atlasMonth!=0 && count>0)
            {
                at=first;
                while (at<archive.Count && archive[at].Number<atlasMonth) at++;
            }
            if (replayAtlas && Time.unscaledTime>=nextFrame)
            {
                nextFrame=Time.unscaledTime+.86f;
                if (++at>=archive.Count) { at=archive.Count; replayAtlas=false; }
            }
            bool live=at==archive.Count;
            var frame=live?default:archive[at];
            atlasMonth=live?0:frame.Number;
            string stamp=live?"now"+Operations.Budget.Month+"."+Operations.Budget.Quality.Revision:"month"+atlasMonth;
            if (stamp!=atlasKey)
            {
                AtlasImage(live?null:frame.atlas??"");
                atlasKey=stamp;
            }
            var mini=new Rect(x+21,y+97,158,316);
            var view=new Rect(x+191,y+97,347.6f,316);
            float right=x+554;
            var e=Event.current;
            var p=e.mousePosition;
            if (!atlasMissing)
            {
                GUI.DrawTexture(mini,atlasImage);
                if ((e.type==EventType.MouseDown || e.type==EventType.MouseDrag) && e.button==0 && mini.Contains(p))
                {
                    centerNorth=Mathf.Clamp((mini.center.y-p.y)*440/mini.height,-120,120);
                    e.Use();
                }
                float top=mini.center.y-(centerNorth+100)*mini.height/440;
                var selected=new Rect(mini.x+1,top,mini.width-2,mini.height*200/440);
                Fill(new Rect(selected.x,top,selected.width,2),Mint);
                Fill(new Rect(selected.x,selected.yMax-2,selected.width,2),Mint);
                Fill(new Rect(selected.x,top,2,selected.height),Mint);
                Fill(new Rect(selected.xMax-2,top,2,selected.height),Mint);
                GUI.DrawTextureWithTexCoords(view,atlasImage,new Rect(0,(centerNorth+120)/440,1,200f/440));
                if (view.Contains(p))
                {
                    Fill(new Rect(p.x,view.y,1,view.height),Mint);
                    Fill(new Rect(view.x,p.y,view.width,1),Mint);
                    if (GUI.Button(view,GUIContent.none,GUIStyle.none))
                    {
                        AtlasPoint=new Vector3((p.x-view.center.x)*220/view.width,0,centerNorth+(view.center.y-p.y)*200/view.height);
                        return PlanningAction.AtlasJump;
                    }
                }
            }
            else Caption(new Rect(mini.x,mini.y,470,45),"No map was recorded for this month.",darkText);
            Caption(new Rect(right,y+92,248,31),live?"Live city":"Month "+frame.Number,darkNumber);
            int population=live?Operations.People.People.Count:frame.Population;
            long money=live?Operations.Budget.Cash:frame.Cash;
            Caption(new Rect(right,y+128,249,25),population+" residents    /    "+CityBudget.Money(money),darkText);
            for (int i=0;i<AtlasGroups.Length;i++)
            {
                float left=right+i%2*123,line=y+168+i/2*25;
                Fill(new Rect(left,line+3,16,16),Ink,3);
                Fill(new Rect(left+2,line+5,12,12),Tint(CityAtlas.Colors[4+i]),2);
                Caption(new Rect(left+23,line,98,21),AtlasGroups[i],darkSmall);
            }
            Caption(new Rect(right,y+298,246,41),"Pan on the left. Click the detail map to visit that spot in the live city.",subtle);
            if (ToolButton(new Rect(right,y+347,116,29),"Earlier",false) && at>first)
            { replayAtlas=false; atlasMonth=archive[at-1].Number; }
            if (ToolButton(new Rect(right+121,y+347,126,29),"Later",false) && !live)
            { replayAtlas=false; atlasMonth=at+1==archive.Count?0:archive[at+1].Number; }
            if (ToolButton(new Rect(right,y+382,151,31),replayAtlas?"Stop playback":"Play history",replayAtlas) && count>0)
            {
                replayAtlas=!replayAtlas;
                if (replayAtlas) { atlasMonth=archive[first].Number; nextFrame=Time.unscaledTime+.86f; }
            }
            if (ToolButton(new Rect(right+156,y+382,91,31),"Live",live)) { atlasMonth=0; replayAtlas=false; }
            if (count==0) Caption(new Rect(x+22,y+428,775,27),"Map history starts at the first month-end. You can revisit up to 24 months.",subtle);
            else
            {
                float step=781f/(count+1);
                for (int i=first;i<=archive.Count;i++)
                {
                    string label=i==archive.Count?"Now":archive[i].Number.ToString();
                    if (ToolButton(new Rect(x+21+step*(i-first),y+427,step-3,29),label,i==at))
                    { atlasMonth=i==archive.Count?0:archive[i].Number; replayAtlas=false; }
                }
            }
            return PlanningAction.None;
        }
    }
}
