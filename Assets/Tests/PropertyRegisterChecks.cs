#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class PropertyRegisterChecks
    {
        [MenuItem("City Foundry/Tests/Check property register and district accounts")]
        public static void Run()
        {
            void Check(bool ok,string message) { if (!ok) throw new Exception(message); }
            var w=ExampleTown.Create(); var z=w.Zoning; var budget=w.Budget; var districts=budget.Districts;
            var home=z.Marked.First(l=>l.Use==BuildTool.Residential && l.Supply==Supply.All);
            var area=districts.All[districts.At(home.Center)]; home.PropertyName="River cottage"; home.Preserved=true;
            Check(PropertyRegister.Match(home,districts,2,"COTTAGE") && PropertyRegister.Match(home,districts,2,"Juniper") &&
                PropertyRegister.Match(home,districts,0,home.AddressLabel) && !PropertyRegister.Match(home,districts,3,""),
                "Search addresses, names and districts with compatible filters");
            long balance=budget.Cash;
            Check(!budget.Demolish(home,w.Roads,z) && !budget.Upgrade(home,BuildTool.Apartments,z) && balance==budget.Cash,"Designated properties resist clearing and conversion");
            home.Incident=Incident.Fire;
            Check(PropertyRegister.Match(home,districts,1,""),"Active incidents appear under needs attention");
            home.Incident=Incident.None;
            var service=z.Utilities; service.Weather=CoastalWeather.At(5); service.RefreshCapacity();
            int before=service.Power.Demand; long housing=area.Taxable[0];
            area.Policies|=LocalPolicy.Insulation|LocalPolicy.HealthOutreach|LocalPolicy.HousingRelief;
            districts.Assign(z.Marked); service.RefreshCapacity(); budget.Assess(z.Marked);
            Check(service.Power.Demand==before-area.Homes && area.MonthlyCost>=area.Properties*3+area.Homes,
                "Insulation cuts household heatwave load and new services are billed");
            Check(area.Taxable[0]<housing && CityBudget.TaxableAssessment(home)==home.Value.Assessed*4/5 && area.ServedHomes==area.Homes,"Housing relief affects the actual district tax roll");
            var covered=new ServiceCoverage(); covered.Survey(w,CoverageLayer.Schools);
            Check(covered.Access.Count>0 && covered.Access[home]==(home.Campus!=null) && covered.Providers.Count>0,"School map reflects live enrollment and providers");
            covered.Survey(w,CoverageLayer.Police);
            Check(covered.Gaps==covered.Access.Count && covered.NextGap()!=null,"Locate properties without a police route");
            var copy=w.Capture(Vector3.zero,40).Restore();
            var preserved=copy.Zoning.Marked.Single(l=>l.PropertyName=="River cottage");
            Check(preserved.Preserved && (preserved.Policies&LocalPolicy.Insulation)!=0,"Retain designation, names and policies");
            preserved.Preserved=false;
            Check(copy.Budget.Upgrade(preserved,BuildTool.Apartments,copy.Zoning),"Releasing protection allows conversion");
            Debug.Log("PROPERTY REGISTER, LAND USE FILTERS, PRESERVATION, HOUSING RELIEF AND DISTRICT ACCOUNTS VERIFIED");
        }
    }
}
#endif
