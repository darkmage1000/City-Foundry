using System.Collections.Generic;
using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed class FleetDrawing
    {
        sealed class Model { public Transform Body,Beacon; }
        readonly Transform root;
        readonly Material material;
        readonly Dictionary<BuildTool,List<Model>> pools=new();
        readonly Dictionary<BuildTool,int> used=new();
        static readonly BuildingLot frame=new(Vector3.zero,Vector3.right,Vector3.forward,1,halfDepth:3.2f);
        public FleetDrawing(Transform parent,Material material)
        {
            root=new GameObject("Municipal vehicles").transform; root.SetParent(parent,false);
            this.material=material;
        }
        Model Create(BuildTool use)
        {
            var body=new GameObject(MunicipalFleet.Name(use)).transform; body.SetParent(root,false);
            var m=new MapMesh(body,"Coachwork",material); var paint=Tint(MunicipalFleet.Color(use));
            void Box(float x,float z,float w,float d,float bottom,float top,Color color)
                =>WorkplaceDrawing.Box(m,frame,x-w,x+w,z-d,z+d,bottom,top,color);
            bool truck=CitySanitation.IsFacility(use) || use==BuildTool.Firehouse;
            float end=truck?1.54f:1.17f;
            Box(0,0,.51f,end,.15f,.51f,paint);
            for (int side=-1;side<=1;side+=2)
            foreach (float axle in new[]{-.67f,.72f}) Box(side*.47f,axle*end,.10f,.23f,.02f,.34f,Tint(0x35433e));
            Box(0,.39f,.44f,.47f,.51f,.85f,Tint(0x648387));
            Box(0,.4f,.45f,.42f,.84f,.92f,truck?paint:Tint(0xf0eee0));
            if (truck || use==BuildTool.Clinic || use==BuildTool.Cemetery)
                Box(0,-.66f,.49f,end-.64f,.50f,truck?1.04f:.87f,paint);
            if (use==BuildTool.Firehouse)
            {
                for (int sign=-1;sign<=1;sign+=2) Box(sign*.24f,-.59f,.042f,.90f,1.04f,1.13f,Tint(0xf9dd9b));
                for (int i=0;i<6;i++) Box(0,-1.38f+i*.29f,.25f,.036f,1.05f,1.11f,Tint(0xebce94));
            }
            else if (CitySanitation.IsFacility(use))
                for (int i=0;i<4;i++) Box(0,-1.3f+i*.37f,.5f,.045f,.53f,1.085f,paint*.82f);
            else if (use==BuildTool.Clinic)
            {
                Box(0,-.64f,.33f,.09f,.87f,.89f,Tint(0xfff5df));
                Box(0,-.64f,.09f,.32f,.87f,.90f,Tint(0xfff5df));
            }
            for (int s=-1;s<=1;s+=2) Box(.37f*s,end,.105f,.025f,.34f,.48f,Tint(0xffe8aa));
            m.Apply();
            var beacon=new GameObject("Light bar").transform; beacon.SetParent(body,false);
            var light=new MapMesh(beacon,"Lamps",material);
            if (use!=BuildTool.Cemetery)
                for (int s=-1;s<=1;s+=2) WorkplaceDrawing.Box(light,frame,s*.21f-.15f,s*.21f+.15f,.34f,.49f,.92f,1.045f,
                    Tint(truck && use!=BuildTool.Firehouse?0xffca62:s<0?0x89e2fc:0xff7960));
            light.Apply();
            return new Model {Body=body,Beacon=beacon};
        }
        public void Dispose()
        {
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh!=null) Object.Destroy(filter.sharedMesh);
        }
        public void Pose(MunicipalFleet fleet,float time)
        {
            used.Clear();
            foreach (var u in fleet.Units)
            {
                var type=u.Home.Use;
                if (!pools.TryGetValue(type,out var pool)) pools[type]=pool=new();
                used.TryGetValue(type,out int index);
                if (index==pool.Count) pool.Add(Create(type));
                var model=pool[index]; used[type]=index+1;
                model.Body.gameObject.SetActive(true); model.Body.position=u.Position;
                if (u.Heading.sqrMagnitude>.001f) model.Body.rotation=Quaternion.LookRotation(u.Heading,Vector3.up);
                model.Beacon.gameObject.SetActive(u.Phase!=CrewPhase.Returning && ((int)(time*4)+u.Id)%2==0);
            }
            foreach (var row in pools)
            {
                used.TryGetValue(row.Key,out int count);
                for (int i=count;i<row.Value.Count;i++)
                    if (row.Value[i].Body.gameObject.activeSelf) row.Value[i].Body.gameObject.SetActive(false);
            }
        }
    }
}
