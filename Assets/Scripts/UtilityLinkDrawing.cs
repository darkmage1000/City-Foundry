using UnityEngine;
using UnityEngine.Rendering;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed class UtilityLinkDrawing
    {
        readonly MapMesh overhead, underground, preview;
        readonly Material overlay, previewMaterial;
        static readonly Color Cable = Tint(0x394649), Timber = Tint(0x8f7052);
        static readonly Color Water = Tint(0x2b9bd1), Sewer = Tint(0x865497);
        public UtilityLinkDrawing(Transform parent, Material material)
        {
            overlay = new Material(material) { renderQueue = 3000 };
            overlay.SetInt("_DepthTest", (int)CompareFunction.Always);
            overlay.SetInt("_DepthWrite", 0);
            previewMaterial = new Material(overlay) { renderQueue = 3001 };
            overhead = new MapMesh(parent,"Overhead distribution lines",material);
            underground = new MapMesh(parent,"Water mains and sewer pipes",overlay);
            preview = new MapMesh(parent,"Utility connection preview",previewMaterial);
        }

        public void Refresh(BuildTool tool, RoadNetwork roads, LotZoning zoning)
        {
            overhead.Clear();
            foreach (var span in zoning.Links.Spans(BuildTool.Line))
            {
                Vector3 a = Shoulder(span.A,roads), b = Shoulder(span.B,roads);
                if ((a-b).sqrMagnitude < .01f) continue;
                Vector3 side = Vector3.Cross(Vector3.up,(b-a).normalized);
                int bays = Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/13));
                for (int i=0; i<=bays; i++)
                {
                    Vector3 p=Vector3.Lerp(a,b,(float)i/bays);
                    Pole(p,side);
                    if(i==bays) break;
                    Vector3 end=Vector3.Lerp(a,b,(float)(i+1)/bays);
                    for(int wire=-1;wire<=1;wire+=2)
                    {
                        Vector3 top=Vector3.up*4.65f+side*(wire*.79f);
                        Vector3 last=p+top;
                        for(int k=1;k<=6;k++)
                        {
                            float t=k/6f;
                            Vector3 next=Vector3.Lerp(p,end,t)+top-Vector3.up*(2.2f*t*(1-t));
                            overhead.Strip(last,next,.18f,Cable);
                            last=next;
                        }
                    }
                }
            }
            overhead.Apply();
            underground.Clear();
            if(tool == BuildTool.Trench)
            {
                foreach(var road in roads.Segments)
                    Pipes(RoadNetwork.World(road.Start),RoadNetwork.World(road.End),.28f);
                foreach(var span in zoning.Links.Spans(tool)) Pipes(span.A,span.B,.48f);
            }
            if(UtilityLinks.IsLink(tool))
                foreach(var lot in zoning.Marked)
                    if(CityServices.IsFacility(lot.Use))
                    {
                        underground.Disc(lot.Socket, .82f,Tint(0x284d4b));
                        underground.Disc(lot.Socket, .48f,Tint(0xffecb9));
                    }
            underground.Apply();
        }

        static Vector3 Shoulder(Vector3 p,RoadNetwork roads)
        {
            foreach(var road in roads.Segments)
            {
                var span=new UtilitySpan(RoadNetwork.World(road.Start),RoadNetwork.World(road.End));
                if(span.Touches(p)) return p+Vector3.Cross(Vector3.up,(span.B-span.A).normalized)*(road.Profile.Radius + .225f);
            }
            return p;
        }

        void Pole(Vector3 p,Vector3 side)
        {
            Vector3 top=p+Vector3.up*4.48f;
            Vector3 x=side*.11f, z=Vector3.Cross(side,Vector3.up)*.11f;
            overhead.Quad(p-x-z,p+x-z,top+x-z,top-x-z,Timber);
            overhead.Quad(p+x-z,p+x+z,top+x+z,top+x-z,Timber*.8f);
            overhead.Quad(p+x+z,p-x+z,top-x+z,top+x+z,Timber);
            overhead.Quad(p-x+z,p-x-z,top-x-z,top-x+z,Timber*.8f);
            overhead.Strip(top-side,top+side,.28f,Timber);
            overhead.Disc(top-side*.79f+Vector3.up*.16f,.15f,Tint(0xdbdac2));
            overhead.Disc(top+side*.79f+Vector3.up*.16f,.15f,Tint(0xdbdac2));
        }

        void Pipes(Vector3 a,Vector3 b,float width)
        {
            Vector3 side=Vector3.Cross(Vector3.up,(b-a).normalized)*.43f;
            underground.Strip(a-side,b-side,width,Water);
            underground.Strip(a+side,b+side,width,Sewer);
            underground.Disc(a,width,Tint(0x3f565b));
            underground.Disc(b,width,Tint(0x3f565b));
        }

        public void Preview(Vector3? start,Vector3? end,bool valid)
        {
            preview.Clear();
            Color ink=Tint(valid ? 0x287a70 : 0xb45c43);
            if(start.HasValue && end.HasValue && start!=end)
                preview.Strip(start.Value,end.Value,.45f,ink);
            if(start.HasValue) preview.Disc(start.Value,.83f,Tint(0xffdfa1));
            if(end.HasValue)
            {
                preview.Disc(end.Value,.88f,ink);
                preview.Disc(end.Value,.50f,Tint(0xffedc9));
            }
            preview.Apply();
        }

        public void Dispose()
        {
            overhead.Dispose(); underground.Dispose(); preview.Dispose();
            Object.Destroy(overlay); Object.Destroy(previewMaterial);
        }
    }
}
