using UnityEngine;

namespace CityFoundry
{
    internal enum WeatherKind { Mild, Showers, Wind, Clear, Heat, Storm, Clouds, Frost, Snow }
    internal readonly struct CoastalWeather
    {
        public readonly WeatherKind Kind;
        public readonly string Name;
        public readonly int Degrees,Solar,Wind,Crops,Traffic;
        public readonly bool Wet;
        public int ExtraPower=>Kind==WeatherKind.Heat || Kind==WeatherKind.Frost || Kind==WeatherKind.Snow ? 1 : 0;
        public int ExtraWater=>Kind==WeatherKind.Heat ? 1 : 0;
        public float Drift=>Kind switch {WeatherKind.Storm=>.55f,WeatherKind.Wind=>.45f,WeatherKind.Showers or WeatherKind.Snow=>.28f,WeatherKind.Clouds=>.18f,_=>0};
        public Vector3 Downwind=>Kind switch {WeatherKind.Storm=>new Vector3(-.707107f,0,.707107f),WeatherKind.Wind=>Vector3.left,
            WeatherKind.Showers=>Vector3.forward,WeatherKind.Snow=>new Vector3(-.707107f,0,-.707107f),WeatherKind.Clouds=>Vector3.back,_=>Vector3.zero};
        public string WindLabel=>Kind switch {WeatherKind.Storm=>"NW",WeatherKind.Wind=>"W",WeatherKind.Showers=>"N",WeatherKind.Snow=>"SW",WeatherKind.Clouds=>"S",_=>"calm"};
        public bool Snowing=>Kind==WeatherKind.Snow;
        CoastalWeather(WeatherKind kind,string name,int c,int solar,int wind,int crops,int traffic,bool wet=false)
        { Kind=kind; Name=name; Degrees=c; Solar=solar; Wind=wind; Crops=crops; Traffic=traffic; Wet=wet; }
        static readonly CoastalWeather[] conditions={
            new(WeatherKind.Mild,"Mild",17,100,100,100,100),
            new(WeatherKind.Showers,"Showers",15,76,110,120,90,true),
            new(WeatherKind.Wind,"Coastal wind",18,92,135,100,96),
            new(WeatherKind.Clear,"Clear skies",24,112,85,110,100),
            new(WeatherKind.Heat,"Heatwave",33,118,72,72,100),
            new(WeatherKind.Storm,"Rainstorm",20,52,145,90,78,true),
            new(WeatherKind.Clouds,"Overcast",15,70,104,100,100),
            new(WeatherKind.Frost,"Cold snap",-1,85,108,66,92),
            new(WeatherKind.Snow,"Snowfall",-4,61,114,58,72,true)
        };
        static readonly int[] firstYear={0,1,2,3,4,5,6,2,1,7,8,3};
        static readonly int[][] seasons={new[]{0,1,2,6},new[]{3,4,5,0},new[]{6,2,1,0},new[]{7,8,6,3}};
        static readonly string[] seasonNames={"Spring","Summer","Autumn","Winter"};
        public static string Season(int month)=>seasonNames[(Mathf.Max(1,month)-1)%12/3];
        public static CoastalWeather At(int month)
        {
            int n=Mathf.Max(1,month)-1, part=n%12;
            if (n<12) return conditions[firstYear[part]];
            uint value=unchecked((uint)n*747796405u+2891336453u); value=((value>>((int)(value>>28)+4))^value)*277803737u;
            return conditions[seasons[part/3][(value^(value>>22))%4]];
        }
        public string Effect=>Kind switch {
            WeatherKind.Heat=>"Homes use more power and water. Crop yields fall.",
            WeatherKind.Snow or WeatherKind.Frost=>"Homes use more power. Roads slow down and crop yields fall.",
            WeatherKind.Showers=>"Showers help farms. Streets slow down and solar output falls.",
            WeatherKind.Storm=>"Wet roads slow traffic. Wind generation rises as solar output drops.",
            WeatherKind.Wind=>"Strong coastal winds increase turbine output.",
            WeatherKind.Clear=>"Sunshine improves solar generation and crop yields.",
            WeatherKind.Clouds=>"Cloud cover reduces solar generation.",_=>"Normal generation, crop yields and travel speeds." };
    }
}
