using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class RailDrawing
    {
        readonly MapMesh network, vehicles, pointer;
        public RailDrawing(Transform parent, Material material)
        {
            network = new MapMesh(parent,"Railway and platforms",material,true);
            vehicles = new MapMesh(parent,"Passenger shuttles",material,true);
            pointer = new MapMesh(parent,"Rail placement cursor",material);
        }

        public void Rebuild(CityRail rail)
        {
            network.Clear();
            void DrawTrack(Road track)
            {
                Vector3 a = RoadNetwork.World(track.Start,.19f), b = RoadNetwork.World(track.End,.19f);
                Vector3 along = (b-a).normalized, side = Vector3.Cross(Vector3.up,along);
                network.Strip(a,b,2.05f,Tint(0x7f8077));
                for (float d=.38f; d<track.Length; d+=.76f)
                {
                    Vector3 mid = a + along*d + Vector3.up*.018f;
                    network.Strip(mid-side*.85f,mid+side*.85f,.22f,Tint(0x685647));
                }
                for (int i=-1; i<=1; i+=2)
                {
                    Vector3 offset = side*(i*.52f) + Vector3.up*.045f;
                    network.Strip(a+offset,b+offset,.13f,Tint(0xd4d6c7));
                }
            }
            foreach (var track in RegionalRail.MainLine) DrawTrack(track);
            foreach (var track in rail.Tracks) DrawTrack(track);
            var gate=RoadNetwork.World(RegionalRail.Gate,.28f);
            for (int side=-1;side<=1;side+=2)
            {
                var tip=gate+Vector3.right*1.3f+Vector3.forward*side*1.65f;
                network.Strip(tip-Vector3.right*1.6f+Vector3.forward*.55f,tip,.36f,Tint(0xffcc64));
                network.Strip(tip-Vector3.right*1.6f-Vector3.forward*.55f,tip,.36f,Tint(0xffcc64));
            }
            foreach (var station in rail.Stations)
            {
                var lot = new BuildingLot(RoadNetwork.World(station),Vector3.right,Vector3.forward,1.6f,halfDepth:1.6f);
                // Corner pillars keep either direction of travel clear through the station.
                foreach (int x in new[]{-1,1})
                    foreach (int z in new[]{-1,1})
                        WorkplaceDrawing.Box(network,lot,x*1.29f-.13f,x*1.29f+.13f,z*2.52f-.22f,z*2.52f+.22f,.2f,1.97f,Tint(0xceaf78));
                WorkplaceDrawing.Box(network,lot,-1.56f,1.56f,-3.05f,3.05f,1.97f,2.19f,Tint(0x348185));
                WorkplaceDrawing.Box(network,lot,-1.57f,1.57f,-3.09f,-2.94f,1.85f,2.05f,Tint(0xffdb83));
            }
            network.Apply();
            DrawTrains(rail);
        }

        public void DrawTrains(CityRail rail)
        {
            vehicles.Clear();
            foreach (var train in rail.Trains)
            {
                var car = new BuildingLot(train.Position,train.Direction,Vector3.Cross(Vector3.up,train.Direction),1.54f,halfDepth:.62f);
                WorkplaceDrawing.Box(vehicles,car,-1.52f,1.52f,-3.1f,3.1f,.29f,.56f,Tint(0x394749));
                WorkplaceDrawing.Box(vehicles,car,-1.54f,1.54f,-3.12f,3.12f,.56f,1.28f,Tint(0xd47848));
                var shipment=rail.Freight?.Aboard(train);
                if (shipment!=null)
                {
                    var wagon=new BuildingLot(train.TrailingPosition(3.35f),train.TrailingDirection(3.35f),Vector3.Cross(Vector3.up,train.TrailingDirection(3.35f)),1.45f,halfDepth:.61f);
                    WorkplaceDrawing.Box(vehicles,wagon,-1.43f,1.43f,-3.05f,3.05f,.30f,.58f,Tint(0x465253));
                    WorkplaceDrawing.Box(vehicles,wagon,-1.31f,1.31f,-2.77f,2.77f,.58f,1.34f,Tint(Warehousing.Colors[(int)shipment.Type]));
                    for (int r=0;r<6;r++) WorkplaceDrawing.Box(vehicles,wagon,-1.2f+r*.46f,-1.17f+r*.46f,-2.8f,2.8f,.60f,1.37f,Tint(0xe0ceb0));
                }
                for (int i=0; i<4; i++)
                    WorkplaceDrawing.Box(vehicles,car,-1.35f+i*.70f,-.88f+i*.70f,-3.15f,3.15f,.82f,1.19f,Tint(0x38596a));
                WorkplaceDrawing.Box(vehicles,car,-1.45f,1.45f,-3.06f,3.06f,1.28f,1.4f,Tint(0xffe3a2));
            }
            DrawRegional(rail.Region);
            DrawGates(rail.Crossings);
            vehicles.Apply();
        }

        void DrawRegional(RegionalRail service)
        {
            for (int i=0;i<3;i++)
            {
                service.Pose(i*3.6f,out var center,out var heading);
                var car=new BuildingLot(center,heading,Vector3.Cross(Vector3.up,heading),1.6f,halfDepth:.68f);
                WorkplaceDrawing.Box(vehicles,car,-1.58f,1.58f,-3.1f,3.1f,.28f,.54f,Tint(0x33454a));
                WorkplaceDrawing.Box(vehicles,car,-1.52f,1.52f,-3.0f,3.0f,.54f,1.38f,Tint(i==2?0xb56945:0x287a80));
                if (i==2)
                {
                    for (int rib=0;rib<5;rib++)
                        WorkplaceDrawing.Box(vehicles,car,-1.37f+rib*.62f,-1.32f+rib*.62f,-3.04f,3.04f,.55f,1.42f,Tint(0xe7bb85));
                }
                else
                {
                    for (int window=0;window<4;window++)
                        WorkplaceDrawing.Box(vehicles,car,-1.36f+window*.72f,-.84f+window*.72f,-3.04f,3.04f,.82f,1.22f,Tint(0xb4d7d9));
                    WorkplaceDrawing.Box(vehicles,car,-1.46f,1.46f,-3f,3f,1.38f,1.5f,Tint(0xf2d78d));
                }
            }
            if (service.Feet==null) return;
            foreach (var platform in service.AllPlatforms)
            {
                if (!service.Feet.Platforms.TryGetValue(platform.cell,out var walk)) continue;
                float progress=Mathf.Clamp01(Mathf.Min(18-platform.visitTime,platform.visitTime)/5f);
                for (int i=0;i<platform.visitors;i++)
                {
                    var center=(platform.tour?.Position??Vector3.Lerp(walk.B,walk.A,progress))+new Vector3((i%3-1)*.44f,0,(i/3-.5f)*.43f);
                    var foot=center+Vector3.up*.13f;
                    Beam(foot,foot+Vector3.up*.26f,Vector3.forward,.115f,Tint(0x364b55));
                    Beam(foot+Vector3.up*.26f,foot+Vector3.up*.65f,Vector3.forward,.15f,Tint(i%2==0?0xcb7850:0x397681));
                    Beam(foot+Vector3.up*.65f,foot+Vector3.up*.84f,Vector3.forward,.105f,Tint(i%3==0?0xb68165:0xdbad86));
                }
            }
        }

        public void Preview(Vector2Int? start, Vector2Int? end, bool valid)
        {
            pointer.Clear();
            if (end.HasValue)
            {
                var color = Tint(valid ? 0x398c72 : 0xc5664b);
                var b = RoadNetwork.World(end.Value,.3f);
                pointer.Disc(b,1.25f,color);
                if (start.HasValue) pointer.Strip(RoadNetwork.World(start.Value,.3f),b,1.4f,color);
            }
            pointer.Apply();
        }

        public void Dispose() { network.Dispose(); vehicles.Dispose(); pointer.Dispose(); }
    }
}
