using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CityFoundry
{
    // Deposits belong to survey cells. Rebuilding a mine or redrawing a parcel cannot refill them.
    internal sealed class NaturalResources
    {
        [Serializable] internal struct Drawdown { public Vector3Int cell; public int extracted; }
        const float CellSize=16;
        readonly Dictionary<Vector3Int,int> extracted=new();
        internal CoastalWeather Weather=CoastalWeather.At(1);
        public int Revision {get;private set;}
        static readonly Vector4[][] deposits={
            new[]{new Vector4(-32,-21,57,40),new(24,15,35,57),new(-100,84,46,33),new(7,-88,56,39)},
            new[]{new Vector4(-70,23,34,28),new(-43,-49,35,23),new(-5,63,46,23),new(47,45,30,26),new(53,-42,23,29),new(-111,-29,39,58),new(-44,97,70,38),new(-23,-98,70,38)},
            new[]{new Vector4(-47,30,41,28),new(49,-40,37,32),new(-108,-88,46,42),new(7,91,52,31)},
            new[]{new Vector4(40,12,33,37),new(-36,-38,32,25),new(-102,79,47,38),new(61,-95,33,48)}
        };
        public static readonly string[] Names={"Fertile soil","Woodland","Ore seams","Oil deposits"};
        public static readonly int[] Colors={0xc6ac52,0x4d9162,0x8989af,0x9c7157};
        static Vector3Int Cell(Vector3 p,Cargo cargo)=>new(Mathf.FloorToInt(p.x/CellSize),(int)cargo,Mathf.FloorToInt(p.z/CellSize));
        static Vector3 Center(Vector3Int cell)=>new((cell.x+.5f)*CellSize,0,(cell.z+.5f)*CellSize);
        public static bool Finite(Cargo cargo)=>cargo==Cargo.Ore || cargo==Cargo.Crude;
        static int GradeAt(Vector3 p,Cargo cargo)
        {
            float best=0;
            foreach (var patch in deposits[(int)cargo])
            {
                float x=(p.x-patch.x)/patch.z,z=(p.z-patch.y)/patch.w;
                best=Mathf.Max(best,1-x*x-z*z);
            }
            return Mathf.RoundToInt(100*best);
        }
        public static int Grade(Vector3 p,Cargo cargo)=>GradeAt(Finite(cargo)?Center(Cell(p,cargo)):p,cargo);
        static int Initial(int grade)=>grade==0?0:30+grade*5;
        public int Remaining(Vector3 p,Cargo cargo)
        {
            if (!Finite(cargo)) return -1;
            var cell=Cell(p,cargo); extracted.TryGetValue(cell,out int used);
            return Mathf.Max(0,Initial(GradeAt(Center(cell),cargo))-used);
        }
        public int Yield(Vector3 p,Cargo cargo)
        {
            int grade=Grade(p,cargo);
            if (!Finite(cargo))
            {
                int harvest=1+(grade+12)/22;
                return cargo==Cargo.Crops?Mathf.Max(1,(harvest*Weather.Crops+50)/100):harvest;
            }
            return Mathf.Min(Remaining(p,cargo),1+grade/20);
        }
        public int Harvest(BuildingLot site,int space)
        {
            var cargo=CityTrade.Output(site.Use); int amount=Mathf.Min(space,Yield(site.Center,cargo));
            if (amount>0 && Finite(cargo))
            {
                var cell=Cell(site.Center,cargo);
                extracted.TryGetValue(cell,out int used); extracted[cell]=used+amount; Revision++;
            }
            return amount;
        }
        public string Describe(Vector3 p,Cargo cargo)
        {
            string name=Names[(int)cargo];
            return $"{name} {Grade(p,cargo)}% · {Yield(p,cargo)} units/month"+(Finite(cargo)?$" · {Remaining(p,cargo)} remaining":" · renewable");
        }
        internal Drawdown[] Save()=>extracted.Select(p=>new Drawdown {cell=p.Key,extracted=p.Value}).ToArray();
        internal void Restore(Drawdown[] cells)
        {
            foreach (var entry in cells??Array.Empty<Drawdown>())
            {
                var cargo=(Cargo)entry.cell.y;
                if (!Finite(cargo) || entry.extracted<=0 || entry.extracted>Initial(GradeAt(Center(entry.cell),cargo)) ||
                    !extracted.TryAdd(entry.cell,entry.extracted)) throw new ArgumentException("Invalid resource reserve");
            }
        }
    }
}
