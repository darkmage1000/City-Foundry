using System.Collections.Generic;
using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed class ResidentDrawing
    {
        sealed class View { public Transform Car, Person; }
        readonly Transform root;
        readonly Transform[] cars = new Transform[6], figures = new Transform[6];
        readonly List<MapMesh> meshes = new();
        readonly Dictionary<Resident,View> views = new();
        readonly Transform marker;
        static readonly int[] paints = {0xc65843,0x438387,0xe2ae4e,0x6784ad,0xd4dbcc,0x916e94};
        static readonly int[] skin = {0xba8564,0xe3b38a,0x946543,0xf2c7a3,0xd49e72,0x80553f};

        public ResidentDrawing(Transform parent,Material material)
        {
            root=parent;
            var local = new BuildingLot(Vector3.zero,Vector3.right,Vector3.forward,1,halfDepth:3.2f);
            for (int i=0;i<cars.Length;i++)
            {
                Transform Template(string label,out MapMesh mesh)
                {
                    var t=new GameObject(label).transform; t.SetParent(root,false);
                    mesh=new MapMesh(t,label,material); meshes.Add(mesh); t.gameObject.SetActive(false); return t;
                }
                cars[i]=Template("Household car",out var car);
                void Box(MapMesh m,float left,float right,float front,float back,float low,float high,int tint) =>
                    WorkplaceDrawing.Box(m,local,left,right,front,back,low,high,Tint(tint));
                Box(car,-.25f,.25f,-.64f,.64f,.04f,.14f,0x42494a);
                Box(car,-.27f,.27f,-.68f,.68f,.14f,.35f,paints[i]);
                Box(car,-.23f,.23f,-.36f,.28f,.35f,.53f,0x536d78);
                Box(car,-.20f,.20f,-.26f,.17f,.53f,.56f,paints[i]);
                foreach (int side in new[]{-1,1})
                    Box(car,side*.17f-.045f,side*.17f+.045f,.67f,.69f,.23f,.31f,0xffe8a8);
                car.Apply();
                figures[i]=Template("Resident on foot",out var person);
                Box(person,-.15f,-.025f,-.10f,.1f,0,.34f,0x3b4652);
                Box(person,.025f,.15f,-.10f,.1f,0,.34f,0x3b4652);
                Box(person,-.18f,.18f,-.13f,.12f,.33f,.73f,paints[(i+2)%paints.Length]);
                Box(person,-.12f,.12f,-.11f,.12f,.73f,.97f,skin[i]);
                Box(person,-.13f,.13f,-.13f,.10f,.94f,1.01f,0x524039);
                person.Apply();
            }
            marker=new GameObject("Selected resident").transform; marker.SetParent(root,false);
            var ring=new MapMesh(marker,"Selection ring",material); meshes.Add(ring);
            for (int i=0;i<24;i++)
            {
                Vector3 At(int j) => Quaternion.Euler(0,j*15,0)*Vector3.right;
                ring.Strip(At(i)*1.04f,At(i+1)*1.04f,.12f,Tint(0xffdc7e));
            }
            ring.Apply(); marker.gameObject.SetActive(false);
        }

        public void Sync(Residents residents)
        {
            var live=new HashSet<Resident>(residents.People);
            var expired=new List<Resident>();
            foreach (var pair in views)
            {
                if (live.Contains(pair.Key)) continue;
                Object.Destroy(pair.Value.Car.gameObject); Object.Destroy(pair.Value.Person.gameObject);
                expired.Add(pair.Key);
            }
            foreach (var r in expired) views.Remove(r);
            foreach (var r in residents.People)
            {
                if (views.ContainsKey(r)) continue;
                int style=(r.Id-1)%cars.Length;
                var view=new View { Car=Object.Instantiate(cars[style],root), Person=Object.Instantiate(figures[style],root) };
                view.Car.gameObject.SetActive(true); views.Add(r,view);
            }
            Pose(residents);
        }

        public void Pose(Residents residents)
        {
            foreach (var pair in views)
            {
                var r=pair.Key; var view=pair.Value;
                bool visible=!r.CarInGarage;
                if (view.Car.gameObject.activeSelf!=visible) view.Car.gameObject.SetActive(visible);
                if (visible) view.Car.SetPositionAndRotation(r.Car,Quaternion.LookRotation(r.CarFacing));
                bool walking=r.Mode==Motion.Walking || r.Mode==Motion.Waiting;
                if (view.Person.gameObject.activeSelf!=walking) view.Person.gameObject.SetActive(walking);
                if (walking) view.Person.SetPositionAndRotation(r.Person+Vector3.up*(.045f*Mathf.Abs(Mathf.Sin(r.WalkTime*7))),Quaternion.LookRotation(r.Facing));
            }
            Mark(residents.Selected);
        }

        public void Mark(Resident r)
        {
            marker.gameObject.SetActive(r!=null);
            if (r!=null) marker.position=r.Location+Vector3.up*.025f;
        }

        public static Resident Pick(Residents residents, MapCamera camera, Vector3 mouse, LotZoning zoning)
        {
            float best=float.PositiveInfinity;
            Resident found=null;
            void Candidate(Resident r,Vector3 world,float radius)
            {
                Vector3 screen=camera.ScreenPoint(world);
                float pixels=Mathf.Max(4,(camera.ScreenPoint(world+camera.transform.right*radius)-screen).magnitude);
                float d=((Vector2)(screen-mouse)).sqrMagnitude;
                if (d<=pixels*pixels && d<best) { best=d; found=r; }
            }
            foreach (var r in residents.People)
            {
                if (!r.CarInGarage) Candidate(r,r.Car+Vector3.up*.3f,.74f);
                if (r.Mode==Motion.Walking || r.Mode==Motion.Waiting || r.Mode==Motion.Riding) Candidate(r,r.Person+Vector3.up*.55f,.55f);
            }
            if (found!=null) return found;
            return residents.AtHome(zoning.At(camera.GroundAt(mouse,2.1f))) ?? residents.AtHome(zoning.At(camera.GroundAt(mouse)));
        }

        public void Dispose() { foreach (var mesh in meshes) mesh.Dispose(); }
    }
}
