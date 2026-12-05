using UnityEngine;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        internal LayoutShape ChosenLayout;
        internal int LayoutSize=1;
        bool layoutOpen;
        Action DrawLayoutOptions(RoadType surface)
        {
            var r=BusinessPalette; Box(r,Ink);
            string name=RoadLayout.Names[(int)ChosenLayout];
            string type=ChosenLayout==LayoutShape.Roundabout?"One-way street":RoadProfile.For(surface).Name;
            GUI.Label(new Rect(r.x+10,r.y+9,341,24),$"{name}    ·    {type}",body);
            if (ChosenLayout==LayoutShape.Curve) GUI.Label(new Rect(r.x+350,r.y+9,278,23),"Start → bend handle → end",body);
            else for (int i=0;i<3;i++)
            {
                string label=ChosenLayout==LayoutShape.Roundabout?$"{RoadLayout.RadiusFor(i)*8} m wide":$"{RoadLayout.BlockSize(i)*4} m blocks";
                if (ToolButton(new Rect(r.x+337+i*100,r.y+5,96,28),label,LayoutSize==i))
                { LayoutSize=i; return Action.ScaleLayout; }
            }
            return Action.None;
        }
    }
    public sealed partial class RoadSandbox
    {
        Vector2Int? layoutHandle;
        RoadLayout layoutPreview;
        void ClearLayoutHover() { hover=null; layoutPreview=null; roadDrawing.Preview(null,null,false); }
        string LayoutPrompt()
        {
            if (layoutPreview?.Issue!=null) return layoutPreview.Issue;
            if (layoutPreview!=null && budget.Cash<layoutPreview.Cost) return $"Short {CityBudget.Money(layoutPreview.Cost-budget.Cash)} for this layout";
            return hud.ChosenLayout switch {
                LayoutShape.Roundabout=>"Click the center of the one-way roundabout",
                LayoutShape.Grid=>anchor.HasValue?"Click the opposite corner to build the block grid":"Click the first corner of the block grid",
                _=>!anchor.HasValue?"Click where the road begins":!layoutHandle.HasValue?"Click the handle to set the bend":"Click the end to build the bend" };
        }
        void UpdateLayout(Vector3? target,bool click)
        {
            Vector2Int? point=target.HasValue?RoadNetwork.Snap(target.Value):null;
            if (point==hover && !click) return;
            hover=point; layoutPreview=null;
            if (!point.HasValue) { roadDrawing.LayoutPreview(null,anchor,layoutHandle,null,false); return; }
            var p=point.Value; var shape=hud.ChosenLayout;
            bool canPick=RoadNetwork.IsBuildable(p) && roads.Land.Owns(RoadNetwork.World(p));
            if (shape==LayoutShape.Roundabout || anchor.HasValue && (shape==LayoutShape.Grid || layoutHandle.HasValue))
                layoutPreview=RoadLayout.Make(shape,anchor??p,p,layoutHandle??p,hud.LayoutSize,roadType,roads,zoning);
            if (click && canPick)
            {
                if (layoutPreview!=null && budget.BuildLayout(layoutPreview,roads))
                {
                    ClearPreview(); zoning.Survey(roads); RefreshNetwork(); roadDrawing.Rebuild(roads);
                    zoneDrawing.ShowFrontage(zoning,tool); map.UpdateWoodland(roads,zoning); return;
                }
                if (layoutPreview==null)
                {
                    if (!anchor.HasValue) anchor=p;
                    else if (p!=anchor.Value) layoutHandle=p;
                    hover=null;
                }
            }
            if (layoutPreview==null && shape==LayoutShape.Curve && anchor.HasValue && !layoutHandle.HasValue)
                roadDrawing.LayoutPreview(null,anchor,point,point,canPick);
            else roadDrawing.LayoutPreview(layoutPreview,anchor,layoutHandle,point,
                canPick && (layoutPreview==null || layoutPreview.Issue==null && layoutPreview.Cost<=budget.Cash));
        }
    }
}
