using System.Collections.Generic;
using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed class Interstate
    {
        public static readonly Vector2Int Gate = new(RoadNetwork.MinX, 0);
        public static readonly Vector2Int StarterEnd = new(-15, 0);
        public const int Extent = 430;
        public const float Axis = -116;
        public const float OuterLane = 4.25f;
        const float BridgeHeight = 3.3f;
        readonly MapMesh mesh;

        public static Vector3 Lane(bool north, float z, bool outer = true) =>
            new(Axis + (north ? 1 : -1) * (outer ? OuterLane : 2.5f), .14f, z);

        // Ramps meet the surface arterial on either side of the raised bridge.
        public static Vector3[] Ramp(bool north, bool inbound)
        {
            int side = north ? 1 : -1;
            int sign = inbound ? -side : side;
            return new[] { Lane(north, sign*30), new Vector3(Axis+side*5.1f,.14f,sign*21),
                new Vector3(Axis+side*9.2f,.14f,sign*12), new Vector3(Axis+side*12,.14f,sign*5),
                new Vector3(Axis+side*12,.14f,0) };
        }

        public static Vector3[] Arterial(bool fromFarSide)
        {
            var line = new List<Vector3>();
            if (fromFarSide)
            {
                line.Add(new(Axis-12,.14f,0));
                line.Add(new(Axis-5.7f,BridgeHeight,0));
                line.Add(new(Axis+5.7f,BridgeHeight,0));
            }
            line.Add(new(Axis+12,.14f,0));
            line.Add(RoadNetwork.World(Gate,.14f));
            return line.ToArray();
        }

        public Interstate(Transform root, Material mat)
        {
            mesh = new MapMesh(root, "Interstate and diamond interchange", mat);
            foreach (bool north in new[] { false, true })
            {
                float side = north ? 1 : -1;
                Vector3 a = new(Axis+side*3.4f,.08f,-Extent), b = new(a.x,.08f,Extent);
                mesh.Strip(a,b,5.55f,Tint(0xd7cdb4));
                mesh.Strip(a+Vector3.up*.02f,b+Vector3.up*.02f,5.18f,Tint(0x485457));
                for (int z=-Extent; z<Extent; z+=5)
                    mesh.Strip(new(a.x,.125f,z),new(a.x,.125f,z+2),.13f,Tint(0xf2eedc));
                foreach (int edge in new[] {-1,1})
                {
                    float x = a.x + side * edge * 2.26f;
                    mesh.Strip(new(x,.126f,-Extent),new(x,.126f,Extent),.095f,Tint(edge<0 ? 0xe7bc71 : 0xe1decf));
                }
                DrawLink(Ramp(north,true),2.15f,false);
                DrawLink(Ramp(north,false),2.15f,false);
            }
            DrawLink(Arterial(true),3.65f,true);
            Vector3 left = new(Axis-5.7f,BridgeHeight+.13f,0), right = new(Axis+5.7f,BridgeHeight+.13f,0);
            foreach(int edge in new[] {-1,1})
            {
                Vector3 shift = Vector3.forward * edge * 1.81f;
                mesh.Strip(left+shift,right+shift,.19f,Tint(0xc6c5ae));
                mesh.Quad(left+shift,right+shift,right+shift-Vector3.up*.45f,left+shift-Vector3.up*.45f,Tint(0x717d76));
            }
            mesh.Apply();
        }

        void DrawLink(Vector3[] path,float width,bool centerline)
        {
            for(int i=1;i<path.Length;i++)
            {
                Vector3 a=path[i-1], b=path[i];
                mesh.Strip(a,b,width,Tint(0xd4cdb7));
                Vector3 lift=Vector3.up*.024f;
                mesh.Strip(a+lift,b+lift,width-.36f,Tint(0x536062));
                mesh.Disc(b,width*.5f,Tint(0xd4cdb7));
                mesh.Disc(b+lift,(width-.36f)*.5f,Tint(0x536062));
                if(centerline) mesh.Strip(a+lift*2,b+lift*2,.10f,Tint(0xe4cd8d));
            }
        }

        public static bool ClearsTree(Vector3 p) =>
            Mathf.Abs(p.x-Axis)<7.6f || (Mathf.Abs(p.x-Axis)<14 && Mathf.Abs(p.z)<31) ||
            (p.x>=Axis && p.x<=Gate.x*RoadNetwork.Spacing && Mathf.Abs(p.z)<3);
        public void Dispose() => mesh.Dispose();
    }
}
