using System.Collections.Generic;
using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed class CivicDrawing
    {
        sealed class BusView { public Transform Body; public MapMesh Mesh; }
        readonly Transform root, lampsRoot;
        readonly Material material;
        readonly MapMesh overlay, pointer, stops, lamps,rotors,paths,signals;
        readonly List<BuildingLot> turbines=new();
        public void Turbines(IReadOnlyList<BuildingLot> lots,float time)
        {
            turbines.Clear();
            foreach (var lot in lots) if (lot.Completed && lot.Use==BuildTool.WindTurbine) turbines.Add(lot);
            Spin(time,true);
        }
        public void Spin(float time,bool force=false)
        {
            if (!force && turbines.Count==0) return;
            rotors.Clear(); foreach (var lot in turbines) Renewables.Rotor(rotors,lot,time); rotors.Apply();
        }
        readonly Dictionary<CityBuses.Line,BusView> vehicles=new();
        static readonly BuildingLot Local=new(Vector3.zero,Vector3.right,Vector3.forward,1,halfDepth:3.2f);
        public CivicDrawing(Transform root,Material material)
        {
            this.root=root; this.material=material;
            signals=new MapMesh(root,"Intersection lights",material);
            paths=new MapMesh(root,"Pedestrian paths",material);
            rotors=new MapMesh(root,"Wind rotors",material);
            overlay=new MapMesh(root,"Planning overlays",material);
            pointer=new MapMesh(root,"Planning cursor",material);
            stops=new MapMesh(root,"Bus stop flags",material);
            lampsRoot=new GameObject("Evening street lights").transform; lampsRoot.SetParent(root,false);
            lamps=new MapMesh(lampsRoot,"Street lamps",material); lampsRoot.gameObject.SetActive(false);
        }
        static void Tile(MapMesh mesh,Vector3 c,float half,Color color)
        {
            var x=Vector3.right*half; var z=Vector3.forward*half;
            mesh.Quad(c-x-z,c-x+z,c+x+z,c+x-z,color);
        }
        public void Districts(CityDistricts districts)
        {
            overlay.Clear();
            foreach (var p in districts.Cells)
                Tile(overlay,CityDistricts.Center(p.Key)+Vector3.up*.061f,1.86f,Tint(CityDistricts.Colors[p.Value]));
            overlay.Apply();
        }
        public void Brush(Vector3? point,int radius,Color color,CityLand land)
        {
            pointer.Clear();
            if (point.HasValue)
            {
                var cell=CityDistricts.Cell(point.Value);
                for (int x=-radius;x<=radius;x++)
                for (int z=-radius;z<=radius;z++)
                {
                    if (x*x+z*z>radius*radius) continue;
                    var p=CityDistricts.Center(cell+new Vector2Int(x,z));
                    if (land.Owns(p) && p.x<=Waterfront.BankX(p.z)) Tile(pointer,p+Vector3.up*.29f,1.7f,color);
                }
            }
            pointer.Apply();
        }
        public void Paths(CityWalkways network)
        {
            paths.Clear();
            foreach (var path in network.Paths)
            {
                var up=Vector3.up*.12f;
                paths.Strip(path.A+up,path.B+up,.98f,Tint(0x8a816d));
                up.y+=.012f;
                paths.Strip(path.A+up,path.B+up,.79f,Tint(0xd4c39b));
                paths.Disc(path.A+up,.39f,Tint(0xd4c39b),10); paths.Disc(path.B+up,.39f,Tint(0xd4c39b),10);
            }
            paths.Apply();
        }
        public void StopPointer(Vector3? p)
        {
            pointer.Clear();
            if (p.HasValue) pointer.Disc(p.Value+Vector3.up*.26f,1f,Tint(0xffd37c));
            pointer.Apply();
        }
        public void Signals(CitySignals network)
        {
            signals.Clear();
            foreach (var j in network.Junctions)
            {
                if (!j.Enabled) continue;
                foreach (var arm in j.Arms)
                {
                    var side=Vector3.Cross(Vector3.up,-arm); var p=j.Center+arm*(j.Width+1)+side*(j.Width+.17f);
                    var post=new BuildingLot(p,side,arm,.25f,halfDepth:3.2f);
                    WorkplaceDrawing.Box(signals,post,-.06f,.06f,-.06f,.06f,.12f,1.84f,Tint(0x64716b));
                    WorkplaceDrawing.Box(signals,post,-.23f,.23f,-.18f,.18f,1.55f,2.17f,Tint(0x414d4c));
                    var light=Tint(j.Green(-arm,network.Time)?0x95dc87:0xf37b59);
                    WorkplaceDrawing.Box(signals,post,-.15f,.15f,.17f,.21f,1.73f,2.03f,light);
                    signals.Disc(p+Vector3.up*2.20f,.18f,light,8);
                }
            }
            signals.Apply();
        }
        public void Traffic(RoadNetwork roads,TrafficSurvey traffic,CitySignals network)
        {
            overlay.Clear();
            for (int i=0;i<roads.Segments.Count;i++)
            {
                var r=roads.Segments[i];
                overlay.Strip(RoadNetwork.World(r.Start,.21f),RoadNetwork.World(r.End,.21f),r.Profile.Pavement*.8f,TrafficSurvey.ColorFor(traffic[i]));
            }
            foreach (var j in network.Junctions)
            {
                overlay.Disc(j.Center+Vector3.up*.18f,1.23f,Tint(0x334643));
                overlay.Disc(j.Center+Vector3.up*.19f,.91f,Tint(j.Enabled?0x87cadd:0xf0dac0));
            }
            overlay.Apply();
        }
        public void Lines(CityBuses buses,IReadOnlyList<Vector3> draft,CityBuses.Line selection=null)
        {
            overlay.Clear();
            foreach (var line in buses.Lines)
            {
                var color=Tint(line.Active && (selection==null || selection==line) ? line.Color : 0x8b8985);
                if (line.Connected)
                    for (int i=0;i<line.Legs.Count;i++)
                    {
                        var a=line.Stops[i]+Vector3.up*.25f;
                        foreach (var step in line.Legs[i])
                        {
                            var b=step.Point; b.y=.25f;
                            overlay.Strip(a,b,.48f,color); a=b;
                        }
                    }
                foreach (var stop in line.Stops) overlay.Disc(stop+Vector3.up*.29f,.84f,color);
            }
            foreach (var p in draft) overlay.Disc(p+Vector3.up*.30f,1f,Tint(0xf7c664));
            overlay.Apply();
        }
        public void Quality(PlanningView view,CityQuality quality,CityLand land,IReadOnlyList<BuildingLot> lots)
        {
            overlay.Clear();
            if (view==PlanningView.Noise)
            {
                for (int x=RoadNetwork.MinX;x<RoadNetwork.MaxX;x++)
                for (int z=RoadNetwork.MinZ;z<RoadNetwork.MaxZ;z++)
                {
                    var center=CityDistricts.Center(new Vector2Int(x,z));
                    if (!land.Owns(center) || center.x>Waterfront.BankX(center.z)) continue;
                    int noise=quality.NoiseAt(center); if (noise<2) continue;
                    var color=noise>=55 ? Tint(0xbc624c) : noise>=25 ? Tint(0xdfae63) : Tint(0x8db68a);
                    Tile(overlay,center+Vector3.up*.062f,1.92f,color);
                }
            }
            else foreach (var lot in lots)
            {
                if (!lot.Completed || !CityBudget.IsZone(lot.Use)) continue;
                var color=view==PlanningView.Happiness ? CityQuality.Shade(lot.Happiness) : Tint(lot.Level==1?0xdab87e:lot.Level==2?0x70af99:0x6b91c5);
                float w=lot.HalfWidth-.06f,d=lot.HalfDepth-.06f;
                var a=lot.Point(-w,-d,.26f); var b=lot.Point(w,-d,.26f); var c=lot.Point(w,d,.26f); var f=lot.Point(-w,d,.26f);
                overlay.Strip(a,b,.42f,color); overlay.Strip(b,c,.42f,color); overlay.Strip(c,f,.42f,color); overlay.Strip(f,a,.42f,color);
            }
            overlay.Apply();
        }
        public void Clear()
        {
            pointer.Clear(); pointer.Apply(); overlay.Clear(); overlay.Apply();
        }
        public void RebuildStops(CityBuses buses,RoadNetwork roads)
        {
            stops.Clear();
            foreach (var line in buses.Lines)
                foreach (var point in line.Stops)
                {
                    int i=roads.PickSegment(point); if (i<0) continue;
                    var r=roads.Segments[i];
                    var along=(RoadNetwork.World(r.End)-RoadNetwork.World(r.Start)).normalized;
                    var side=Vector3.Cross(Vector3.up,along);
                    var p=point+side*(r.Profile.Pavement/2+.20f);
                    var sign=new BuildingLot(p,along,side,.3f,halfDepth:3.2f);
                    WorkplaceDrawing.Box(stops,sign,-.07f,.07f,-.07f,.07f,.1f,1.95f,Tint(0x586565));
                    WorkplaceDrawing.Box(stops,sign,-.32f,.32f,-.09f,.09f,1.53f,2.02f,Tint(line.Color));
                }
            stops.Apply();
            var removed=new List<CityBuses.Line>();
            foreach (var pair in vehicles)
                if (!buses.Contains(pair.Key)) removed.Add(pair.Key);
            foreach (var line in removed)
            {
                var v=vehicles[line]; v.Mesh.Dispose(); Object.Destroy(v.Body.gameObject); vehicles.Remove(line);
            }
            foreach (var line in buses.Lines)
            {
                if (vehicles.ContainsKey(line)) continue;
                var t=new GameObject(line.Name+" bus").transform; t.SetParent(root,false);
                var mesh=new MapMesh(t,"Transit bus",material);
                void Box(float l,float r,float f,float b,float low,float h,int c)=>
                    WorkplaceDrawing.Box(mesh,Local,l,r,f,b,low,h,Tint(c));
                Box(-.53f,.53f,-1.65f,1.65f,.15f,.45f,0x394a49);
                Box(-.57f,.57f,-1.7f,1.7f,.40f,1.28f,line.Color);
                Box(-.58f,.58f,-1.5f,1.54f,.82f,1.22f,0x395969);
                for (int j=0;j<5;j++) Box(-.59f,.59f,-1.4f+j*.62f,-1.31f+j*.62f,.80f,1.25f,line.Color);
                Box(-.54f,.54f,-1.62f,1.64f,1.28f,1.37f,0xe9e4c9);
                Box(-.4f,.4f,1.67f,1.71f,.77f,1.21f,0x355263);
                mesh.Apply(); vehicles[line]=new BusView { Body=t,Mesh=mesh };
            }
            Pose();
        }
        public void Pose()
        {
            foreach (var pair in vehicles)
            {
                var line=pair.Key; var obj=pair.Value.Body;
                if (obj.gameObject.activeSelf!=line.Active) obj.gameObject.SetActive(line.Active);
                if (line.Active) obj.SetPositionAndRotation(line.Position,Quaternion.LookRotation(line.Heading));
            }
        }
        public void StreetLights(RoadNetwork roads)
        {
            lamps.Clear();
            foreach (var r in roads.Segments)
            {
                if (!r.Profile.Sidewalks) continue;
                var a=RoadNetwork.World(r.Start); var dir=(RoadNetwork.World(r.End)-a).normalized;
                var side=Vector3.Cross(Vector3.up,dir);
                for (float d=4;d<r.Length;d+=12)
                {
                    var p=a+dir*d+side*(r.Profile.Pavement/2+.35f);
                    var post=new BuildingLot(p,dir,side,.12f,halfDepth:3.2f);
                    WorkplaceDrawing.Box(lamps,post,-.055f,.055f,-.055f,.055f,.13f,1.92f,Tint(0x728478));
                    lamps.Disc(p+Vector3.up*1.97f,.24f,Tint(0xffe5a2),8);
                    lamps.Disc(p-side*.4f+Vector3.up*.166f,.56f,Tint(0xb5a273),12);
                }
            }
            lamps.Apply();
        }
        public void Night(bool lit)
        {
            if (lampsRoot.gameObject.activeSelf!=lit) lampsRoot.gameObject.SetActive(lit);
        }
        public void Dispose()
        {
            signals.Dispose(); paths.Dispose(); rotors.Dispose(); overlay.Dispose(); pointer.Dispose(); stops.Dispose(); lamps.Dispose();
            foreach (var v in vehicles.Values) v.Mesh.Dispose();
        }
    }
}
