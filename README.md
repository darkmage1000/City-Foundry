# City Foundry

A Unity city-building game. The first playtest is a coastal sandbox for drawing straight, grid-snapped roads.

## Run in Unity

Open the repository folder with Unity **6000.0.62f1**. Open `Assets/Scenes/Coast.unity` and press **Play**. The project uses the built-in render pipeline.

## Playtest controls

| Action | Control |
| --- | --- |
| Pan | WASD, arrow keys, or hold and drag the middle mouse button |
| Zoom toward the pointer | Mouse wheel |
| Zoom at the center of the view | + or − |
| Place a road | Left-click a start point and an end point within the survey grid |
| Cancel the preview | Escape or right-click |
| Undo the last road | Z or the Undo button |

Each grid interval is four metres. Roads and the length counter reset when the play session ends.

## Windows build

Choose **City Foundry → Build Windows playtest** in the Unity Editor. Launch `Builds/Windows/City Foundry.exe`, keeping the files in the build folder together.
