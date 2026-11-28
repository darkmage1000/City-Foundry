# City Foundry

A Unity city-building game. Lay a street on the coastal survey grid, switch to **Residential**, and click an outlined roadside lot. A foundation appears immediately and a house grows on it after a few seconds. The **Homes** counter tracks completed houses.

## Run in Unity

Open the repository folder with Unity **6000.0.62f1**. Open `Assets/Scenes/Coast.unity` and press **Play**. The project uses the built-in render pipeline.

## Playtest controls

| Action | Control |
| --- | --- |
| Pan | WASD, arrow keys, or hold and drag the middle mouse button |
| Zoom toward the pointer | Mouse wheel |
| Zoom at the center of the view | + or − |
| Select a tool | Click its toolbar button, or press 1 for roads and 2 for residential zoning |
| Place a road | With the road tool, left-click a start point and an end point within the survey grid |
| Zone a home | With the residential tool, left-click an outlined lot on either side of a road |
| Cancel the preview | Escape or right-click |
| Undo the last road or zoning action | Z or the Undo button |

Each grid interval is four metres. Roadside lots follow the street angle. Roads can cross unzoned frontage. Once a lot is zoned, its land is reserved for housing. The map resets when the play session ends.

## Windows build

Choose **City Foundry → Build Windows playtest** in the Unity Editor. Launch `Builds/Windows/City Foundry.exe`, keeping the files in the build folder together.
