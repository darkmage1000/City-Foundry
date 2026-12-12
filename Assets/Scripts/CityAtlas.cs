using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityFoundry
{
    // One metre per pixel. Historical maps live beside the corresponding
    // monthly statistics and are never applied back to the running world.
    internal static class CityAtlas
    {
        public const int Width=220,Height=440,Size=Width*Height;
        public static readonly int[] Colors={
            0x1e3649,0x39536b,0x236e95,0x5ba2b1,0xe6f3fc,0xffc55f,
            0x64e49a,0x6ebdff,0xed8b60,0xbba0fa,0x18bfbb,0xf0dca2,0xff82c6};
        public static byte[] Survey(CitySave.World world)
        {
            var pixels=new byte[Size];
            void Plot(int x,int z,byte code)
            {
                x+=Width/2; z+=Height/2;
                if (x>=0 && x<Width && z>=0 && z<Height) pixels[z*Width+x]=code;
            }
            for (int i=0;i<CityLand.Count;i++)
            {
                var parcel=world.Roads.Land[i];
                if (!parcel.Owned) continue;
                var g=parcel.Grid;
                for (int z=g.yMin*4;z<g.yMax*4;z++)
                for (int x=g.xMin*4;x<g.xMax*4;x++) Plot(x,z,1);
            }
            for (int z=-Height/2;z<Height/2;z++)
            {
                int edge=Mathf.RoundToInt(Waterfront.BankX(z));
                for (int x=edge;x<Width/2;x++) Plot(x,z,(byte)(x==edge?3:2));
            }
            void Line(Vector3 start,Vector3 end,byte code,int radius=0,bool dashed=false)
            {
                int steps=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(start,end)));
                for (int i=0;i<=steps;i++)
                {
                    if (dashed && i%5>=3) continue;
                    var p=Vector3.Lerp(start,end,(float)i/steps);
                    for (int a=-radius;a<=radius;a++)
                    for (int b=-radius;b<=radius;b++) Plot(Mathf.RoundToInt(p.x)+a,Mathf.RoundToInt(p.z)+b,code);
                }
            }
            foreach (var road in world.Roads.Segments)
                Line(RoadNetwork.World(road.Start),RoadNetwork.World(road.End),4,road.Profile.Lanes>=4?1:0);
            foreach (var rail in world.Zoning.Rail.Tracks)
                Line(RoadNetwork.World(rail.Start),RoadNetwork.World(rail.End),5,1);
            foreach (var line in world.Buses.Lines)
                if (line.Metro)
                    for (int j=0;j<line.Stops.Count;j++) Line(line.Stops[j],line.Stops[(j+1)%line.Stops.Count],12,0,true);
            foreach (var lot in world.Zoning.Marked)
            {
                if (!lot.Completed) continue;
                var t=lot.Use;
                byte code=(byte)(UrbanDensity.IsHome(t)?6:UrbanDensity.IsRetail(t)?7:CityTrade.IsIndustry(t)?8:
                    Offices.IsOffice(t)?9:WalkAccess.Group(t)==1?10:11);
                int w=Mathf.RoundToInt(lot.HalfWidth+lot.HalfDepth);
                int x=Mathf.RoundToInt(lot.Center.x),z=Mathf.RoundToInt(lot.Center.z);
                for (int i=-w;i<=w;i++)
                for (int j=-w;j<=w;j++)
                    if (lot.Contains(new Vector3(x+i,0,z+j),-.08f)) Plot(x+i,z+j,code);
            }
            return pixels;
        }

        // Compact runs cap storage independently of the number of city objects.
        public static string Pack(byte[] pixels)
        {
            var encoded=new List<byte>();
            for (int i=0;i<pixels.Length;)
            {
                int n=1;
                while (n<255 && i+n<pixels.Length && pixels[i+n]==pixels[i]) n++;
                encoded.Add((byte)n); encoded.Add(pixels[i]); i+=n;
            }
            return Convert.ToBase64String(encoded.ToArray());
        }
        public static byte[] Read(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length>Size*3) return null;
            byte[] runs;
            try { runs=Convert.FromBase64String(text); }
            catch (FormatException) { return null; }
            if ((runs.Length&1)!=0) return null;
            var pixels=new byte[Size]; int at=0;
            for (int i=0;i<runs.Length;i+=2)
            {
                int count=runs[i];
                if (count==0 || at+count>Size || runs[i+1]>=Colors.Length) return null;
                Array.Fill(pixels,runs[i+1],at,count); at+=count;
            }
            return at==Size?pixels:null;
        }
    }
}
