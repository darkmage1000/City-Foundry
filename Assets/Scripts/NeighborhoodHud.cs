using UnityEngine;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        PlanningAction DrawEnvironment(float x,float y,CityQuality quality)
        {
            float left=x+22;
            Caption(new Rect(left,y+103,775,32),"Neighborhood conditions",darkNumber);
            if (ToolButton(new Rect(x+383,y+101,186,30),"Walking access",false)) return PlanningAction.WalkMap;
            if (ToolButton(new Rect(x+578,y+101,225,30),"Property register",false)) return PlanningAction.Register;
            string average=quality.Households==0 ? "Awaiting first homes" : quality.Average+"% resident happiness";
            Caption(new Rect(left,y+149,420,26),average,darkText);
            Box(new Rect(left,y+180,350,10),MapMesh.Tint(0xc9d8e5));
            if (quality.Households>0) Box(new Rect(left,y+180,3.5f*quality.Average,10),CityQuality.Shade(quality.Average));
            Caption(new Rect(left,y+201,387,46),$"{quality.NoisyHomes} of {quality.Households} homes experience elevated noise.",darkText);
            Caption(new Rect(x+420,y+148,375,22),"DEVELOPED PROPERTIES",darkSmall);
            for (int i=0;i<3;i++)
            {
                Caption(new Rect(x+420+i*125,y+177,120,24),"Level "+(i+1),darkText);
                Caption(new Rect(x+420+i*125,y+204,120,26),quality.Levels[i].ToString(),darkNumber);
            }
            Box(new Rect(left,y+252,781,1),MapMesh.Tint(0xc9d8e5));
            Caption(new Rect(left,y+269,776,25),"Full utilities and 65% happiness for three months earn level 2 (+12% assessed value).",darkText);
            Caption(new Rect(left,y+297,781,25),"Five more months at 80% earn level 3 (+25%). Parks, schools and emergency coverage help.",darkText);
            Caption(new Rect(left,y+325,781,25),"Traffic and industry generate noise. High exposure lowers housing values and raises illness risk.",darkText);
            if (ToolButton(new Rect(left,y+383,244,33),"Noise map",false)) return PlanningAction.Noise;
            if (ToolButton(new Rect(x+278,y+383,244,33),"Happiness map",false)) return PlanningAction.Happiness;
            if (ToolButton(new Rect(x+535,y+383,268,33),"Building levels",false)) return PlanningAction.Levels;
            if (ToolButton(new Rect(left,y+424,781,32),"Resident search & travel diaries",false)) return PlanningAction.Diary;
            return PlanningAction.None;
        }
    }
}
