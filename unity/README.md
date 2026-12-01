# Age of Conflicts - Unity

Unity project created with Unity 6000.6.6f1. It includes a playable top-down strategy prototype and a separate character workshop.

## Open the strategy scene

1. In Unity Hub, add this `unity` folder as a project.
2. Open `Assets/AgeOfConflicts/Scenes/DesertBattlefield.unity`.
3. Press Play to enter the 64 × 64 m river battlefield with two Sasanian and two Roman soldiers.
4. Select a soldier with the left mouse button and right-click the ground to move them. Pan with WASD, arrow keys, or the screen edges; zoom with the mouse wheel.

To regenerate the scene, use **Age of Conflicts > Build Desert Battlefield** in the Unity menu. The scene is also first in the build scene list. Open `CharacterWorkshop.unity` for a close-up model preview. To capture the opening frame, open the battlefield in Edit Mode and use **Age of Conflicts > Capture River Ford Comparison**.

## River and ford

The channel is carved into the battlefield mesh and reaches 1.5 m deep. The water has 0.6 m/s flowing ripples, scene refraction, depth based color, and foam around shoreline rocks. The pale gravel shelf at the center is 0.30 m below the surface. Soldiers can wade through up to 0.38 m. Cross-bank orders use separate paths across the 4.8 m ford.

## Models and animation

The four soldiers use two Blender rigs with fitted faces, layered armor, cloth and faction shields. Unity blends the imported ready, walk, wade, turn and stop actions with gait measured from travel distance. It places boots against the terrain and uses foot contacts for dust and water ripples. Selection rings follow the land and water surface. The [graphics roadmap](../docs/river-ford-graphics-roadmap.md) tracks remaining material and performance work.

## Blender handoff

The [Blender workspace](../blender/README.md) contains the editable environment and soldier sources and the FBX export commands. Unity imports the exports automatically.
