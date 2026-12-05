#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class CityRecoveryChecks
    {
        static void Check(bool condition,string message)
        {
            if (!condition) throw new Exception(message);
        }

        [MenuItem("City Foundry/Tests/Check grants, viewpoints and autosave recovery")]
        public static void Run()
        {
            var city=ExampleTown.Freight();
            city.Charter.Observe(city);
            Check(city.Charter.Earned(0),"Serviced households qualify for the first neighborhood grant");
            long cash=city.Budget.Cash;
            city.Budget.ClaimGrant(city.Charter,0);
            city.Budget.ClaimGrant(city.Charter,0);
            Check(city.Budget.Cash==cash+CityCharter.Grants[0].Award,"Pay each city grant once");
            city.Views.autoEvery=3;
            city.Views.pauseAtCityHall=true;
            var focus=new Vector3(21,0,-14);
            city.Views.places[1]=new CityViews.Bookmark { name="Goods yard",set=true,focus=focus,zoom=43,yaw=75,pitch=45 };
            city.Statistics.Record(1,city.Budget,city.People,city.Buses,new TrafficSurvey(),city);
            var saved=city.Capture(focus,43,yaw:75,pitch:45);
            string dir=Path.Combine(Path.GetTempPath(),"FoundryRecovery-"+Guid.NewGuid().ToString("N"));
            try
            {
                CityFiles.Write(dir,1,saved);
                CityFiles.WriteAuto(dir,saved);
                saved.views.name="Renamed junction";
                CityFiles.WriteAuto(dir,saved);
                var latest=CityFiles.ReadAuto(dir,city.Views.id,out bool backup);
                var copy=latest.Restore();
                Check(!backup && copy.Views.Name=="Renamed junction" && copy.Views.autoEvery==3 && copy.Views.pauseAtCityHall,"Persist autosave settings");
                Check(copy.Views.places[1].set && copy.Views.places[1].focus==focus && copy.Views.places[1].name=="Goods yard" &&
                    latest.hasAngles && latest.yaw==75 && latest.pitch==45 && latest.zoom==43,"Persist camera pose and bookmarks");
                Check(copy.Charter.Claimed(0) && copy.Charter.Journal.Any(e=>e.text.Contains("grant received")),"Retain grants and the city journal");
                Check(CityFiles.Read(dir,1,out _).views.name=="Cedar Junction","Manual saves keep their city revision");
                var second=ExampleTown.Create();
                CityFiles.WriteAuto(dir,second.Capture(Vector3.zero,45));
                Check(Directory.GetFiles(dir,"Auto-*.json").Length==2,"Keep an independent autosave for each city");
                File.WriteAllText(Path.Combine(dir,"Auto-"+city.Views.id+".json"),"damaged");
                Check(CityFiles.ReadAuto(dir,city.Views.id,out backup).views.Name=="Cedar Junction" && backup,"Recover prior autosave after corruption");
                saved.views=null; saved.charter=null; saved.hasAngles=false;
                copy=saved.Restore();
                Check(Guid.TryParseExact(copy.Views.id,"N",out _) && copy.Views.places.Length==3 && copy.Views.autoEvery==0,
                    "Migrate cities without camera settings or charter");
                Debug.Log("CITY CHARTER, INDEPENDENT AUTOSAVES, BACKUP RECOVERY, CAMERA BOOKMARKS AND LEGACY SETTINGS VERIFIED");
            }
            finally
            {
                if (Directory.Exists(dir))
                {
                    foreach (var file in Directory.GetFiles(dir)) File.Delete(file);
                    Directory.Delete(dir);
                }
            }
        }
    }
}
#endif
