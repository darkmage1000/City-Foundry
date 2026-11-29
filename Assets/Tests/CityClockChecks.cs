#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace CityFoundry
{
    public static class CityClockChecks
    {
        [MenuItem("City Foundry/Tests/Check time controls")]
        public static void Run()
        {
            void Check(bool passed, string reason) { if (!passed) throw new Exception(reason); }
            var clock = new CityClock();
            var budget = new CityBudget();
            var lot = new BuildingLot(Vector3.zero, Vector3.right, Vector3.forward, 3);
            void Tick(float seconds)
            {
                budget.Advance(clock.Advance(seconds));
                lot.Grow((float)clock.Elapsed);
            }

            lot.Mark(BuildTool.Residential, (float)clock.Elapsed);
            budget.Purchase(BuildTool.Power, CityBudget.UnitPrice(BuildTool.Power), () => true);
            Tick(90);
            Check(clock.Paused && clock.Elapsed == 0 && !lot.Completed, "Start in planning mode");
            Check(budget.Cash == 46500 && budget.Month == 1 && budget.SecondsLeft == 30, "Only purchase cost while paused");
            clock.TogglePause();
            Tick(10);
            Check(clock.Speed == 1 && lot.Completed && budget.SecondsLeft == 20, "Start construction and billing at normal speed");
            clock.Play(2);
            Tick(9.5f);
            clock.TogglePause();
            Tick(60);
            Check(clock.Elapsed == 29 && budget.Cash == 46500 && budget.SecondsLeft == 1, "Pause just before settlement");
            clock.TogglePause();
            Tick(.5f);
            Check(clock.Speed == 2 && budget.Month == 2 && budget.Cash == 46465, "Resume at the previous speed and settle once");
            clock.TogglePause();
            clock.Play(4);
            Tick(7.5f);
            Check(!clock.Paused && budget.Month == 3 && budget.Cash == 46430, "Four-speed month");
            Debug.Log("CITY TIME CONTROLS VERIFIED");
        }
    }
}
#endif
