using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal enum Perspective { Free,Orbit,Bus,Train,Harbor,Flight,Person }
    internal enum TourAction { None,Leave,Pause,Light,Hide,Free,Orbit,Bus,Train,Harbor,Flight,Person,Diary }

    public sealed partial class RoadSandbox
    {
        bool touring,tourHidden,looking;
        Perspective viewpoint;
        MapMesh horizon;
        Transform horizonRoot;
        Vector3 eye,lookAt,dragOrigin;
        float heading,elevation,radius,seatTurn;
        int rideIndex;
        string riderName;

        void BeginTour()
        {
            ChangePlan(PlanningView.Closed); ClearPreview(); SetTool(BuildTool.Road);
            map.ShowGrid(false);
            touring=true; photoMode=tourHidden=false; photoLighting=0;
            if (horizon==null)
            {
                horizonRoot=new GameObject("Sky").transform; horizonRoot.SetParent(transform,false);
                horizon=new MapMesh(horizonRoot,"Tour horizon",mapMaterial);
                var sky=Palette(0xffffff,.65f);
                for (int i=0;i<32;i++)
                {
                    var a=Quaternion.Euler(0,i*11.25f,0)*Vector3.forward*240;
                    var b=Quaternion.Euler(0,(i+1)*11.25f,0)*Vector3.forward*240;
                    horizon.Quad(a-Vector3.up*60,b-Vector3.up*60,b+Vector3.up*320,a+Vector3.up*320,sky);
                    horizon.Triangle(a+Vector3.up*320,b+Vector3.up*320,Vector3.up*320,sky);
                    horizon.Triangle(a-Vector3.up*60,b-Vector3.up*60,Vector3.down*60,sky);
                }
                horizon.Apply();
            }
            horizon.Visible=true; Shader.SetGlobalFloat("_FoundryTour",1);
            heading=mapCamera.Yaw;
            radius=Mathf.Clamp(mapCamera.Zoom*.94f,16,62);
            SetView(Perspective.Orbit);
        }
        void EndTour()
        {
            if (!touring) return;
            touring=false; looking=false; horizon.Visible=false;
            Shader.SetGlobalFloat("_FoundryTour",0);
            mapCamera.ReturnToMap(); map.ShowGrid(!world.Views.hideGrid);
        }
        void SetView(Perspective mode)
        {
            rideIndex=mode==viewpoint?rideIndex+1:0;
            viewpoint=mode; looking=false;
            if (mode==Perspective.Orbit)
            {
                lookAt=mapCamera.Focus+Vector3.up*1.5f;
                elevation=23;
            }
            if (mode==Perspective.Free) eye.y=Mathf.Clamp(eye.y,1.2f,80);
            if (mode>=Perspective.Bus) { elevation=8; seatTurn=0; }
            MoveTour(true);
        }
        int SurfaceCount()
        {
            int n=0; foreach (var line in buses.Lines) if (!line.Metro && line.Active) n++;
            return n;
        }
        int ShipCount()
        {
            var data=world.Harbor.Data;
            return (data.ferry.phase!=CityHarbor.Phase.Idle?1:0)+(data.freighter.phase!=CityHarbor.Phase.Idle?1:0)+(data.liner.phase!=CityHarbor.Phase.Idle?1:0);
        }
        void MoveTour(bool cut=false)
        {
            if (Input.GetKeyDown(KeyCode.F10)) tourHidden=!tourHidden;
            float dt=Mathf.Min(.06f,Time.unscaledDeltaTime);
            Vector3 mouse=Input.mousePosition;
            if (Input.GetMouseButtonDown(1)) { looking=true; dragOrigin=mouse; }
            if (!Input.GetMouseButton(1)) looking=false;
            float wheel=Input.mouseScrollDelta.y;
            float angle=Input.GetKey(KeyCode.LeftArrow)?-1:Input.GetKey(KeyCode.RightArrow)?1:0;
            if (viewpoint<=Perspective.Orbit)
            {
                if (looking) heading+=(mouse.x-dragOrigin.x)*.28f;
                heading+=angle*78*dt;
            }
            if (viewpoint>=Perspective.Bus)
            {
                seatTurn+=angle*85*dt;
                if (looking) seatTurn+=(mouse.x-dragOrigin.x)*.28f;
                if (Input.GetKeyDown(KeyCode.Home)) seatTurn=0;
            }
            if (looking) elevation-=(mouse.y-dragOrigin.y)*.24f;
            dragOrigin=mouse;
            if (Input.GetKey(KeyCode.UpArrow)) elevation-=55*dt;
            if (Input.GetKey(KeyCode.DownArrow)) elevation+=55*dt;
            elevation=Mathf.Clamp(elevation,viewpoint==Perspective.Orbit?7:-28,76);
            riderName="";
            if (viewpoint==Perspective.Orbit)
            {
                radius=Mathf.Clamp(radius-wheel*2,8,90);
                if (!looking && angle==0 && !cut) heading+=dt*5;
                eye=lookAt-Quaternion.Euler(elevation,heading,0)*Vector3.forward*radius;
            }
            else if (viewpoint==Perspective.Free)
            {
                int Axis(KeyCode plus,KeyCode minus)=>(Input.GetKey(plus)?1:0)-(Input.GetKey(minus)?1:0);
                var move=new Vector3(Axis(KeyCode.D,KeyCode.A),Axis(KeyCode.E,KeyCode.Q),Axis(KeyCode.W,KeyCode.S));
                float speed=Input.GetKey(KeyCode.LeftShift)?32:Mathf.Clamp(eye.y,6,16);
                eye+=Quaternion.Euler(0,heading,0)*move.normalized*(speed*dt)+Vector3.up*wheel*1.3f;
                eye.x=Mathf.Clamp(eye.x,-139,173); eye.z=Mathf.Clamp(eye.z,-218,218); eye.y=Mathf.Clamp(eye.y,1.18f,80);
            }
            else
            {
                Vector3 forward=Vector3.forward;
                if (viewpoint==Perspective.Person && hud.Reader!=null)
                {
                    var p=hud.Reader;
                    riderName=p.Name+"    /    "+p.Task;
                    var ticket=p.Ticket;
                    if (p.Mode==Motion.Inside || p.Mode==Motion.Waiting || (p.Mode==Motion.Riding && ticket?.Line?.Metro==true))
                    {
                        // Show the building, platform or underground location from above.
                        var focus=p.Mode==Motion.Inside?p.Site.Center:p.Location;
                        eye=focus+Vector3.up*2-Quaternion.Euler(48,heading+seatTurn,0)*Vector3.forward*23;
                        horizonRoot.position=eye;
                        mapCamera.Tour(eye,Quaternion.Euler(48,heading+seatTurn,0));
                        return;
                    }
                    bool car=p.Mode==Motion.Driving,ride=p.Mode==Motion.Riding && ticket!=null;
                    forward=car?p.CarFacing:p.Facing;
                    if (ride) forward=ticket.Line!=null?ticket.Line.Heading:ticket.Train!=null?ticket.Train.Direction:ticket.Ferry.Data.ferry.heading;
                    forward.y=0; forward=forward.sqrMagnitude<.01f?Vector3.forward:forward.normalized;
                    eye=p.Location+Vector3.up*(ride?2.55f:car?1.48f:1.34f)+forward*(ride?1.68f:car?.88f:.39f);
                }
                else if (viewpoint==Perspective.Bus && SurfaceCount()>0)
                {
                    int target=rideIndex%SurfaceCount();
                    foreach (var line in buses.Lines)
                    {
                        if (line.Metro || !line.Active || target-->0) continue;
                        eye=line.Position+Vector3.up*2.03f+line.Heading*1.54f;
                        forward=line.Heading; riderName=line.Name+"    /    "+line.Riders+" aboard";
                        break;
                    }
                }
                else if (viewpoint==Perspective.Flight && hud.AirportIndex<world.Aviation.Data.fields.Count)
                {
                    var field=world.Aviation.Data.fields[hud.AirportIndex];
                    if (!field.Flying) { SetView(Perspective.Orbit); return; }
                    eye=field.Position+Vector3.up*1.42f+Vector3.right*1.6f;
                    forward=Vector3.right; riderName=CityAviation.Names[(int)field.active]+"    /    "+field.Phase;
                }
                else if (viewpoint==Perspective.Train)
                {
                    int index=rideIndex%(zoning.Rail.Trains.Count+1);
                    if (index==0)
                    {
                        zoning.Rail.Region.Pose(0,out eye,out forward);
                        riderName="Regional train";
                    }
                    else
                    {
                        var train=zoning.Rail.Trains[index-1];
                        eye=train.Position; forward=train.Direction; riderName="Local train "+index;
                    }
                    eye+=Vector3.up*2.48f+forward*1.2f;
                }
                else if (viewpoint==Perspective.Harbor && ShipCount()>0)
                {
                    int target=rideIndex%ShipCount();
                    void Ride(CityHarbor.Vessel ship,string name,float h)
                    {
                        if (ship.phase==CityHarbor.Phase.Idle || target-->0) return;
                        eye=ship.position+Vector3.up*h+ship.heading*(ship==world.Harbor.Data.ferry?1.7f:3.8f); forward=ship.heading; riderName=name;
                    }
                    var data=world.Harbor.Data;
                    Ride(data.ferry,"Passenger ferry",2.4f);
                    Ride(data.freighter,"Cargo ship",3.2f);
                    Ride(data.liner,"Cruise ship",4.2f);
                }
                else { SetView(Perspective.Orbit); return; }
                float yaw=Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;
                heading=cut?yaw:Mathf.LerpAngle(heading,yaw,1-Mathf.Exp(-8*dt));
            }
            horizonRoot.position=eye;
            mapCamera.Tour(eye,Quaternion.Euler(elevation,heading+(viewpoint>=Perspective.Bus?seatTurn:0),0));
        }
        void DrawTour()
        {
            if (tourHidden) return;
            var action=hud.TourPanel(viewpoint,riderName,LightNames[photoLighting],SurfaceCount(),ShipCount());
            switch (action)
            {
                case TourAction.None: return;
                case TourAction.Leave: EndTour(); return;
                case TourAction.Pause: clock.TogglePause(); return;
                case TourAction.Hide: tourHidden=true; return;
                case TourAction.Diary:
                    EndTour(); HandlePlan(PlanningAction.Diary); return;
                case TourAction.Person:
                    var list=residents.People;
                    if (list.Count==0) return;
                    int index=0;
                    for (int j=0;j<list.Count;j++) if (list[j]==hud.Reader) index=j+1;
                    hud.Reader=list[index%list.Count];
                    for (int j=0;j<list.Count;j++)
                    {
                        var candidate=list[(j+index)%list.Count];
                        if (candidate.Traveling && candidate.Mode!=Motion.Waiting) { hud.Reader=candidate; break; }
                    }
                    SetView(Perspective.Person); return;
                case TourAction.Light: photoLighting=(photoLighting+1)%LightNames.Length; return;
                default: SetView((Perspective)((int)action-(int)TourAction.Free)); return;
            }
        }
    }
    internal sealed partial class RoadHud
    {
        public TourAction TourPanel(Perspective view,string ride,string light,int busCount,int shipCount)
        {
            Init();
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1));
            var h=new Rect(20,20,398,55);
            Box(h,Ink);
            Caption(new Rect(h.x+13,h.y+5,365,23),ride!=""?ride:Operations.Views.Name,nav);
            Caption(new Rect(h.x+13,h.y+27,365,23),Operations.Clock.TimeLabel+"    /    "+(Operations.Clock.Paused?"Paused":"Playing "+Operations.Clock.Speed+"×")+"    /    F12   Save photo",small);
            var b=new Rect((W-952)*.5f,H-94,952,76);
            Box(b,Ink);
            var action=TourAction.None;
            float x=b.x+9;
            void Button(float width,string label,TourAction result,bool active=false)
            {
                if (ToolButton(new Rect(x,b.y+9,width,32),label,active)) action=result;
                x+=width+5;
            }
            if (Operations.People.People.Count>0)
            {
                if (ToolButton(new Rect(W-316,20,155,37),view==Perspective.Person?"Next resident":"Join a resident",view==Perspective.Person)) action=TourAction.Person;
                if (ToolButton(new Rect(W-155,20,135,37),"Travel diary",false)) action=TourAction.Diary;
            }
            Button(94,"Drone",TourAction.Free,view==Perspective.Free);
            Button(91,"Orbit",TourAction.Orbit,view==Perspective.Orbit);
            if (busCount>0) Button(91,view==Perspective.Bus && busCount>1?"Next bus":"Bus",TourAction.Bus,view==Perspective.Bus);
            Button(108,view==Perspective.Train && Operations.Zoning.Rail.Trains.Count>0?"Next train":"Train",TourAction.Train,view==Perspective.Train);
            if (shipCount>0) Button(92,view==Perspective.Harbor && shipCount>1?"Next ship":"Ship",TourAction.Harbor,view==Perspective.Harbor);
            x=b.x+514;
            Button(102,light,TourAction.Light);
            Button(94,Operations.Clock.Paused?"Play":"Pause",TourAction.Pause);
            Button(111,"Hide   F10",TourAction.Hide);
            Button(107,"Exit   F6",TourAction.Leave);
            string help=view==Perspective.Free?"WASD   Fly     /     Q & E   Height     /     Shift   Faster     /     Right drag   Look":
                view==Perspective.Orbit?"Right drag   Orbit     /     Wheel   Distance     /     Arrow keys   Turn and tilt":
                "Right drag   Look     /     Home   Face forward     /     Space   Play or pause     /     Click a mode to switch rides";
            Caption(new Rect(b.x+14,b.y+44,925,26),help,footer);
            DrawExpanded(); GUI.matrix=old; return action;
        }
    }
}
