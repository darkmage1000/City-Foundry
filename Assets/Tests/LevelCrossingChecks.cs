#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class LevelCrossingChecks
    {
        static void Check(bool value,string why) { if (!value) throw new Exception(why); }
        [MenuItem("City Foundry/Tests/Check road and rail interlocking")]
        public static void Run()
        {
            var world=new CitySave.World(); var rail=world.Zoning.Rail; var system=rail.Crossings;
            var lanes=new LaneTraffic {Crossings=system};
            system.Rebuild(world.Roads,rail);
            var g=system.Gates.Single();
            Check(!g.Closed && g.center.x>Interstate.Axis,"Only the level outside approach has gates");
            rail.Advance(34.8f);
            void Tick() { system.Update(rail,lanes,.05f); rail.Advance(.05f,true); }
            Tick();
            Check(g.Closed && g.arm==0,"Warning lights precede barrier movement");
            var stop=g.center-g.road*g.stop+g.Side*.7f;
            Check(lanes.Limit(stop,g.road,12)<.001f && lanes.Limit(g.center+g.road*g.stop,-g.road,12)<.001f,"Both approaches must stop");
            Check(lanes.CrossingStep(stop-g.road*.7f,g.road,3)<.71f,"A fast vehicle cannot overshoot the barrier");
            Check(lanes.Limit(g.center,g.road,8)==8 && lanes.Limit(stop+g.Side*6,g.road,8)==8,"Committed cars clear and nearby parallel streets stay open");
            var sidewalk=stop+g.Side*.9f;
            var venue=new BuildingLot(sidewalk+g.road*14,Vector3.right,Vector3.forward,1);
            var walkers=new SightseeingTrip(venue,new System.Collections.Generic.List<Vector3>{sidewalk-g.road*3,sidewalk+g.road*14});
            int receipts=0; walkers.Advance(6,6,world.Budget,ref receipts,system);
            Check(Vector3.Distance(walkers.Position,sidewalk)<.05f,"Visitors stop at the sidewalk barrier");
            lanes.AddWalker(g.center+g.Side*1.8f);
            system.Update(rail,lanes,.05f); Check(g.busy,"A pedestrian already crossing keeps the train signal at danger");
            lanes.Clear(); lanes.Add(g.center,g.road);
            for (int i=0;i<140;i++) Tick();
            rail.Region.Pose(0,out var held,out _);
            Check(g.arm==1 && system.Holding(rail.Region) && held.z<g.center.z-2,"Train waits outside an occupied crossing");
            for (int i=0;i<10;i++) Tick();
            rail.Region.Pose(0,out var still,out _);
            Check(held==still,"Stopped train holds its position");
            var save=JsonUtility.FromJson<CitySave>(JsonUtility.ToJson(world.Capture(default,30))).Restore();
            Check(save.Zoning.Rail.Crossings.Gates.Single().arm==1,"Barrier pose survives loading mid-crossing");
            lanes.Clear(); bool noseClear=false;
            for (int i=0;i<160;i++)
            {
                Tick(); rail.Region.Pose(0,out var head,out _); rail.Region.Pose(7.2f,out var tail,out _);
                if (head.z>g.center.z+3 && tail.z<g.center.z+1) { noseClear=true; Check(g.Closed,"The last wagon still owns the crossing"); }
            }
            Check(noseClear && !g.Closed && g.arm==0 && lanes.Limit(stop,g.road,8)==8,"Traffic reopens after the entire train clears");
            lanes.Add(g.center+g.road*g.stop+g.Side*.7f,g.road,0);
            Check(lanes.CrossingStep(stop,g.road,1)==0,"Stopped traffic beyond an open crossing keeps the rails clear");
            lanes.Clear(); Check(lanes.CrossingStep(stop,g.road,1)==1,"Enter the crossing once downstream traffic moves");
            var z=world.Zoning; var road=world.Roads;
            road.Place(new(-8,-4),new(0,4)); var a=new Vector2Int(-9,0); var b=new Vector2Int(2,0);
            Check(rail.PlaceTrack(a,b,road,z.Marked) && rail.PlaceStation(a,road,z.Marked) && rail.PlaceStation(b,road,z.Marked),"Skew crossing on a local shuttle line");
            system.Rebuild(road,rail); var diagonal=system.Gates.Single(v=>v!=g);
            Check((diagonal.center-RoadNetwork.World(new(-4,0))).sqrMagnitude<.001f,"Use the physical intersection of diagonal road and track");
            bool closed=false,opened=false;
            for (int i=0;i<360;i++)
            {
                Tick();
                closed|=diagonal.arm>.95f;
                if (closed && !diagonal.Closed) opened=true;
            }
            Check(closed && opened,"Local trains also close and release gates");
            rail.Undo(BuildTool.RailStation); rail.Undo(BuildTool.RailStation); rail.Undo(BuildTool.Track); system.Rebuild(road,rail);
            Check(system.Gates.Count==1 && system.Gates[0]==g,"Removing track removes its crossing while preserving the outside junction");
            var parallel=new CitySave.World(); var pz=parallel.Zoning; var pr=parallel.Roads; var tracks=pz.Rail;
            pr.Place(new(-8,-4),new(-8,6));
            Check(tracks.PlaceTrack(new(-11,0),new(-3,0),pr,pz.Marked) && tracks.PlaceTrack(new(-11,1),new(-3,1),pr,pz.Marked),"Two parallel tracks cross one road");
            tracks.Crossings.Rebuild(pr,tracks);
            var shared=tracks.Crossings.Gates.Single(v=>v.tracks==2);
            Check(Vector3.Distance(shared.center,new Vector3(-32,0,2))<.01f && shared.stop>5,"Neighboring tracks share outer stop lines");
            var demo=ExampleTown.Crossing(); var local=demo.Zoning.Rail; var gates=local.Crossings;
            gates.Rebuild(demo.Roads,local);
            var market=gates.Gates.Single(v=>v.center.x>RegionalRail.Gate.x*RoadNetwork.Spacing);
            var traffic=new LaneTraffic {Crossings=gates}; var bus=demo.Buses.Lines.Single(l=>l.Name=="Crossing shuttle");
            bool queued=false,crossed=false; float side=0;
            for (int tick=0;tick<4200 && !crossed;tick++)
            {
                traffic.Clear(); demo.Buses.AddTraffic(traffic);
                gates.Update(local,traffic,.05f); local.Advance(.05f,true); demo.Buses.Step(.05f,traffic);
                float at=Vector3.Dot(bus.Position-market.center,market.road);
                if (!queued && market.arm>.98f && market.waiting>0 && market.Approach(bus.Position,bus.Heading)<.65f && bus.Speed<.3f)
                { queued=true; side=Mathf.Sign(at); }
                if (queued && at*side< -market.stop) crossed=true;
                if (Vector3.Distance(local.Trains[0].Position,market.center)<1)
                    Check(!market.Inside(bus.Position),"The bus and local train never occupy the same crossing");
            }
            Check(queued && crossed && market.queuedSeconds>0 && market.closures>0,"The actual scheduled bus queues at the barrier, then drives through");
            demo.Statistics.Record(1,demo.Budget,demo.People,demo.Buses,new TrafficSurvey(),demo);
            var report=demo.Statistics.Months[0].railway;
            Check(report.queueSeconds>0 && report.visitorsIn==local.Region.Arrived,"Railway history records the month of crossing waits and riders");
            var resumed=JsonUtility.FromJson<CitySave>(JsonUtility.ToJson(demo.Capture(default,30))).Restore();
            resumed.Statistics.Record(2,resumed.Budget,resumed.People,resumed.Buses,new TrafficSurvey(),resumed);
            Check(resumed.Statistics.Months[1].railway.queueSeconds==0 && resumed.Statistics.Months[1].railway.visitorsIn==0,"Saved railway history never double-counts an earlier month");
            Debug.Log("LEVEL CROSSINGS VERIFIED: warning and arm sequence, both approaches, train interlock, rear clearance, diagonal local line and save restore");
        }
    }
}
#endif