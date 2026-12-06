using System;
using UnityEngine;

namespace CityFoundry
{
    [Serializable]
    internal sealed class CityTourism
    {
        public int pendingGuests,pendingIncome,lastGuests,lastIncome,totalGuests;
        public static bool Attraction(BuildTool use)=>Recreation.Park(use) || CityProjects.IsProject(use);
        public static int Admission(BuildTool use)=>use switch {
            BuildTool.Garden=>4, BuildTool.SportsCourt=>2, BuildTool.Statue=>2, BuildTool.Dock=>4, BuildTool.Museum=>8, BuildTool.Stadium=>12,
            BuildTool.Airport=>6, BuildTool.LaunchPad=>15, _=>0 };
        public static string Name(BuildTool use)=>Recreation.Name(use);
        public void Visit(BuildingLot site,int party)
        {
            if (party<=0 || site==null || !site.Completed || !site.VisitorAccess || !Attraction(site.Use)) return;
            pendingGuests+=party; totalGuests+=party;
            Admit(site,party);
        }
        internal int Admit(BuildingLot site,int party)
        {
            int income=Admission(site.Use)*party;
            pendingIncome+=income; site.Visitors+=party;
            return income;
        }
        public CityTourism Copy()=>(CityTourism)MemberwiseClone();
        public int Settle()
        {
            lastGuests=pendingGuests; lastIncome=pendingIncome; pendingGuests=pendingIncome=0;
            return lastIncome;
        }
    }
}
