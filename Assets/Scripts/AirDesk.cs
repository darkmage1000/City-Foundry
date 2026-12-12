using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class CivicDrawing
    {
        readonly MapMesh planes;
        bool hasAircraft;
        public void Aircraft(CityAviation flights)
        {
            if (!hasAircraft && flights.Data.fields.Count==0) return;
            hasAircraft=flights.Data.fields.Count>0;
            planes.Clear();
            foreach (var f in flights.Data.fields)
            {
                if (f.tour!=null)
                {
                    var p=f.tour.Position;
                    for (int i=0;i<4;i++) planes.Disc(p+new Vector3((i%2-.5f)*.39f,.49f,i/2*.48f),.2f,Tint((i%2==0)?0xef9e51:0x4ca693),7);
                }
                if (!f.Flying) continue;
                var position=f.Position;
                float pitch=f.time<7?-.31f:f.time>=19?.31f:0;
                var turn=Quaternion.Euler(0,0,pitch*Mathf.Rad2Deg);
                Vector3 At(float x,float z,float y)=>position+turn*new Vector3(x,y,z);
                Color trim=Tint(f.active==CityAviation.Route.Freight?0xd27934:f.active==CityAviation.Route.Holiday?0xc84f61:0x277e89);
                var white=Tint(0xfff6de);
                for (int i=0;i<8;i++)
                {
                    Vector3 Hull(int side,float x,float radius)=>At(x,Mathf.Sin(side*Mathf.PI/4)*radius,.46f+Mathf.Cos(side*Mathf.PI/4)*radius);
                    var a=Hull(i,-1.66f,.37f); var b=Hull(i+1,-1.66f,.37f);
                    var c=Hull(i+1,1.68f,.4f); var d=Hull(i,1.68f,.4f);
                    planes.Quad(a,b,c,d,i==1 || i==6?trim:i>=3 && i<=4?Tint(0x848d9a):white);
                    planes.Triangle(c,d,At(2.48f,0,.39f),i==0 || i==7?Tint(0x305574):white);
                    planes.Triangle(a,b,At(-2.41f,0,.56f),trim);
                }
                planes.Triangle(At(-2.18f,0,.55f),At(-2.26f,0,1.56f),At(-1.22f,0,.64f),trim);
                foreach (int sign in new[]{-1,1})
                {
                    planes.Quad(At(.71f,0,.41f),At(-.5f,sign*2.88f,.55f),At(-1,sign*2.88f,.55f),At(-.74f,0,.41f),white);
                    planes.Triangle(At(-1.31f,0,.6f),At(-2.16f,sign*1.16f,.69f),At(-2.24f,0,.56f),white);
                    planes.Strip(At(-.51f,sign*.92f,.25f),At(.44f,sign*.92f,.25f),.42f,trim);
                    planes.Disc(At(-.74f,sign*2.83f,.58f),.09f,Palette(sign==1?0xff4c42:0x5bee9a,.1f),6);
                }
            }
            planes.Apply();
        }
    }

    internal sealed partial class RoadHud
    {
        public int AirportIndex;
        PlanningAction DrawAirport(float x,float y)
        {
            var fields=Operations.Aviation.Data.fields;
            float left=x+22;
            Caption(new Rect(left,y+101,422,29),"Regional airports    /    "+fields.Count,darkNumber);
            if (ToolButton(new Rect(x+615,y+99,190,32),"Public transport",false)) return PlanningAction.Transit;
            if (fields.Count==0)
            {
                Caption(new Rect(left,y+158,769,56),"Unlock the regional airport at 32 developed lots. Leave a 28 × 12 m site near a road with two-way access to the interstate. Keep the east and west approaches clear.",darkText);
                Caption(new Rect(left,y+232,770,55),"Choose a shuttle, holiday charter or cargo flight. Visitors pay $6 on arrival and can walk to attractions. Freight enters the same markets as rail and sea cargo.",darkText);
            }
            else
            {
                AirportIndex=Mathf.Clamp(AirportIndex,0,fields.Count-1);
                var field=fields[AirportIndex];
                if (fields.Count>1 && ToolButton(new Rect(x+414,y+99,194,32),"Next terminal",false)) AirportIndex=(AirportIndex+1)%fields.Count;
                Caption(new Rect(left,y+145,772,26),$"Terminal {AirportIndex+1}    /    {CityAviation.Names[(int)field.active]}    /    {field.Phase}    /    {field.arrivals} flights landed",navActive);
                Caption(new Rect(left,y+180,777,24),"NEXT FLIGHT    /    VISITORS    /    FREIGHT CAPACITY    /    INTERVAL",darkSmall);
                for (int i=0;i<3;i++)
                {
                    var route=(CityAviation.Route)i;
                    float offset=left+i*263;
                    if (ToolButton(new Rect(offset,y+207,254,31),CityAviation.Names[i],field.scheduled==route)) field.scheduled=route;
                    Caption(new Rect(offset,y+241,254,26),$"{CityAviation.Party(route)} visitors   /   {CityAviation.Capacity(route)} units   /   {CityAviation.Interval(route)}s",buttonDark);
                }
                Caption(new Rect(left,y+276,776,24),$"Import stock    /    {CityTrade.CargoNames[(int)field.order]}   {field.Stock(field.order)} of 12    /    {field.WaitingCargo} waiting to export",darkText);
                for (int i=0;i<5;i++)
                    if (ToolButton(new Rect(left+i*157,y+305,151,30),CityTrade.CargoNames[i],(int)field.order==i)) field.order=(Cargo)i;
                Caption(new Rect(left,y+346,779,26),$"{field.guests} visitors    /    {CityBudget.Money(field.guests*6L+field.admissions)} admission income    /    {field.imports} imports used    /    {field.exports} exports flown",darkText);
                if (ToolButton(new Rect(x+298,y+395,203,34),"Locate airport",false)) return PlanningAction.LocateAirport;
                if (field.Flying && ToolButton(new Rect(x+509,y+395,294,34),"Ride this flight",true)) return PlanningAction.RidePlane;
            }
            if (Operations.Zoning.Unlocked(BuildTool.Airport))
            {
                if (ToolButton(new Rect(left,y+395,265,34),"Build airport   $18,000",false)) return PlanningAction.NewAirport;
            }
            else Caption(new Rect(left,y+395,450,34),$"{Operations.Zoning.PeakSize} / 32 developed lots at peak",darkSmall);
            return PlanningAction.None;
        }
    }
}
