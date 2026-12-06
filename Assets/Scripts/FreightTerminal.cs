using System;

namespace CityFoundry
{
    [Serializable] internal class FreightTerminal
    {
        public int crops, goods;
        public Cargo order;
        public int[] otherInputs=new int[3];
        public int Stock(Cargo cargo)=>cargo==Cargo.Goods?goods:cargo==Cargo.Crops?crops:otherInputs[(int)cargo-1];
        public void Adjust(Cargo cargo,int amount)
        {
            if (cargo==Cargo.Goods) goods+=amount;
            else if (cargo==Cargo.Crops) crops+=amount;
            else otherInputs[(int)cargo-1]+=amount;
        }
        public int[] outbound = new int[5];
        public int WaitingCargo
        {
            get { int count=0; foreach (int amount in outbound) count+=amount; return count; }
        }
        public virtual int ExportCapacity=>RegionalRail.FreightLimit;
    }
}
