#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class PropertyAndLoanChecks
    {
        [MenuItem("City Foundry/Tests/Check property values and loans")]
        public static void Run()
        {
            void Check(bool ok, string reason) { if (!ok) throw new Exception(reason); }
            var budget = new CityBudget();
            var lots = new List<BuildingLot>();
            BuildingLot Add(BuildTool use, float x)
            {
                var lot = new BuildingLot(Vector3.right * x, Vector3.right, Vector3.forward, 2);
                lot.Mark(use, 0);
                lot.Supply = Supply.All;
                lots.Add(lot);
                return lot;
            }

            var home = Add(BuildTool.Residential, 0);
            var distant = Add(BuildTool.Residential, 70);
            var park = Add(BuildTool.Park, 12);
            home.Grow(10); distant.Grow(10);
            budget.Assess(lots);
            Check(home.Value.Assessed == 1200 && budget.CitySize == 2, "Construction gives no park bonus");
            park.Grow(10);
            budget.Assess(lots);
            Check(home.Value.Assessed == 1380 && distant.Value.Assessed == 1200 && budget.MonthlyTax == 258, "Distance-based park assessment and tax");
            var factory = Add(BuildTool.Industrial, -10);
            factory.Grow(10);
            budget.Assess(lots);
            Check(home.Value.IndustryPenalty == 15 && home.Value.NoisePenalty == 3 && home.Value.Assessed == 1164 && factory.Value.IndustryPenalty == 0, "Industrial proximity");
            home.Supply = Supply.Power;
            budget.Assess(lots);
            Check(home.Value.ServicePenalty == 16 && budget.Revenue(BuildTool.Residential) == 120, "Service shortfall excludes income");
            lots.Remove(factory); lots.Remove(park);
            home.Supply = Supply.All;
            budget.Assess(lots);
            Check(home.Value.Assessed == 1200 && home.Value.ParkBonus == 0 && home.Value.IndustryPenalty == 0, "Removal restores base");

            var loan = new CityBudget();
            Check(loan.LoanLimit == 5000 && loan.Borrow() && loan.Cash == 55000 && !loan.Borrow(), "Starter credit");
            loan.Advance(15);
            Check(loan.PayOffOldest() && loan.Cash == 50000 && loan.Debt == 0, "Pay off principal early");
            loan.Advance(15);
            Check(loan.LastNet == -25 && loan.Cash == 49975, "Only charge interest accrued before payoff");
            for (int i = 0; i < 3; i++) Add(BuildTool.Commercial, 40 + i * 4).Grow(10);
            loan.Assess(lots);
            Check(loan.CitySize == 5 && loan.LoanLimit == 10000 && loan.Borrow() && loan.Borrow() && !loan.Borrow(), "Growth expands credit");
            lots.Clear();
            loan.Assess(lots);
            Check(loan.LoanLimit == 5000 && loan.Debt == 10000 && !loan.CanBorrow, "Existing debt survives shrinkage");
            Check(loan.ProjectedNet == -1100, "Show debt service in projected cash flow");
            loan.Advance(30);
            Check(loan.Debt == 9000 && loan.LastNet == -1100 && loan.MonthlyInterest == 90, "Amortization");
            loan.Advance(270);
            Check(loan.Debt == 0 && loan.MonthlyPrincipal == 0 && loan.Cash == 49425, "Both loans paid exactly once over ten months");
            loan.Advance(30);
            Check(loan.LastNet == 0, "No further payments after maturity");
            Debug.Log("PROPERTY VALUES AND CITY LOANS VERIFIED");
        }
    }
}
#endif
