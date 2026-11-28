# City Foundry

A Unity city-building game. Lay a street on the coastal survey grid, choose **Residential**, **Business**, or **Industrial**, and click an outlined roadside lot. A foundation appears immediately. A few seconds later a house, shop, or factory opens and its counter increases.

The western interstate carries through traffic in both directions. Its diamond interchange leads to a permanent 36-metre access road. Extend that road or cross it to connect city streets. Visiting vehicles follow connected streets, turn back, and return to the highway. Fully serviced buildings attract trips to their frontage.

## City utilities

Place a power plant (5), water works (6), and sewage treatment works (7) on vacant roadside lots. Roads carry all three services through connected intersections. Separate street networks have separate supplies.

A plant produces 16 power units. A well and a treatment works each need one power unit to operate and each provides 12 units of its service. Facilities receive power first. Homes need one unit of each service, shops two, and factories three. Completed lots receive their full requirement for each service in zoning order while capacity is available.

The utilities panel shows units served, demanded, and available at full output from online facilities. Select a utility to see green borders on supplied buildings and red borders on buildings missing that service. Hover a completed lot with a zoning or utility tool to inspect its status. Undoing a connection or facility recalculates service immediately.

## Run in Unity

Open the repository folder with Unity **6000.0.62f1**. Open `Assets/Scenes/Coast.unity` and press **Play**. The project uses the built-in render pipeline.

## Playtest controls

| Action | Control |
| --- | --- |
| Pan | WASD, arrow keys, or hold and drag the middle mouse button |
| Zoom toward the pointer | Mouse wheel |
| Zoom at the center of the view | + or Ã¢Ë†â€™ |
| Select a tool | Click its toolbar button, or press 1 for roads, 2 for residential, 3 for business, 4 for industrial, and 5–7 for utilities |
| Place a road | With the road tool, left-click a start point and an end point within the survey grid |
| Zone a building | With a zoning tool, left-click an outlined lot on either side of a road |
| Cancel the preview | Escape or right-click |
| Undo the last road or zoning action | Z or the Undo button |

Each grid interval is four metres. Roadside lots follow the street angle. Roads can cross unzoned frontage. Once a lot is zoned, its land is reserved for its building. The map resets when the play session ends.

## Windows build

Choose **City Foundry Ã¢â€ â€™ Build Windows playtest** in the Unity Editor. Launch `Builds/Windows/City Foundry.exe`, keeping the files in the build folder together.
