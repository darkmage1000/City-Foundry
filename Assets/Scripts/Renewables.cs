using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal static class Renewables
    {
        public const int SolarPeak=80;
        public static bool Generator(BuildTool use)=>use==BuildTool.Power || use==BuildTool.WindTurbine || use==BuildTool.SolarArray;
        // Coastal exposure and broad inland wind corridors determine a site's reliable output.
        public static int Wind(Vector3 p)
        {
            float coastal=1-Mathf.Clamp01((Waterfront.BankX(p.z)-p.x)/88f);
            float exposure=.5f+.5f*Mathf.Cos((p.z+p.x*.32f)/22f);
            return Mathf.RoundToInt(22+25*coastal+13*exposure);
        }
        public static int Solar(double hour)
        {
            double light=System.Math.Sin((hour-6)*System.Math.PI/12);
            return hour<6 || hour>18 ? 0 : 10*Mathf.RoundToInt((float)light*8);
        }
        public static int Capacity(BuildingLot lot,int solar)=>lot.Use switch {
            BuildTool.WindTurbine=>Wind(lot.Center), BuildTool.SolarArray=>solar, _=>CityServices.PlantCapacity };

        public static void Rotor(MapMesh mesh,BuildingLot lot,float seconds)
        {
            float size=Mathf.Min(lot.HalfWidth*.85f,2.24f);
            var center=lot.Center+Vector3.up*4.35f-lot.Back*.22f;
            for (int i=0;i<3;i++)
            {
                float angle=seconds*(1.4f+Wind(lot.Center)*.013f)+lot.Style+i*2*Mathf.PI/3;
                Vector3 direction=Vector3.up*Mathf.Cos(angle)+lot.Along*Mathf.Sin(angle);
                Vector3 pitch=lot.Along*Mathf.Cos(angle)-Vector3.up*Mathf.Sin(angle);
                mesh.Quad(center-pitch*.09f,center+direction*size-pitch*.035f,center+direction*size+pitch*.035f,center+pitch*.13f,Tint(0xe9e7ce));
                mesh.Quad(center+pitch*.13f,center+direction*size+pitch*.035f,center+direction*size-pitch*.035f,center-pitch*.09f,Tint(0xe9e7ce));
            }
        }
    }
}
