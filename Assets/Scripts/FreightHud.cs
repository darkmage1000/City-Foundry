using System.Collections.Generic;
using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        public Cargo Resource {get;private set;}
        public BuildingLot Stockroom {get;private set;}
        int warehousePage;
        readonly List<BuildingLot> stockrooms=new();
        PlanningAction DrawLogistics(float x,float y)
        {
            var network=Operations.RailCargo;
            stockrooms.Clear(); foreach (var site in Operations.Zoning.Marked) if (site.Use==BuildTool.Warehouse) stockrooms.Add(site);
            GUI.Label(new Rect(x+21,y+100,327,32),"Freight & resources",darkNumber);
            if (ToolButton(new Rect(x+397,y+103,180,30),"Survey resources",false)) return PlanningAction.Resources;
            if (ToolButton(new Rect(x+583,y+103,222,30),"Build warehouse   $1,350",false)) return PlanningAction.PlaceWarehouse;
            int delivered=0; foreach (var count in network.Delivered) delivered+=count;
            GUI.Label(new Rect(x+22,y+145,787,24),$"{stockrooms.Count} warehouses    ·    {network.Count} loaded trains    ·    {delivered} units delivered by rail",darkText);
            if (stockrooms.Count==0)
            {
                GUI.Label(new Rect(x+23,y+196,779,57),"Place a warehouse on a street and connect electricity to store one type of cargo.",darkText);
                GUI.Label(new Rect(x+23,y+236,779,57),"To move freight by train, place warehouses within 18 m of different stations on the same railway.",darkText);
                GUI.Label(new Rect(x+23,y+276,779,57),"Set one to Ship by rail and the other to Receive rail. Choose the same cargo at both ends.",darkText);
                return PlanningAction.None;
            }
            if (Stockroom==null || !stockrooms.Contains(Stockroom)) Stockroom=stockrooms[0];
            int pages=(stockrooms.Count+4)/5; warehousePage=Mathf.Clamp(warehousePage,0,pages-1);
            for (int row=0;row<5 && warehousePage*5+row<stockrooms.Count;row++)
            {
                int i=warehousePage*5+row; var site=stockrooms[i]; float top=y+183+row*35;
                if (ToolButton(new Rect(x+20,top,195,30),$"Warehouse {i+1:D2}",Stockroom==site)) { Stockroom=site; PlanMessage=""; }
                Box(new Rect(x+20,top,5,30),Tint(Warehousing.Colors[(int)site.WarehouseCargo]));
            }
            if (pages>1 && ToolButton(new Rect(x+20,y+367,195,30),$"More     {warehousePage+1}/{pages}",false)) warehousePage=(warehousePage+1)%pages;
            var s=Stockroom; float left=x+235;
            GUI.Label(new Rect(left,y+181,567,27),$"{(Warehousing.Online(s)?"Online":"Needs street and power")}    ·    "+(network.Stop(s,out var platform)?$"Rail platform {platform.x}, {platform.y}":"Road freight only"),darkText);
            GUI.Label(new Rect(left,y+214,558,23),$"{CityTrade.CargoNames[(int)s.WarehouseCargo]}    ·    {s.FreightStock}/{Warehousing.Capacity} stored    ·    {s.OutgoingCargo} outbound    ·    {s.IncomingCargo} inbound",darkText);
            Box(new Rect(left,y+244,557,8),Tint(0xd7d8c9));
            if (s.FreightStock>0) Box(new Rect(left,y+244,557*s.FreightStock/Warehousing.Capacity,8),Tint(Warehousing.Colors[(int)s.WarehouseCargo]));
            for (int i=0;i<5;i++)
                if (ToolButton(new Rect(left+i*112,y+262,108,27),i==4?"Goods":CityTrade.CargoNames[i],(int)s.WarehouseCargo==i))
                    PlanMessage=Warehousing.ChangeCargo(s,(Cargo)i)?"":"Clear stored and in-transit stock before changing cargo.";
            for (int i=0;i<4;i++)
                if (ToolButton(new Rect(left+i*140,y+300,136,28),Warehousing.Modes[i],(int)s.WarehouseMode==i)) { s.WarehouseMode=(WarehouseMode)i; PlanMessage=""; }
            string mode=s.WarehouseMode switch { WarehouseMode.Buffer=>"Keep up to 18 surplus units for local factories or shops.",
                WarehouseMode.Receive=>"Accept train deliveries and supply local factories or shops.", WarehouseMode.Ship=>"Reserve surplus for a receiving warehouse on this railway.",
                _=>"Use stock locally, then sell remaining inventory through the interstate." };
            GUI.Label(new Rect(left,y+336,572,27),PlanMessage.Length>0?PlanMessage:mode,darkSmall);
            if (s.WarehouseMode!=WarehouseMode.Liquidate && ToolButton(new Rect(left,y+375,263,29),s.BuyReserve?"Buy reserves   On":"Buy reserves   Off",s.BuyReserve)) s.BuyReserve=!s.BuyReserve;
            if (ToolButton(new Rect(x+640,y+375,160,29),"Locate warehouse",false)) return PlanningAction.LocateWarehouse;
            GUI.Label(new Rect(left,y+409,569,22),"Reserve buying imports up to four units per month at market price.",darkSmall);
            return PlanningAction.None;
        }
        PlanningAction DrawResourceBar(Rect b)
        {
            for (int i=0;i<4;i++)
                if (ToolButton(new Rect(b.x+9+i*119,b.y+7,115,29),NaturalResources.Names[i],(int)Resource==i))
                { Resource=(Cargo)i; return PlanningAction.Resources; }
            if (ToolButton(new Rect(b.x+494,b.y+7,182,29),"Build "+CityTrade.IndustryNames[(int)Resource+1],false)) return PlanningAction.ZoneResource;
            GUI.Label(new Rect(b.x+12,b.y+39,b.width-25,23),PlanMessage,body);
            return PlanningAction.None;
        }
    }
}
