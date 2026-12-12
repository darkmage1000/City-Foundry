using UnityEngine;

namespace CityFoundry
{
    [System.Serializable]
    internal struct TripNote
    {
        public float seconds,waiting;
        public string mode,arrival;
        public Errand purpose;
        public void Start(Resident p)
        {
            var t=p.Ticket;
            purpose=p.Purpose;
            mode=t!=null?t.Ferry!=null?"Ferry":t.Train!=null?"Rail":t.Line.Metro?"Metro":"Bus":
                p.CarSite==null?"Car":p.Mode==Motion.Cycling?"Bike":"Walk";
        }
        public void Wait(float time) { seconds+=time; waiting+=time; }
        public string Title=>purpose switch {Errand.Work=>"Work",Errand.Home=>"Home",Errand.Shop=>"Shop",Errand.Park=>"Leisure",_=>"Stroll"};
    }

    internal sealed partial class RoadHud
    {
        public Resident Reader;
        string readerSearch="";
        public void DiaryFor(Resident person)
        {
            readerSearch="";
            Reader=person;
            ChooseReader(0);
        }
        public void ChooseReader(int direction)
        {
            var list=Operations.People.People;
            bool Matches(Resident p)=>readerSearch.Length==0 ||
                p.Name.IndexOf(readerSearch,System.StringComparison.OrdinalIgnoreCase)>=0 ||
                p.Occupation.IndexOf(readerSearch,System.StringComparison.OrdinalIgnoreCase)>=0 ||
                p.Address.IndexOf(readerSearch,System.StringComparison.OrdinalIgnoreCase)>=0;
            int start=-1;
            for (int j=0;j<list.Count;j++) if (list[j]==Reader) { start=j; break; }
            if (direction==0 && start>=0 && Matches(Reader)) return;
            if (direction==0) direction=1;
            for (int i=1;i<=list.Count;i++)
            {
                var p=list[(2*list.Count+start+i*direction)%list.Count];
                if (Matches(p)) { Reader=p; return; }
            }
            Reader=null;
        }
        PlanningAction DrawDiary(float x,float y)
        {
            float left=x+21;
            Caption(new Rect(left,y+95,100,33),"Find person",darkSmall);
            readerSearch=InputField(new Rect(x+120,y+95,337,33),readerSearch,38);
            if (ToolButton(new Rect(x+463,y+95,74,33),"Clear",false)) readerSearch="";
            ChooseReader(0);
            if (ToolButton(new Rect(x+552,y+95,123,33),"Previous",false)) ChooseReader(-1);
            if (ToolButton(new Rect(x+681,y+95,123,33),"Next",false)) ChooseReader(1);
            var p=Reader;
            if (p==null)
            {
                Caption(new Rect(left,y+153,765,38),Operations.People.People.Count==0?"Build homes and start the clock to welcome residents.":"No match. Try part of a name, address or occupation.",darkText);
                return PlanningAction.None;
            }
            Box(new Rect(left,y+141,783,94),Ink);
            Caption(new Rect(left+14,y+148,358,28),p.Name,title);
            Caption(new Rect(left+14,y+178,358,23),p.Address,body);
            Caption(new Rect(left+14,y+201,362,23),p.Occupation+"    /    "+Offices.Credential(p.Home),small);
            Caption(new Rect(x+418,y+151,374,26),p.Task,nav);
            Caption(new Rect(x+418,y+178,374,23),p.Traveling?$"In transit   {p.Current.seconds:0.0} s     /     Waiting   {p.Current.waiting:0.0} s":
                $"Home happiness   {p.Home.Happiness}%     /     Noise   {p.Home.Noise}%",body);
            Caption(new Rect(x+418,y+201,374,23),p.Work==null?"Seeking work":"Work    /    "+p.Work.AddressLabel,small);
            const string unit=" s";
            Caption(new Rect(left,y+244,220,26),"LAST FIVE TRIPS",darkSmall);
            Caption(new Rect(x+245,y+244,280,26),"DESTINATION",darkSmall);
            Caption(new Rect(x+574,y+244,105,26),"WAITING",darkSmall);
            Caption(new Rect(x+692,y+244,100,26),"TOTAL",darkSmall);
            if (p.Trips.Count==0) Caption(new Rect(left,y+284,780,35),"Completed trips will appear here as the city runs.",darkText);
            for (int i=0;i<p.Trips.Count;i++)
            {
                var trip=p.Trips[i];
                float line=y+271+26*i;
                if (i%2==0) Fill(new Rect(left,line,783,25),Mist,4);
                Caption(new Rect(left+8,line,202,25),trip.mode+"    /    "+trip.Title,darkText);
                Caption(new Rect(x+245,line,310,25),trip.arrival,darkText);
                Caption(new Rect(x+574,line,104,25),trip.waiting.ToString("0.0")+unit,darkText);
                Caption(new Rect(x+692,line,98,25),trip.seconds.ToString("0.0")+unit,darkText);
            }
            if (ToolButton(new Rect(left,y+414,207,34),"Join journey",true)) return PlanningAction.Join;
            if (ToolButton(new Rect(x+234,y+414,176,34),"Map location",false)) return PlanningAction.ShowReader;
            Caption(new Rect(x+428,y+412,372,38),"Times use city seconds. Waiting includes transit stops and time blocked in traffic.",subtle);
            return PlanningAction.None;
        }
    }
}
