# City Foundry

A Unity city-building game. Lay a street on the coastal survey grid, choose **Residential**, **Business**, or **Industrial**, and click an outlined roadside lot. A foundation appears immediately. A few seconds later a house, shop, or factory opens and its counter increases.

The western interstate carries through traffic in both directions. Its diamond interchange leads to a permanent 36-metre access road. Extend that road or cross it to connect city streets. Visiting vehicles follow connected streets, turn back, and return to the highway. Completed buildings attract trips to their frontage.

## Run in Unity

Open the repository folder with Unity **6000.0.62f1**. Open `Assets/Scenes/Coast.unity` and press **Play**. The project uses the built-in render pipeline.

## Playtest controls

| Action | Control |
| --- | --- |
| Pan | WASD, arrow keys, or hold and drag the middle mouse button |
| Zoom toward the pointer | Mouse wheel |
| Zoom at the center of the view | + or Ã¢Ë†â€™ |
| Select a tool | Click its toolbar button, or press 1 for roads, 2 for residential, 3 for business, or 4 for industrial |
| Place a road | With the road tool, left-click a start point and an end point within the survey grid |
| Zone a building | With a zoning tool, left-click an outlined lot on either side of a road |
| Cancel the preview | Escape or right-click |
| Undo the last road or zoning action | Z or the Undo button |

Each grid interval is four metres. Roadside lots follow the street angle. Roads can cross unzoned frontage. Once a lot is zoned, its land is reserved for its building. The map resets when the play session ends.

## Windows build

Choose **City Foundry Ã¢â€ â€™ Build Windows playtest** in the Unity Editor. Launch `Builds/Windows/City Foundry.exe`, keeping the files in the build folder together.
