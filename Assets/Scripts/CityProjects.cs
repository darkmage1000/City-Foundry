using UnityEngine;

namespace CityFoundry
{
    internal readonly struct CityProject
    {
        public readonly BuildTool Tool;
        public readonly string Name;
        public readonly int Milestone, Cost;
        public readonly float HalfWidth, HalfDepth;

        public CityProject(BuildTool tool, string name, int milestone, int cost, float width, float depth)
        {
            Tool = tool;
            Name = name;
            Milestone = milestone;
            Cost = cost;
            HalfWidth = width / 2;
            HalfDepth = depth / 2;
        }
    }

    internal static class CityProjects
    {
        public static readonly CityProject[] All = {
            new(BuildTool.Statue, "Founders’ statue", 4, 1200, 5, 5),
            new(BuildTool.Dock, "Harbor dock", 8, 3500, 13, 8),
            new(BuildTool.Museum, "City museum", 12, 6000, 12, 8),
            new(BuildTool.Stadium, "Football stadium", 20, 11500, 17, 12),
            new(BuildTool.Airport, "Regional airport", 32, 18000, 28, 12),
            new(BuildTool.LaunchPad, "Rocket launch pad", 48, 24000, 14, 14)
        };

        public static bool IsProject(BuildTool tool) => tool >= BuildTool.Statue && tool <= BuildTool.LaunchPad;
        public static CityProject For(BuildTool tool) => All[(int)tool - (int)BuildTool.Statue];

        public static BuildingLot Site(BuildTool tool, Vector2Int cell)
        {
            var project = For(tool);
            Vector3 center = RoadNetwork.World(cell);
            if (tool == BuildTool.Dock)
            {
                float shore = CoastalMap.Coast(center.z);
                if (Mathf.Abs(center.x - shore) > 8 || Mathf.Abs(center.z) + project.HalfDepth > RoadNetwork.MaxZ * RoadNetwork.Spacing)
                    return null;
                center.x = shore + 1;
            }
            return new BuildingLot(center, Vector3.right, Vector3.forward, project.HalfWidth, true, halfDepth: project.HalfDepth);
        }
    }
}
