using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CityFoundry
{
    internal static class CityFiles
    {
        internal const int Slots=3;
        internal static string Folder=>Environment.GetEnvironmentVariable("CITY_FOUNDRY_SAVE_PATH") is string folder && !string.IsNullOrWhiteSpace(folder) ? Path.GetFullPath(folder) : Path.Combine(Application.persistentDataPath,"Cities");
        static string Slot(string folder,int number)
        {
            if (number<1 || number>Slots) throw new ArgumentOutOfRangeException(nameof(number));
            return Path.Combine(folder,"City-"+number+".json");
        }
        [Serializable] sealed class Envelope { public string signature,contents; }
        static string Hash(string json)
        {
            using var sha=SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(json)));
        }
        internal static void Write(string folder,int slot,CitySave city)=>WritePath(folder,Slot(folder,slot),city);
        internal static void WriteAuto(string folder,CitySave city)=>WritePath(folder,AutoPath(folder,city.views.id),city);
        static string AutoPath(string folder,string id)=>Path.Combine(folder,"Auto-"+Guid.ParseExact(id,"N").ToString("N")+".json");
        static void WritePath(string folder,string path,CitySave city)
        {
            Directory.CreateDirectory(folder);
            string json=JsonUtility.ToJson(city);
            string document=JsonUtility.ToJson(new Envelope {signature=Hash(json),contents=json});
            string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                using (var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    byte[] bytes=Encoding.UTF8.GetBytes(document);
                    stream.Write(bytes,0,bytes.Length); stream.Flush(true);
                }
                if (File.Exists(path))
                {
                    string backup=path+".bak";
                    if (File.Exists(backup))
                    {
                        try { ReadFile(path); }
                        catch (Exception) { backup=null; }
                    }
                    File.Replace(temp,path,backup);
                }
                else File.Move(temp,path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        static CitySave ReadFile(string path)
        {
            var env=JsonUtility.FromJson<Envelope>(File.ReadAllText(path));
            if (env?.contents==null || Hash(env.contents)!=env.signature) throw new InvalidDataException("Damaged city file");
            var city=JsonUtility.FromJson<CitySave>(env.contents);
            if (city?.version!=1) throw new InvalidDataException("Unsupported city file version");
            return city;
        }
        internal static CitySave Read(string folder,int slot,out bool backup)=>ReadWithBackup(Slot(folder,slot),out backup);
        internal static CitySave ReadAuto(string folder,string id,out bool backup)=>ReadWithBackup(AutoPath(folder,id),out backup);
        static CitySave ReadWithBackup(string path,out bool backup)
        {
            backup=false;
            try { return ReadFile(path); }
            catch (Exception) when (File.Exists(path+".bak")) { backup=true; return ReadFile(path+".bak"); }
        }
        internal static bool Exists(string folder,int slot)=>File.Exists(Slot(folder,slot)) || File.Exists(Slot(folder,slot)+".bak");
        internal static string Describe(int slot)
        {
            if (!Exists(Folder,slot)) return "Empty slot";
            try
            {
                var city=Read(Folder,slot,out bool backup);
                string date=DateTime.Parse(city.savedUtc,null,System.Globalization.DateTimeStyles.RoundtripKind).ToLocalTime().ToString("MMM d, HH:mm");
                return $"{city.views?.Name??"Foundry Bay"}   ·   {date}   ·   Month {city.finances.month}    ·    {city.citizens.Length} residents    ·    {CityBudget.Money(city.finances.balance)}"+(backup?"    ·    Backup":"");
            }
            catch (Exception) { return "Unreadable city file"; }
        }
    }

    public sealed partial class RoadSandbox
    {
        static CitySave.World pendingCity;
        static Vector3 pendingFocus;
        static float pendingZoom,pendingYaw=14,pendingPitch=57;
        CitySave Snapshot()=>world.Capture(mapCamera.Focus,mapCamera.Zoom,traffic,mapCamera.Yaw,mapCamera.Pitch);
        void SaveSlot()
        {
            try
            {
                CityFiles.Write(CityFiles.Folder,hud.FileSlot,Snapshot());
                hud.RefreshFiles(); hud.PlanMessage="Saved to slot "+hud.FileSlot+".";
            }
            catch (Exception e) { hud.PlanMessage="Could not save this city. "+e.Message; }
        }
        void LoadSlot()
        {
            try
            {
                var city=CityFiles.Read(CityFiles.Folder,hud.FileSlot,out bool backup);
                var restored=city.Restore();
                pendingCity=restored; pendingFocus=city.focus; pendingZoom=city.zoom; pendingYaw=city.hasAngles?city.yaw:14; pendingPitch=city.hasAngles?city.pitch:57;
                ReloadMap();
            }
            catch (Exception e) { pendingCity=null; hud.PlanMessage="Could not load this city. "+e.Message; }
        }
        void LoadMeridian()
        {
            try
            {
                pendingCity=ExampleTown.Meridian(); pendingFocus=new Vector3(-3,0,-5);
                pendingYaw=24; pendingPitch=50; pendingZoom=49; ReloadMap();
            }
            catch (Exception e) { pendingCity=null; hud.PlanMessage="Could not open Meridian. "+e.Message; }
        }
        void LoadExample()
        {
            try
            {
                pendingYaw=14; pendingPitch=57; pendingCity=ExampleTown.Create(); pendingFocus=new Vector3(-18,0,2); pendingZoom=36;
                ReloadMap();
            }
            catch (Exception e) { pendingCity=null; hud.PlanMessage="Could not open example town. "+e.Message; }
        }
        void LoadHarborTown()
        {
            try
            {
                pendingCity=ExampleTown.Harbor(); pendingFocus=new Vector3(74,0,0);
                pendingYaw=20; pendingPitch=53; pendingZoom=54; ReloadMap();
            }
            catch (Exception e) { pendingCity=null; hud.PlanMessage="Could not open Gull Harbor. "+e.Message; }
        }
        void LoadCrossingTown()
        {
            try
            {
                pendingYaw=14; pendingPitch=57; pendingCity=ExampleTown.Crossing();
                pendingFocus=new Vector3(-75,0,17); pendingZoom=30; ReloadMap();
            }
            catch (Exception e) { pendingCity=null; hud.PlanMessage="Could not open Founders Crossing. "+e.Message; }
        }
        void LoadFreightTown()
        {
            try { pendingYaw=14; pendingPitch=57; pendingCity=ExampleTown.Freight(); pendingFocus=new Vector3(30,0,9); pendingZoom=32; ReloadMap(); }
            catch (Exception e) { pendingCity=null; hud.PlanMessage="Could not open freight town. "+e.Message; }
        }
        void ReloadMap(bool home=false)
        {
            startingCity=!home;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
    internal sealed partial class RoadHud
    {
        public int FileSlot {get;private set;}=1;
        readonly string[] fileLabels=new string[CityFiles.Slots];
        readonly bool[] occupied=new bool[CityFiles.Slots];
        PlanningAction fileConfirm;
        public void RefreshFiles()
        {
            for (int i=0;i<fileLabels.Length;i++)
            {
                fileLabels[i]=CityFiles.Describe(i+1);
                occupied[i]=CityFiles.Exists(CityFiles.Folder,i+1);
            }
            fileConfirm=PlanningAction.None;
        }
        public void RequestFileAction(bool save)
        {
            fileConfirm=save ? PlanningAction.Save : occupied[FileSlot-1] ? PlanningAction.Load : PlanningAction.None;
        }
        PlanningAction DrawFiles(float x,float y)
        {
            Caption(new Rect(x+22,y+100,280,23),"Local city saves",darkText);
            if (ToolButton(new Rect(x+360,y+98,211,28),"Camera & viewpoints",false)) return PlanningAction.Views;
            if (ToolButton(new Rect(x+578,y+98,225,28),"Name & autosaves",false)) return PlanningAction.Settings;
            if (Trial.Active)
            {
                Caption(new Rect(x+22,y+166,750,35),"Your original city is protected",darkNumber);
                Caption(new Rect(x+22,y+218,770,32),"Finish this trial to save, load or start another city. Your regular saves are unchanged.",darkText);
                if (ToolButton(new Rect(x+22,y+280,224,35),"Review trial",true)) return PlanningAction.Trial;
                return PlanningAction.None;
            }
            for (int i=0;i<fileLabels.Length;i++)
            {
                var row=new Rect(x+21,y+133+i*51,783,43);
                Box(row,i+1==FileSlot ? Mint : Mist);
                Caption(new Rect(row.x+12,row.y+10,112,25),"City "+(i+1),darkText);
                Caption(new Rect(row.x+124,row.y+10,645,25),fileLabels[i],darkText);
                if (GUI.Button(row,GUIContent.none,GUIStyle.none)) { FileSlot=i+1; fileConfirm=PlanningAction.None; PlanMessage=""; }
            }
            if (fileConfirm!=PlanningAction.None)
            {
                string question=fileConfirm==PlanningAction.Load ? $"Load city {FileSlot} and replace the current session?" :
                    fileConfirm==PlanningAction.TitleMenu ? "Return to the main menu? Unsaved changes will be lost." :
                    fileConfirm==PlanningAction.Meridian ? "Open Meridian? Unsaved changes to this session will be lost." :
                    fileConfirm==PlanningAction.HarborTown ? "Open Gull Harbor? Unsaved changes to this session will be lost." :
                    fileConfirm==PlanningAction.CrossingTown ? "Open Founders Crossing? Unsaved changes to this session will be lost." :
                    fileConfirm==PlanningAction.FreightTown ? "Open Cedar Junction? Unsaved changes to this session will be lost." :
                    fileConfirm==PlanningAction.ExampleTown ? "Open Juniper Square? Unsaved changes to this session will be lost." :
                    fileConfirm==PlanningAction.NewCity ? "Start a new city? Unsaved progress will be lost." :
                    occupied[FileSlot-1] ? $"Overwrite city {FileSlot}? A backup of the previous save will be kept." : $"Save the current city in slot {FileSlot}?";
                Caption(new Rect(x+21,y+296,780,26),question,darkText);
                if (ToolButton(new Rect(x+21,y+333,170,34),"Confirm",true)) { var a=fileConfirm; fileConfirm=PlanningAction.None; return a; }
                if (ToolButton(new Rect(x+198,y+333,160,34),"Cancel",false)) fileConfirm=PlanningAction.None;
            }
            else
            {
                if (ToolButton(new Rect(x+21,y+306,175,35),"Save to slot",false))
                {
                    if (!occupied[FileSlot-1]) return PlanningAction.Save;
                    fileConfirm=PlanningAction.Save;
                }
                if (occupied[FileSlot-1] && ToolButton(new Rect(x+201,y+306,150,35),"Load slot",false)) fileConfirm=PlanningAction.Load;
                if (ToolButton(new Rect(x+357,y+306,230,35),"Juniper Square",false)) fileConfirm=PlanningAction.ExampleTown;
                if (ToolButton(new Rect(x+593,y+306,211,35),"Start new city",false)) fileConfirm=PlanningAction.NewCity;
                if (ToolButton(new Rect(x+21,y+350,160,33),"Gull Harbor",false)) fileConfirm=PlanningAction.HarborTown;
                if (ToolButton(new Rect(x+187,y+350,164,33),"Meridian",true)) fileConfirm=PlanningAction.Meridian;
                if (ToolButton(new Rect(x+593,y+350,211,33),"Founders Crossing",false)) fileConfirm=PlanningAction.CrossingTown;
                if (ToolButton(new Rect(x+357,y+350,230,33),"Cedar Junction",false)) fileConfirm=PlanningAction.FreightTown;
                if (ToolButton(new Rect(x+593,y+395,211,32),"Return to main menu",false)) fileConfirm=PlanningAction.TitleMenu;
                Caption(new Rect(x+21,y+395,560,32),PlanMessage.Length>0?PlanMessage:"Try Meridian for metro, cycling and flights. F5 saves and F9 loads.",darkText);
            }
            return PlanningAction.None;
        }
    }
}
