using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace CityFoundry
{
    [Serializable] internal sealed class CityViews
    {
        [Serializable] internal struct Bookmark
        {
            public string name;
            public bool set;
            public Vector3 focus;
            public float zoom,yaw,pitch;
        }
        public string name="Foundry Bay",id=Guid.NewGuid().ToString("N");
        public int autoEvery;
        public bool pauseAtCityHall,hideGrid;
        public Bookmark[] places=new Bookmark[3];
        public string Name=>string.IsNullOrWhiteSpace(name)?"Foundry Bay":name.Trim();
        public void Normalize()
        {
            if (!Guid.TryParseExact(id,"N",out _)) id=Guid.NewGuid().ToString("N");
            if (autoEvery!=1 && autoEvery!=3 && autoEvery!=6) autoEvery=0;
            name=Name; if (name.Length>28) name=name.Substring(0,28);
            if (places==null || places.Length!=3) places=new Bookmark[3];
        }
    }
    internal sealed partial class RoadHud
    {
        public MapCamera Navigation;
        Rect Compass=>MapPlanning ? new(W-111,20,91,45) : new(W-111,H-76,91,45);
        static readonly string[] Bearings={"N","NE","E","SE","S","SW","W","NW"};
        void DrawCompass()
        {
            if (Navigation==null) return;
            var r=Compass; Box(r,Ink);
            var pivot=new Vector2(r.x+21,r.y+23);
            var matrix=GUI.matrix;
            var origin=new Vector3(pivot.x,pivot.y,0);
            GUI.matrix=matrix*Matrix4x4.TRS(origin,Quaternion.Euler(0,0,-Navigation.Yaw),Vector3.one)*Matrix4x4.Translate(-origin);
            Box(new Rect(pivot.x-1.5f,pivot.y-12,3,12),Mint);
            Box(new Rect(pivot.x-2.4f,pivot.y-13,4.8f,3),Paper);
            Box(new Rect(pivot.x-1,pivot.y,2,9),MapMesh.Tint(0x8c998f));
            GUI.matrix=matrix;
            int bearing=Mathf.RoundToInt(Navigation.Yaw/45)%8;
            Caption(new Rect(r.x+36,r.y+3,53,22),Bearings[bearing],body);
            Caption(new Rect(r.x+36,r.y+23,52,18),Mathf.RoundToInt(Navigation.Yaw)%360+"°",small);
            if (GUI.Button(r,new GUIContent("","Face north"),GUIStyle.none)) Navigation.FaceNorth();
        }
    }
    public sealed partial class RoadSandbox
    {
        bool photoMode,capturingPhoto;
        int photoLighting;
        static readonly string[] LightNames={"City time","Daylight","Dusk","Night"};
        float ViewDarkness=>(photoMode || touring) && photoLighting!=0 ? (photoLighting==1?0:photoLighting==2?.5f:1) : clock.Darkness;
        string toast="";
        float toastUntil;
        void Tell(string message) { toast=message; toastUntil=Time.unscaledTime+2.8f; }
        void SaveView(int index)
        {
            var views=world.Views;
            var name=views.places[index].name; if (string.IsNullOrWhiteSpace(name)) name="View "+(index+1);
            views.places[index]=new CityViews.Bookmark {set=true,name=name,focus=mapCamera.Focus,zoom=mapCamera.Zoom,yaw=mapCamera.Yaw,pitch=mapCamera.Pitch};
            Tell(name+" saved");
        }
        void RecallView(int index)
        {
            var b=world.Views.places[index]; if (!b.set) { Tell($"Empty viewpoint. Shift+F{index+1} saves this view."); return; }
            mapCamera.Restore(b.focus,b.zoom,b.yaw,b.pitch); Tell(b.name);
        }
        void CameraKeys()
        {
            if (touring)
            {
                if (Input.GetKeyDown(KeyCode.F12) && !capturingPhoto) StartCoroutine(TakePhoto());
                if (Input.GetKeyDown(KeyCode.L)) photoLighting=(photoLighting+1)%LightNames.Length;
                return;
            }
            if (Input.GetKeyDown(KeyCode.F10))
            {
                if (!photoMode) { ChangePlan(PlanningView.Closed); SetTool(BuildTool.Road); ClearPreview(); }
                photoMode=!photoMode;
                if (photoMode) Tell("L changes lighting   ·   F12 takes a photo   ·   F10 returns");
            }
            else if (photoMode && Input.GetKeyDown(KeyCode.Escape)) photoMode=false;
            if (photoMode && Input.GetKeyDown(KeyCode.L))
            { photoLighting=(photoLighting+1)%LightNames.Length; Tell(LightNames[photoLighting]); }
            map.ShowGrid(!world.Views.hideGrid && !photoMode && !capturingPhoto);
            if (Input.GetKeyDown(KeyCode.F12) && !capturingPhoto) StartCoroutine(TakePhoto());
            if (hud.Planning!=PlanningView.Closed && !hud.MapPlanning) return;
            for (int i=0;i<3;i++)
            {
                if (!Input.GetKeyDown((KeyCode)((int)KeyCode.F1+i))) continue;
                if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) SaveView(i); else RecallView(i);
            }
        }
        IEnumerator TakePhoto()
        {
            capturingPhoto=true; map.ShowGrid(false);
            yield return new WaitForEndOfFrame();
            Texture2D shot=null;
            try
            {
                string directory=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(CityFiles.Folder)),"Photos"); Directory.CreateDirectory(directory);
                string path=Path.Combine(directory,"Foundry-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".png");
                shot=ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(path,shot.EncodeToPNG()); Tell("Photo saved to "+Path.GetFileName(path));
            }
            catch (Exception e) { Tell("Photo could not be saved. "+e.Message); }
            finally { if (shot!=null) Destroy(shot); capturingPhoto=false; map.ShowGrid(!world.Views.hideGrid && !photoMode && !touring); }
        }
        void DrawToast()
        {
            if (toastUntil<Time.unscaledTime || string.IsNullOrEmpty(toast) || capturingPhoto) return;
            hud.Toast(toast);
        }
    }
}
