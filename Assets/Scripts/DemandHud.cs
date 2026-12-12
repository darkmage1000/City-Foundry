using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        public bool DemandOpen { get; private set; }
        public BuildTool DemandTool { get; private set; }
        Need selectedNeed;
        int seenNotice, chartRevision=-1, chartSecond=-1;
        Need chartNeed;
        float noticeUntil;
        bool noticeVisible;
        Texture2D chart;
        Color32[] pixels;
        static Rect DemandCard => new(20,H-100,229,64);
        static Rect NoticeCard => new(20,H-163,229,59);
        static readonly Color ChartBack=Tint(0x12283d);
        GUIStyle chartTitle,chartScore,detailText;
        public void ToggleDemand(CityDemand city)
        {
            DemandOpen=!DemandOpen;
            if (DemandOpen)
            {
                selectedNeed=city.Active>0 ? city.Top : Need.Housing;
                RoadMenu=UtilityMenu=ProjectMenu=RailMenu=false;
            }
        }
        public void Dispose() { if (atlasImage!=null) Object.Destroy(atlasImage); if(chart!=null) Object.Destroy(chart); }
        static string Band(int level) => level==2 ? "HIGH" : level==1 ? "WATCH" : "LOW";
        static Color Series(Need need) => Tint(CityDemand.Colors[(int)need]);

        void DemandButton(CityDemand city)
        {
            if(seenNotice!=city.NoticeVersion)
            {
                seenNotice=city.NoticeVersion;
                noticeUntil=Time.unscaledTime+8;
            }
            Rect r=DemandCard;
            Box(r,Ink);
            Caption(new Rect(r.x+10,r.y+4,187,16),"N   CITY DEMAND",small);
            Caption(new Rect(r.x+10,r.y+24,145,27),city.Active==0 ? "Needs met" :
                city.Active==1 ? "1 active need" : $"{city.Active} active needs",buttonLight);
            for(int i=0;i<CityDemand.Count;i++)
            {
                float x=r.x+157+i*10;
                Box(new Rect(x,r.y+20,6,30),Tint(0x2d4b65));
                float h=Mathf.Max(2,city[(Need)i].Score*.30f);
                Box(new Rect(x,r.y+50-h,6,h),Series((Need)i));
            }
            if(GUI.Button(r,GUIContent.none,GUIStyle.none)) ToggleDemand(city);
            Need recent=city.LatestNotice;
            noticeVisible=Time.unscaledTime<noticeUntil && city[recent].Level>0;
            if(!noticeVisible) return;
            r=NoticeCard;
            Box(r,Paper); Box(new Rect(r.x,r.y,4,r.height),Series(recent));
            Caption(new Rect(r.x+11,r.y+5,210,16),city.NewCount==1 ? "CITY ADVISOR    /    NEW ALERT" : $"CITY ADVISOR    /    {city.NewCount} NEW ALERTS",darkSmall);
            Caption(new Rect(r.x+11,r.y+23,212,28),CityDemand.Names[(int)recent]+"   ·   "+city[recent].Action,darkText);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none)) { DemandOpen=true; selectedNeed=recent; }
        }

        Action DrawDemand(CityDemand city)
        {
            if(chartTitle==null)
            {
                chartTitle=Text(26,Ink,true); chartScore=Text(28,Paper,true,TextAnchor.MiddleRight);
                detailText=Text(14,Ink); detailText.wordWrap=true;
            }
            Box(new Rect(0,0,W,H),new Color(.06f,.13f,.13f,.58f));
            Rect p=new((W-682)/2,(H-394)/2,682,394);
            Box(new Rect(p.x+4,p.y+5,p.width,p.height),new Color(.05f,.12f,.11f,.42f));
            Box(p,Paper);
            float x=p.x,y=p.y;
            Caption(new Rect(x+20,y+9,430,37),"City demand",chartTitle);
            Caption(new Rect(x+22,y+49,600,18),"PLANNING PRESSURE   /   0–100      ·      UP TO SIX CITY MONTHS",darkSmall);
            if(ToolButton(new Rect(p.xMax-95,y+17,75,28),"Close",false)) DemandOpen=false;
            for(int i=0;i<CityDemand.Count;i++)
            {
                var need=(Need)i; var data=city[need]; bool selected=need==selectedNeed;
                Rect row=new(x+16,y+83+i*47,175,41);
                Box(row,selected ? Ink : Tint(0xe2ebf3));
                Box(new Rect(row.x,row.y,4,row.height),Series(need));
                Caption(new Rect(row.x+12,row.y+1,107,27),CityDemand.Names[i],selected ? buttonLight : buttonDark);
                Caption(new Rect(row.x+126,row.y+2,46,23),data.Score.ToString(),selected ? body : darkText);
                Box(new Rect(row.x+13,row.y+31,148,3),selected ? Tint(0x406886) : Tint(0xc9d8e5));
                Box(new Rect(row.x+13,row.y+31,1.48f*data.Score,3),selected ? Series(need) : Color.Lerp(Series(need),Ink,.28f));
                if(GUI.Button(row,GUIContent.none,GUIStyle.none)) selectedNeed=need;
            }
            var reading=city[selectedNeed];
            Rect plotCard=new(x+203,y+83,462,177);
            Box(plotCard,ChartBack);
            Caption(new Rect(plotCard.x+15,plotCard.y+6,270,27),CityDemand.Names[(int)selectedNeed],title);
            Caption(new Rect(plotCard.x+16,plotCard.y+33,269,17),Band(reading.Level)+" PRESSURE",small);
            Caption(new Rect(plotCard.xMax-94,plotCard.y+5,78,39),reading.Score.ToString(),chartScore);
            Rect plot=new(plotCard.x+41,plotCard.y+59,403,90);
            if(Event.current.type==EventType.Repaint)
            {
                UpdateChart(city);
                GUI.DrawTexture(plot,chart);
            }
            Caption(new Rect(plotCard.x+12,plot.y-8,29,17),"100",small);
            Caption(new Rect(plotCard.x+16,plot.y+36,22,17),"50",small);
            Caption(new Rect(plotCard.x+20,plot.yMax-9,15,17),"0",small);
            int months=ChartMonths(city);
            Caption(new Rect(plot.x,plot.yMax+4,74,18),$"−{months} mo",small);
            Caption(new Rect(plot.center.x-14,plot.yMax+4,60,18),$"−{months*.5f:0.#} mo",small);
            Caption(new Rect(plot.xMax-26,plot.yMax+4,32,18),"Now",small);
            Caption(new Rect(x+207,y+268,448,65),reading.Detail,detailText);
            if (reading.Level==0)
                Caption(new Rect(x+207,y+340,201,34),"No action needed",darkText);
            else if(ToolButton(new Rect(x+207,y+340,201,34),reading.Action,false))
            {
                DemandTool=reading.Tool;
                DemandOpen=false;
                return Action.DemandBuild;
            }
            Caption(new Rect(x+422,y+340,230,34),$"{city.Active} active   ·   Updates in city time",darkSmall);
            return Action.None;
        }

        static int ChartMonths(CityDemand city) => Mathf.Clamp(Mathf.CeilToInt((float)city.Now/CityBudget.MonthSeconds),1,6);

        void UpdateChart(CityDemand city)
        {
            const int w=403,h=90;
            int second=(int)city.Now;
            if(chart!=null && chartRevision==city.Revision && chartNeed==selectedNeed && second==chartSecond) return;
            chartRevision=city.Revision; chartNeed=selectedNeed; chartSecond=second;
            if(chart==null)
            {
                chart=new Texture2D(w,h,TextureFormat.RGBA32,false);
                chart.wrapMode=TextureWrapMode.Clamp; chart.filterMode=FilterMode.Bilinear;
                pixels=new Color32[w*h];
            }
            Color ink=Series(selectedNeed);
            double oldest=city.LastSample-(city.SampleCount-1)*CityDemand.Interval;
            float lastY=city[selectedNeed].Score*(h-3)/100f+1;
            float previousY=-1;
            int span=ChartMonths(city)*CityBudget.MonthSeconds;
            Color rule=Tint(0x37504d);
            for(int x=0;x<w;x++)
            {
                double t=second-(w-1-x)*(double)span/(w-1);
                bool known=t>=oldest && city.SampleCount>0;
                float score=0;
                if(known && t>=city.LastSample)
                {
                    float f=second==city.LastSample ? 1 : (float)((t-city.LastSample)/(second-city.LastSample));
                    score=Mathf.Lerp(city.Past(selectedNeed,0),city[selectedNeed].Score,f);
                }
                else if(known)
                {
                    float ago=(float)((city.LastSample-t)/CityDemand.Interval);
                    int newer=Mathf.Min((int)ago,city.SampleCount-1);
                    score=Mathf.Lerp(city.Past(selectedNeed,newer),city.Past(selectedNeed,Mathf.Min(newer+1,city.SampleCount-1)),ago-newer);
                }
                float sy=score*(h-3)/100f+1;
                for(int y=0;y<h;y++)
                {
                    bool grid=y==1 || y==h/2 || y==h-2 || x%67==0;
                    Color c=grid ? rule : ChartBack;
                    if(known && y<sy) c=Color.Lerp(c,ink,.08f+.23f*y/h);
                    if (known)
                    {
                        float edge=previousY<0 ? sy : previousY;
                        float distance=Mathf.Max(0,Mathf.Max(Mathf.Min(edge,sy)-y,y-Mathf.Max(edge,sy)));
                        if (distance<2) c=Color.Lerp(c,ink,Mathf.Clamp01(2-distance));
                    }
                    if(x>=w-5 && (x-w+3)*(x-w+3)+(y-Mathf.Clamp(lastY,2,h-3))*(y-Mathf.Clamp(lastY,2,h-3))<8) c=Color.white;
                    pixels[y*w+x]=c;
                }
                previousY=known ? sy : -1;
            }
            chart.SetPixels32(pixels); chart.Apply(false,false);
        }
    }
}
