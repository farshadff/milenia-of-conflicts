# Age of Conflicts — Blender

Open `RiverFordEnvironment.blend` for the wall, smaller rocks and two olive models, `RiverFordBoulderScans.blend` for the large rocks and their packed maps, and `RiverFordSoldiers.blend` for the Sasanian and Roman rigs. Unhide the two `LeavesLOD1` objects to edit the distant crowns in Blender. Run these commands from the project root to export the models for Unity.

    blender --background --python .\blender\scripts\build_ford_environment.py
    blender --background --python .\blender\scripts\build_ford_boulder_scans.py
    blender --background --python .\blender\scripts\build_ford_soldiers.py

The environment FBXs go to `unity/Assets/AgeOfConflicts/Art/Models`. The soldier FBXs go to `unity/Assets/AgeOfConflicts/Characters/Exports`. Unity applies the material and scenery setup when rebuilding Desert Battlefield. The [graphics roadmap](../docs/river-ford-graphics-roadmap.md) links to the wiki references and recent captures.

The soldier builder uses the checked-in face and eye subset in `references/ford_head_source.json`. Its source and CC0 license are recorded in the file. The boulder builder re-exports its textures from the saved Blender source.

Select either soldier rig in `RiverFordSoldiers.blend` and open the Nonlinear Animation editor to see its six actions. The Dopesheet Action Editor exposes the keys for ready, walk, wade, left turn, right turn and stop. The checked-in export script regenerates the source scene, including the actions in `scripts/ford_motion.py`. Export a hand-edited scene with **NLA Strips** enabled and **All Actions** disabled to keep the six clip names per rig.

## Original character study

From the project root, run:

    blender --background --python .\blender\scripts\build_character_studies.py

The script creates AgeOfConflictsCharacters.blend in this folder and exports one FBX per character into unity/Assets/AgeOfConflicts/Characters/Exports. Open the Unity project to import and view those exports.

The models are editable mesh-part blockouts with simple object-level idle motion in the Blender scene. The FBX exports are static meshes; these models are for proportion and silhouette work and are not rigged production characters yet. Reference images are read from ../wiki/assets/art, so the artwork is not duplicated here.

## Expanded wiki roster

The six later roster concepts have a separate editable Blender scene. From the project root, run:

    blender --background --python .\blender\scripts\build_roster_concepts.py

The script creates `RosterConcepts.blend`, a 4K lineup render, and standalone static FBX meshes for Bahram, Vardan, Piroz, Lucius, Diodoros, and Vibius under `blender/exports/RosterConcepts`. The models use the matching wiki concept art as design references. Their Blender meshes and materials remain editable; the FBXs are static and intended for visual prototyping rather than rigged animation.
