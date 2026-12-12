using System.Collections.Generic;
using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class CivicDrawing
    {
        sealed class BusView { public Transform Body; public MapMesh Mesh; }
        readonly Transform root, lampsRoot;
        readonly Material material;
        readonly MapMesh crossings, overlay, pointer, stops, lamps,rotors,paths,signals,festival,waterPlume;
        int waterRevision=-1;
        BuildingLot festivalSite;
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
            planes=new MapMesh(root,"Airport departures",material,true);
            floodWorks=new MapMesh(root,"Storm drains and seawalls",material,true);
            waterPlume=new MapMesh(root,"Coastal discharge",material);
            festival=new MapMesh(root,"Festival decorations",material);
            crossings=new MapMesh(root,"Pedestrian crossings",material);
            signals=new MapMesh(root,"Intersection lights",material);
            paths=new MapMesh(root,"Pedestrian paths",material);
            rotors=new MapMesh(root,"Wind rotors",material);
            overlay=new MapMesh(root,"Planning overlays",material);
            pointer=new MapMesh(root,"Planning cursor",material);
            stops=new MapMesh(root,"Bus stop flags",material,true);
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
        public void Paths(CityWalkways network,FootRoutes feet)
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
            foreach (var entry in feet.Platforms.Values)
                paths.Strip(entry.A+Vector3.up*.13f,entry.B+Vector3.up*.13f,.67f,Tint(0xc8b799));
            paths.Apply();
        }
        public void CycleMap(RoadNetwork roads,CityWalkways walks)
        {
            overlay.Clear();
            foreach (var r in roads.Segments)
            {
                if (!r.Profile.Sidewalks) continue;
                overlay.Strip(RoadNetwork.World(r.Start,.27f),RoadNetwork.World(r.End,.27f),
                    r.Cycle?1.15f:.54f,Tint(r.Cycle?0x2eedac:0x9aa5aa));
            }
            foreach (var span in walks.Paths)
                overlay.Strip(span.A+Vector3.up*.29f,span.B+Vector3.up*.29f,.6f,Tint(0xf9c957));
            overlay.Apply();
        }
        public void StopPointer(Vector3? p)
        {
            pointer.Clear();
            if (p.HasValue) pointer.Disc(p.Value+Vector3.up*.26f,1f,Tint(0xffd37c));
            pointer.Apply();
        }
        public void Crosswalks(CitySignals network)
        {
            crossings.Clear();
            foreach (var j in network.Junctions)
            {
                for (int i=0;i<j.Arms.Length;i++)
                {
                    var arm=j.Arms[i];
                    float half=j.ArmWidths[i];
                    if (half<1) continue;
                    var side=Vector3.Cross(Vector3.up,arm);
                    Vector3 center=j.Center+arm*(j.Width+.68f);
                    center.y=.161f;
                    int bars=Mathf.FloorToInt((half-.18f)/.45f);
                    for (int k=-bars;k<=bars;k++)
                    {
                        var stripe=center+side*(k*.45f);
                        crossings.Strip(stripe-arm*.45f,stripe+arm*.45f,.23f,Tint(0xe1e3d7));
                    }
                    var hold=center+arm*.75f;
                    crossings.Strip(hold-side*.06f,hold-side*(half-.12f),.12f,Tint(0xf1f1e4));
                }
            }
            crossings.Apply();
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
                    var light=Palette(j.Green(-arm,network.Time)?0x95dc87:0xf37b59,.1f);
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
        public void Shore(WaterQuality water,bool force=false)
        {
            if (!force && waterRevision==water.Revision) return;
            waterRevision=water.Revision; waterPlume.Clear();
            if (water.Outlets.Count>0)
                for (int z=RoadNetwork.MinZ*4-10;z<RoadNetwork.MaxZ*4+40;z+=3)
                for (int off=0;off<21;off+=3)
                {
                    float amount=water.Sample(z+1.5f,off+1.5f); if (amount<2) continue;
                    float a=Waterfront.BankX(z)+.3f+off,b=Waterfront.BankX(z+3)+.3f+off;
                    var tint=Color.Lerp(Tint(0x77afb1),Tint(0x8b7757),Mathf.Clamp01(amount/70f));
                    waterPlume.Quad(new(a,.021f,z),new(b,.021f,z+3),new(b+3,.021f,z+3),new(a+3,.021f,z),tint);
                }
            waterPlume.Apply();
        }
        public void WaterMap(WaterQuality water,IReadOnlyList<BuildingLot> sites)
        {
            Shore(water); overlay.Clear();
            for (int z=RoadNetwork.MinZ*4;z<RoadNetwork.MaxZ*4;z+=4)
            {
                float level=water.Sample(z); var color=Tint(level>=45?0xc47354:level>=20?0xe2ad65:level>=8?0xb8bd7c:0x6caba6);
                var a=new Vector3(Waterfront.BankX(z)+3,.09f,z); var b=new Vector3(Waterfront.BankX(z+4)+3,.09f,z+4);
                overlay.Strip(a,b,3.2f,color);
                if (z%20==0)
                {
                    var p=a+Vector3.right*4; overlay.Triangle(p+Vector3.forward*1.5f,p-Vector3.forward+Vector3.left*.65f,p-Vector3.forward+Vector3.right*.65f,Tint(0xdbede2));
                }
            }
            foreach (var site in sites)
            {
                if (site.Use!=BuildTool.Water && !WaterQuality.Treats(site.Use) && site.WaterPollution<20) continue;
                var c=Tint(WaterQuality.Treats(site.Use)?0xc08577:site.WaterPollution>=20?0xdd9a68:0x71b3b4);
                overlay.Disc(site.Center+Vector3.up*.23f,Mathf.Max(1.8f,site.HalfWidth),c,12);
            }
            overlay.Apply();
        }
        public void RailMap(CityRail rail,FootRoutes feet)
        {
            overlay.Clear();
            foreach (var span in RegionalRail.MainLine) overlay.Strip(RoadNetwork.World(span.Start,.31f),RoadNetwork.World(span.End,.31f),.85f,Tint(0xe9ac63));
            overlay.Disc(RoadNetwork.World(RegionalRail.Gate,.32f),1.65f,Tint(0xffcf77));
            foreach (var span in rail.Tracks) overlay.Strip(RoadNetwork.World(span.Start,.31f),RoadNetwork.World(span.End,.31f),.64f,Tint(0xe9ac63));
            foreach (var cell in rail.Stations)
            {
                bool linked=feet.Platforms.TryGetValue(cell,out var walk);
                var c=Tint(linked?0x65b996:0xc98376);
                if (linked) overlay.Strip(walk.A+Vector3.up*.24f,walk.B+Vector3.up*.24f,.53f,c);
                overlay.Disc(RoadNetwork.World(cell,.29f),2f,c,16);
            }
            overlay.Apply();
        }
        public void Resources(NaturalResources resources,Cargo cargo)
        {
            overlay.Clear(); float step=RoadNetwork.Spacing;
            for (int x=RoadNetwork.MinX;x<RoadNetwork.MaxX;x++)
            for (int z=RoadNetwork.MinZ;z<RoadNetwork.MaxZ;z++)
            {
                var p=new Vector3((x+.5f)*step,.062f,(z+.5f)*step);
                if (p.x+step/2>Waterfront.BankX(p.z)) continue;
                int grade=NaturalResources.Grade(p,cargo); if (grade==0) continue;
                var color=Color.Lerp(Tint(0xc4c8a4),Tint(NaturalResources.Colors[(int)cargo]),.20f+.008f*grade);
                if (NaturalResources.Finite(cargo) && resources.Remaining(p,cargo)==0) color=Tint(0x706c63);
                Tile(overlay,p,step*.47f,color);
            }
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
                if (view!=PlanningView.PropertyMap && (!lot.Completed || !CityBudget.IsZone(lot.Use))) continue;
                var color=view==PlanningView.PropertyMap ? Tint(PropertyRegister.Color(lot)) : view==PlanningView.Happiness ? CityQuality.Shade(lot.Happiness) : Tint(lot.Level==1?0xdab87e:lot.Level==2?0x70af99:0x6b91c5);
                Outline(lot,color);
            }
            overlay.Apply();
        }
        void Outline(BuildingLot lot,Color color)
        {
            float w=lot.HalfWidth-.06f,d=lot.HalfDepth-.06f;
            var a=lot.Point(-w,-d,.26f); var b=lot.Point(w,-d,.26f); var c=lot.Point(w,d,.26f); var f=lot.Point(-w,d,.26f);
            overlay.Strip(a,b,.42f,color); overlay.Strip(b,c,.42f,color); overlay.Strip(c,f,.42f,color); overlay.Strip(f,a,.42f,color);
        }
        public void Measure(Vector3? start,Vector3? end)
        {
            overlay.Clear(); var tint=Tint(0xf6c77c);
            if (start.HasValue)
            {
                var a=start.Value+Vector3.up*.34f;
                overlay.Disc(a,.8f,tint,12);
                if (end.HasValue)
                {
                    var b=end.Value+Vector3.up*.34f; float length=Vector3.Distance(a,b);
                    if (length>.01f)
                    {
                        var direction=(b-a)/length; var side=Vector3.Cross(Vector3.up,direction);
                        overlay.Strip(a,b,.25f,tint);
                        for (int i=10;i<length;i+=10)
                        {
                            var p=a+direction*i; float size=i%50==0?.88f:.48f;
                            overlay.Strip(p-side*size,p+side*size,.18f,tint);
                        }
                    }
                    overlay.Disc(b,.8f,tint,12);
                }
            }
            overlay.Apply();
        }
        public void Plume(CityPollution forecast,bool full,CityLand land,IReadOnlyList<BuildingLot> sites)
        {
            overlay.Clear();
            for (int x=RoadNetwork.MinX;x<RoadNetwork.MaxX;x++)
            for (int z=RoadNetwork.MinZ;z<RoadNetwork.MaxZ;z++)
            {
                var p=CityDistricts.Center(new Vector2Int(x,z));
                if (!land.Owns(p) || p.x>Waterfront.BankX(p.z)) continue;
                int dose=forecast.At(p,full); if (dose<1) continue;
                Tile(overlay,p+Vector3.up*.07f,1.87f,CityPollution.ColorFor(dose));
            }
            foreach (var s in sites)
            {
                if (!CityTrade.IsIndustry(s.Use)) continue;
                var p=s.Center+Vector3.up*.36f; var axis=forecast.Weather.Downwind;
                if (axis!=Vector3.zero)
                {
                    var end=p+axis*5.5f; var side=Vector3.Cross(Vector3.up,axis);
                    overlay.Strip(p,end,.26f,Tint(0xfbf3ce));
                    overlay.Triangle(end+axis*.9f,end-axis*.7f+side*.8f,end-axis*.7f-side*.8f,Tint(0xfbf3ce));
                }
                Outline(s,Tint(0x875644));
            }
            overlay.Apply();
        }
        public void Coverage(ServiceCoverage survey)
        {
            overlay.Clear();
            foreach (var site in survey.Access) Outline(site.Key,Tint(site.Value?0x75c398:0xe08f72));
            foreach (var site in survey.Providers)
            {
                var color=Tint(site.Value?0x80c6ed:0xc3999e);
                Outline(site.Key,color); overlay.Disc(site.Key.Center+Vector3.up*.35f,site.Key.HalfWidth*1.27f,color,12);
            }
            overlay.Apply();
        }
        public void Festival(CityEvents events)
        {
            var site=events.Live?events.Venue:null; if (festivalSite==site) return;
            festivalSite=site; festival.Clear();
            if (site!=null) RecreationDrawing.Bunting(festival,site);
            festival.Apply();
        }
        public void CrewRoute(MunicipalFleet.Unit u)
        {
            overlay.Clear();
            if (u!=null)
            {
                var color=Tint(MunicipalFleet.Color(u.Home.Use));
                var from=u.Position; from.y=.28f;
                for (int i=u.Next;i<u.Path.Count && u.Phase!=CrewPhase.Working;i++)
                {
                    var to=u.Path[i].Point; to.y=.28f;
                    if ((to-from).sqrMagnitude>.001f) overlay.Strip(from,to,.5f,color);
                    from=to;
                }
                overlay.Disc(u.To.Center+Vector3.up*.22f,1.7f,color,12);
                overlay.Disc(u.Position+Vector3.up*.045f,1.65f,color,16);
            }
            overlay.Apply();
        }
        public void ResidentJourney(Resident person)
        {
            overlay.Clear();
            var from=person.Location; from.y=.29f;
            if (person.Target!=null) Outline(person.Target,Tint(0xf4c56f));
            for (int i=person.Next;i<person.Steps.Count;i++)
            {
                var step=person.Steps[i]; var to=step.Point; to.y=.29f;
                if ((from-to).sqrMagnitude>.002f) overlay.Strip(from,to,.28f,Tint(step.Mode==Motion.Driving?0x77c8d4:0xf1c980));
                from=to;
            }
            var ticket=person.Ticket;
            if (ticket!=null && ticket.Stage!=RideStage.Cancelled)
            {
                var stop=ticket.Arrival+Vector3.up*.3f;
                overlay.Disc(stop,1.15f,Tint(0xdfa956),12);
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
                    if (line.Metro)
                    {
                        void Canopy(float a,float b,float c,float d,float lo,float hi,int color)=>
                            WorkplaceDrawing.Box(stops,sign,a,b,c,d,lo,hi,Tint(color));
                        Canopy(-1.12f,1.12f,-.42f,.42f,.08f,.21f,0x344558);
                        for (int k=-1;k<=1;k+=2) Canopy(k-.06f,k+.06f,-.09f,.09f,.2f,1.82f,0x284457);
                        Canopy(-1.24f,1.24f,-.54f,.54f,1.76f,1.94f,line.Color);
                        Canopy(-.39f,.39f,-.39f,.39f,1.94f,1.99f,0xfdf2c7);
                        continue;
                    }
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
                if (line.Metro || vehicles.ContainsKey(line)) continue;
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
                    lamps.Disc(p+Vector3.up*1.97f,.24f,Palette(0xffe5a2,.1f),8);
                    lamps.Disc(p-side*.4f+Vector3.up*.166f,.56f,Palette(0x877b55,.1f),12);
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
            planes.Dispose(); crossings.Dispose(); floodWorks.Dispose(); signals.Dispose(); festival.Dispose(); waterPlume.Dispose(); paths.Dispose(); rotors.Dispose(); overlay.Dispose(); pointer.Dispose(); stops.Dispose(); lamps.Dispose();
            foreach (var v in vehicles.Values) v.Mesh.Dispose();
        }
    }
}
