using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        public bool LandOpen;
        public int SelectedParcel { get; private set; } = 1;
        static Rect LandButton => new(Treasury.xMax+6, Treasury.y, 135, 31);

        Action DrawLand(CityLand land, CityBudget budget)
        {
            Box(new Rect(0,0,W,H), new Color(.06f,.13f,.13f,.58f));
            Rect panel = new((W-690)/2,(H-394)/2,690,394);
            float x = panel.x, y = panel.y;
            Box(new Rect(x+4,y+5,panel.width,panel.height), new Color(.05f,.12f,.11f,.42f));
            Box(panel,Paper);
            GUI.Label(new Rect(x+20,y+10,360,35), "Land survey", darkNumber);
            GUI.Label(new Rect(x+20,y+46,405,19), "Select a parcel to inspect its price and boundaries.", darkText);
            if (ToolButton(new Rect(x+590,y+13,80,29),"Close",false)) return Action.Land;

            Rect map = new(x+18,y+78,353,285);
            Box(map, Ink);
            GUI.Label(new Rect(map.x+11,map.y+6,170,19),"NORTH   ↑",small);
            string[] columns = { "Woods", "Meadow", "Shore" };
            float left = map.x+8, top = map.y+50, cell = (map.width-16)/3;
            for (int col=0; col<3; col++)
                GUI.Label(new Rect(left+col*cell,map.y+23,cell,23),columns[col],buttonLight);
            for (int id=0; id<CityLand.Count; id++)
            {
                var parcel = land[id];
                int row = parcel.BandIndex switch { 2 => 0, 1 => 1, 0 => 2, -1 => 4, _ => 5 };
                Rect tile = new(left+cell*parcel.Column+2,top+row*34+2,
                    (id==0 ? 3 : 1)*cell-4,(id==0 ? 2 : 1)*34-4);
                if (id == SelectedParcel) Box(new Rect(tile.x-2,tile.y-2,tile.width+4,tile.height+4),Tint(0xf0cb7b));
                bool adjacent = land.Available(id);
                Box(tile, parcel.Owned ? Mint : adjacent ? Tint(0x557c78) : Tint(0x394e4d));
                GUI.Label(tile, id==0 ? "Founders' district" : parcel.Owned ? "Owned" : adjacent ? "For sale" : "Locked",
                    parcel.Owned ? buttonDark : buttonLight);
                if (GUI.Button(tile, GUIContent.none, GUIStyle.none)) SelectedParcel = id;
            }
            GUI.Label(new Rect(map.x+11,map.yMax-24,map.width-22,19),$"SOUTH   ↓                              {land.OwnedCount} / {CityLand.Count} PARCELS OWNED",small);

            var selected = land[SelectedParcel];
            float detail = x+392;
            GUI.Label(new Rect(detail,y+83,276,20), selected.Owned ? "CITY PROPERTY" : land.Available(SelectedParcel) ? "AVAILABLE TO PURCHASE" : "OUTSIDE CITY BOUNDARY", darkSmall);
            GUI.Label(new Rect(detail,y+109,279,35),selected.Name,darkNumber);
            GUI.Label(new Rect(detail,y+147,275,22),
                $"Survey   {selected.Grid.width*RoadNetwork.Spacing:0} m × {selected.Grid.height*RoadNetwork.Spacing:0} m",darkText);
            Box(new Rect(detail,y+181,275,1),Tint(0xc9ccb9));
            GUI.Label(new Rect(detail,y+191,275,22),"Treasury   "+CityBudget.Money(budget.Cash),darkText);
            int price = land.Price(SelectedParcel);
            if (!selected.Owned)
                GUI.Label(new Rect(detail,y+216,275,22),"Current price   "+CityBudget.Money(price),darkText);
            Rect buy = new(detail,y+263,275,35);
            if (selected.Owned)
                GUI.Label(buy,"Owned · Open for construction",darkText);
            else if (!land.Available(SelectedParcel))
                GUI.Label(buy,"Buy an adjacent parcel to reach this land.",darkText);
            else if (budget.Cash < price)
                GUI.Label(buy,$"Need {CityBudget.Money(price-budget.Cash)} more to buy",darkText);
            else if (ToolButton(buy,"Buy parcel   "+CityBudget.Money(price),false)) return Action.BuyLand;
            if (ToolButton(new Rect(detail,y+310,275,33),"Locate on map",false)) return Action.ViewLand;
            return Action.None;
        }
    }
}
