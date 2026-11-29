namespace CityFoundry
{
    internal enum RoadType { Street, Alley, Gravel, OneWay, Collector, Boulevard, Arterial, Expressway }

    internal readonly struct RoadProfile
    {
        public readonly string Name;
        public readonly int Lanes;
        public readonly float LaneWidth, Median, Verge, Speed;
        public readonly int Surface, Shoulder;
        public readonly bool OneWay, Frontage;
        public bool Sidewalks => Frontage && Verge >= .7f;
        public float Pavement => Lanes * LaneWidth + Median;
        public float Radius => Pavement / 2 + Verge;

        RoadProfile(string name, int lanes, float laneWidth, float median, float verge, float speed,
            int surface, int shoulder, bool oneWay = false, bool frontage = true)
        {
            Name = name;
            Lanes = lanes;
            LaneWidth = laneWidth;
            Median = median;
            Verge = verge;
            Speed = speed;
            Surface = surface;
            Shoulder = shoulder;
            OneWay = oneWay;
            Frontage = frontage;
        }

        static readonly RoadProfile[] profiles = {
            new("Two-lane street", 2, 1.475f, 0, .80f, 5.4f, 0x4c5a5b, 0xd8d2b9),
            new("Service alley", 2, 1.05f, 0, .12f, 3f, 0x777874, 0xa49e89),
            new("Gravel road", 2, 1.3f, 0, .24f, 4f, 0xb9a482, 0xd3c29e),
            new("One-way street", 2, 1.45f, 0, .34f, 6f, 0x53626a, 0xd5ceb7, oneWay: true),
            new("Four-lane collector", 4, 1.45f, 0, .85f, 7.4f, 0x515f63, 0xcfc8b2),
            new("Divided boulevard", 4, 1.5f, 1.3f, .95f, 7.8f, 0x596366, 0xe1d9bf),
            new("Six-lane arterial", 6, 1.5f, .45f, .90f, 9.4f, 0x495760, 0xcac7b5),
            new("Expressway", 4, 1.7f, .85f, .85f, 12f, 0x404d53, 0x859083, frontage: false)
        };

        public static int Count => profiles.Length;
        public static RoadProfile For(RoadType type) => profiles[(int)type];

        public float LaneOffset(int preference)
        {
            int count = OneWay ? Lanes : Lanes / 2;
            float first = OneWay ? -Pavement / 2 : Median / 2;
            return first + (preference % count + .5f) * LaneWidth;
        }
    }
}
