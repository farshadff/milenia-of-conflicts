# River Ford graphics roadmap

Build the wiki's River Ford illustration as a playable, detailed 3D scene in Unity. Model the objects that define the shot in Blender, use materials with convincing surface relief, and compose and light the result in Unity. The clearest quality jump will come from a tighter camera, a visible bed under the water, rock and vegetation clusters, the sandstone wall, and soldiers with the proportions and armor of the concept sheets.

## The shot to match

Use [frontier-ford.png](../wiki/assets/art/frontier-ford.png) as the master for the 1961 × 802 opening shot. Use the [river](../wiki/assets/art/river.png), [water](../wiki/assets/art/water.png), [stones](../wiki/assets/art/stones.png), [wall](../wiki/assets/art/wall.png) and [olive tree](../wiki/assets/art/olive-tree.png) studies when building assets that need to hold up closer. The [Sasanian](../wiki/assets/art/sasanian-model.png) and [Roman](../wiki/assets/art/roman-model.png) turnarounds determine the kit and proportions. The [roster](../wiki/soldiers.html) defines the four characters and their faction variants.

The fixed opening shot should match the reference in framing, silhouettes, relative size, light direction and perceived level of detail. Compare the playable scene at a matching camera angle and compare other angles against the turnarounds and material studies. The quality target applies while the camera pans, the water moves, and units cross the ford.

| Feature | What to match in the opening frame |
| --- | --- |
| Camera and river | A slightly elevated three-quarter camera. The dark blue-green channel enters upper left and leaves lower right. Both banks fill the frame and the gravel shelf connects them near the center. |
| Soldiers | Two teal figures with round sunburst shields and tall spears at lower left. Two red figures with tall shields and steel helmets at upper right. Keep each body and its long shadow readable at the opening zoom. |
| Terrain | Warm ochre dirt, a lighter worn path, darker wet ground and pebbles visible through turquoise shallows. Large sandstone rocks anchor the crossing, with irregular empty stretches between clusters. |
| Scenery | A short wall on the far bank set back from the route. Twisted olive trunks, exposed roots and irregular silver-green crowns frame the sides. Dry scrub and yellow flowers punctuate the banks. |
| Light | Late afternoon sun from the upper right of the image, warm lit faces, cooler shaded sides, directional highlights on metal and broken white foam at rock and bank contacts. |

The prototype has a 64 × 64 m playable footprint, water depth, one ford, selection, movement and camera controls. The baseline render shows flat color across most of the sand, small scattered rocks, a broad foam strip, empty terrain beyond the banks, and missing soldiers in the capture. The Blender source contains two static character blockouts. The wall, olive crowns, realistic surface maps and high detail soldier meshes are the main production gaps. [Original prototype capture](../river_preview_temp.png)

## Which app to use

| App | Use it for |
| --- | --- |
| **Blender 5.3** | Model the sandstone wall, bank rocks, olive trees, scrub and both soldier kits. Sculpt larger forms, retopologize for the game, unwrap UVs, bake normals and occlusion, rig the soldiers and make animation clips. Keep editable scenes in the Blender folder and export FBX to Unity. [Blender FBX documentation](https://docs.blender.org/manual/en/5.0/addons/import_export/scene_fbx.html) |
| **Unity 6.6** | Assemble the playable scene, define the ford and obstacle footprints, import models, assign materials, place and light the assets, set the camera, shade water, play animation clips and profile the build. |
| **Krita, optional** | Draw tunic embroidery, shield motifs, tint masks, leaf masks and hand-painted decals. Blender's texture painting and baking tools cover an initial pass. |
| **Poly Haven, asset library** | Start with CC0 scans for dirt, gravel, sandstone and bark. Adjust scale, color and placement to fit the concept. Save the source URL and map names. [Poly Haven license](https://polyhaven.com/license) |

Use linear lighting and physically based materials. The current project uses Unity's Built-In pipeline with custom terrain and water shaders. It can support the first visual comparison. Use Universal Render Pipeline (URP) for the production target on the Intel UHD development computer. Port the terrain and water shaders in a backed up copy first, then bring over the tuned assets and lighting. URP supplies scene depth and scene color for water effects as well as ambient occlusion and grading options. Consider HDRP if the target changes to a high-end desktop and a profiled comparison justifies the switch. [Unity 6.6 render pipeline comparison](https://docs.unity.com/en-us/engine/6000.6/manual/render-pipelines/choose-a-render-pipeline/feature-comparison)

## Production order

### 1. Lock a comparison camera and make the baseline render reliably

**Unity.** Match the master aspect ratio and keep the starting camera, water level and sun angle repeatable. Use a closer opening preset for the four soldiers, then tune pan and zoom for play. Extend the visible scenery beyond the playable bounds so the terrain edge stays out of the shot. Check the world scale and mesh bounds of imported soldiers before assessing their art. Capture the same starting composition after each pass.

**Ready when** the opening frame covers both approaches, the crossing and all four soldier positions. The Game view draws the terrain and units consistently and the shot has roughly the same landmark positions as the reference.

### 2. Build the bank and river as one material system

**Blender and Unity.** Give the banks broad height variation and preserve the 0.30 m shallow shelf, 0.38 m wading limit and the crossing collider and paths. Blend dry dirt, worn ochre track, damp soil and pale gravel by authored masks, depth and scale. Make the material variation large enough to read at camera distance. Add modeled gravel at the edges of the crossing where it changes the silhouette.

**Unity shaders and particles.** Use dark teal for the main channel and clear green-blue for the shallows. Use depth for absorption and contact foam. Animate ripples, narrow glints and caustics. Limit refraction near the shoreline and geometry to avoid dragging dry ground into the water. Use the feet and water depth to place ripples in the ford and dust on dry ground. The Built-In implementation copies opaque scene color before transparencies. Preserve the same depth and color checks when evaluating URP. [Unity render command order](https://docs.unity.com/en-us/engine/6000.0/manual/render-pipelines/built-in-render-pipeline/graphics-command-buffers/order)

**Ready when** the ford reads as one pale, connected route. The bed is visible in the shallows, deep water reads darker and wider, and white foam appears in broken lines at actual contacts.

### 3. Model and place the scenery that defines the reference

| Asset | Blender deliverable | Unity work |
| --- | --- | --- |
| Sandstone rocks and wet pebbles | Four broad, fractured rock silhouettes and three smaller rounded stones. Give them consistent texture scale. Add worn edges and fine crevices in the normal map. | Set half-buried clusters at both banks. Use darker, smoother material near water. Put pebbles in the shallow bed and leave the route open. |
| Crenellated wall | Model staggered stone courses, joints, chipped bevels, pale caps and a narrow darker trim. Put the pivot at ground level. | Place one short assembled wall. Use the master shot for visible height and width and the [wall study](../wiki/wall.html) for construction details. Add a simple obstacle footprint clear of the Roman approach. |
| Olive trees and brush | Make crooked split trunks with roots and branching limbs. Build irregular crowns of pointed leaves with visible gaps, two crown shapes, and cheaper distant meshes. Make dry grass, shrubs and mustard flowers as a small reusable set. | Match the reference trees along the frame edges before scattering background plants. Use warm highlights, cool green undersides and subtle wind. Preserve clear sight lines to both pairs. |

**Ready when** a still with the units hidden is recognizable as the wiki's River Ford. At the closest camera setting, bark, sandstone, gravel and plants each have distinct surface and silhouette detail.

### 4. Replace the blockouts with production soldiers

**Blender.** Start with two shared anatomically proportioned bodies and kits. Give the Sasanian soldier a teal draped mantle, tall crested helmet, layered lamellar armor, embroidered trim, long spear and a bronze sunburst on a round shield. Give the Roman soldier steel armor, wine red fabric, a tall red shield with gold markings and the short sword silhouette from the sheet. Make variations in face, shield wear and cloth tint for Ardashir, Mihrak, Marcellus and Cassian, while retaining the shared silhouettes.

Sculpt folds and armor surfaces at high resolution, build lighter meshes with clean joints, and bake those details into UV mapped textures. Keep silhouette features such as the shield rim, plume and cloak hem in geometry. Use normal maps for stitches, engraved bands and small leather wrinkles. Export normals, tangents, pivots and rigged meshes. Keep normal and mask data linear and color textures in sRGB.

**Unity.** Build two master prefabs with shared materials and four named variants. Review the front, rear and equipped poses in the workshop and in the battlefield. Tune roughness so cloth stays matte and aged metal catches directional highlights.

**Ready when** both factions read by silhouette and color at the opening and farthest playable zoom. At the nearest zoom, draped cloth, helmets, hands, armor layers and shields hold up beside the turnarounds.

### 5. Bring the scene to life

**Blender.** Rig the soldiers and animate ready stance, idle variants, walk, turn and stop, and a deliberate wade cycle. Add light secondary motion to fabric and crests.

**Unity.** Blend the motion by measured speed and water depth, keep feet grounded and sync footsteps, ripples, wakes and dust to the gait. Preserve command response, selection visibility and the shallow crossing. Author specialized battle animations when the corresponding mechanics are implemented.

**Ready when** players can select and move each soldier across the ford, the model turns into motion without visible sliding, and effects stay where the foot lands.

### 6. Light, grade and establish the performance tiers

**Unity.** Match the sun using the shadows in the concept before adjusting material colors. Add sky fill and contact occlusion for crevices and exposed roots. Use reflection probes for metal and water. Tune anti-aliasing and a restrained color grade so warm land, deep teal water and red and teal uniforms stay distinct.

Start with 1K maps for small shared surfaces and 2K for the wall and hero character atlases as needed. Set levels of detail for rocks, trees and characters, keep grass and small props batched or instanced, and monitor the depth and transparent passes over the river. Profile a Windows player with all four units moving while panning and zooming. Use 30 fps at 1080p as a starting target on the current Intel UHD machine, and set the higher tier after measuring on a discrete GPU.

Use the budgets as profiling starting points. Aim to pack each soldier's material slots into 2–4 atlases, and budget geometry for details that change the silhouette. Each olive model has a full crown and a lower-density mesh for distant zoom. Keep foliage and contact shadows on the close model, and divide small vegetation by bank and distance along the river so Unity can reject off-camera patches.

**Ready when** the fixed shot meets the visual targets below and the player runs smoothly at the chosen quality level. Record device, resolution, frame time and setting for each profile.

## How to call it finished

1. Capture the opening shot in Unity at 1961 × 802. Compare it beside the master at the same size. Check the diagonal channel, center shelf, four soldier positions, wall and framing trees. As a first guide, bring the center of each primary landmark within about 5% of frame width or height and check silhouettes at full size.
2. Compare 1:1 crops of the ford, a rocky bank, the wall and tree, both soldier pairs and their shadows. Compare material values, edges, shadow direction and length, and detail at similar scales. Give moving water and olive crowns a separate video pass.
3. Compare at opening, near and far zoom. Pan along both banks and move all four soldiers, including across the ford. Check for missing meshes, terrain edges, water halos, flickering foliage, foot sliding, scenery intersections and obscured selection indicators.
4. Save the accepted Unity capture and quality settings with the roadmap. Keep the cameras, scene sources, assets, textures and prefab hierarchy editable so the shot is reproducible.

## Build and review from the workspace

The playable scene is [DesertBattlefield.unity](../unity/Assets/AgeOfConflicts/Scenes/DesertBattlefield.unity) and the close-up scene is [CharacterWorkshop.unity](../unity/Assets/AgeOfConflicts/Scenes/CharacterWorkshop.unity). Open the Unity folder in Unity Hub. Use **Age of Conflicts > Build Desert Battlefield** to regenerate the scripted scene, then open the Game view or press Play. The [Unity README](../unity/README.md) describes the controls and ford dimensions.

1. Open [RiverFordEnvironment.blend](../blender/RiverFordEnvironment.blend) for the wall, original rock shapes and two olive trees with close and distant crown meshes. Open [RiverFordBoulderScans.blend](../blender/RiverFordBoulderScans.blend) for the larger bank rocks and their packed maps. Open [RiverFordSoldiers.blend](../blender/RiverFordSoldiers.blend) for the shared soldier rigs and editable kit meshes. The [Blender README](../blender/README.md) has the export commands.
2. After importing FBX or texture updates, rebuild Desert Battlefield. Use **Age of Conflicts > Build Character Workshop** to put the same two kits on the display plinth.
3. Open the saved battlefield in Edit Mode and choose **Age of Conflicts > Capture River Ford Comparison** for a repeatable 1961 × 802 capture. Preserve the alignment of render meshes and gameplay footprints when exporting an update.

## Current art pass

The battlefield uses the fixed overhead composition in Unity's Built-In pipeline. The Blender set includes two olive trees with exposed roots, irregular bark ridges, branching leaf sprays and fruit. Unity uses the same terrain mask to place modeled ground cover and blend the dry grass texture around the approaches. The wall has staggered blocks, chipped edges, two terracotta trim courses and split capstones.

Sandstone outcrops and gravel bars break up the channel upstream and on both banks. The ramp into the ford is gentler on the upstream side. Clusters of submerged cobbles and two drifting layers of refracted light break up the bed. The water gathers foam at rock contacts.

The soldiers have fitted faces, modeled beards, curved shields, beveled lamellar plates and deeper cloak folds. The Romans have leather waist strips and a diagonal belt. Each Blender rig has six editable actions for ready, walk, wade, left turn, right turn and stop. Unity blends them by travel distance and depth, places boots on the terrain, and puts dust or ripples at foot contact. The cloak weights and crest bones carry secondary motion.

| Review | Image |
| --- | --- |
| Wiki target | [Master shot](../wiki/assets/art/frontier-ford.png) |
| Original Unity state | [Prototype capture](../river_preview_temp.png) |
| Current Unity state | [Editor capture at the reference aspect ratio](art-review/river-ford-unity.jpg) |
| Running Windows player | [Opening camera](art-review/river-ford-play.jpg) and [mid crossing](art-review/river-ford-wading.jpg) |
| Alternate zooms | [Near view](art-review/river-ford-near-review.jpg) and [far view](art-review/river-ford-far-review.jpg) |
| Current soldier kits | [Workshop capture](art-review/river-ford-workshop.jpg) |

| Comparison at 1961 × 802 | What the two frames show |
| --- | --- |
| River and crossing | The diagonal channel, upstream boulders and pale ford sit in the same parts of the frame. The wiki has more rocks visible below the surface and finer variation in the water around them. |
| Wall and banks | The chipped caps and terracotta trim are readable on the far bank. The wiki has thicker clumps around the stonework and darker shaded pockets inside the olive crowns. |
| Soldier pairs | Each faction's shields and equipment are readable at the opening distance. The wiki's skin, cloth folds and armor have finer surface detail, especially in the close-up studies. |

The standalone Windows player rendered the opening shot at 1961 × 802, accepted routes for all four units and recorded each unit wading and reaching the opposite bank. The wading capture shows selection rings on top of the water. The far view confirms the terrain fills the frame at the sampled camera position. The review issued move orders through the game's unit controls in code. Continuous presentation timing remains open. [Play review record](art-review/play-review.txt)

An offscreen 1080p diagnostic on Intel UHD Graphics used Ultra settings and 2× MSAA. Across 80 synchronized camera renders during movement, the current build measured 22.3 ms at the median and 25.1 ms at the 95th percentile. The preceding rehearsal measured 22.4 ms and 36.1 ms, respectively. The diagnostic includes a GPU readback. Measure presented frames during continuous play to verify the 33.3 ms budget for 30 fps. [Render cost record](art-review/render-cost.txt)

At close zoom, refine the olive interiors, the ground cover and the soldiers' texture bakes. Compare the render pipelines and measure the performance tiers during presented gameplay.

### Source textures in the Unity project

The textures used for color, tangent normals, occlusion, roughness and metal in the Art/Textures folder come from these CC0 sources. The original sculpted and procedural meshes live in this workspace.

| Ground or prop | Source |
| --- | --- |
| Worn sand and track | [Sandy Gravel 02](https://polyhaven.com/a/sandy_gravel_02) |
| Ford and damp gravel | [Floor Pebbles 01](https://polyhaven.com/a/floor_pebbles_01) |
| Rocky patches on the banks | [Dry Ground Rocks](https://polyhaven.com/a/dry_ground_rocks) |
| Dry grass and leaf litter color and normal | [Withered Grass](https://polyhaven.com/a/withered_grass) |
| Smaller authored stones | [Rock Boulder Cracked](https://polyhaven.com/a/rock_boulder_cracked) |
| Large bank rocks and scans | [Namaqualand Boulder 03](https://polyhaven.com/a/namaqualand_boulder_03) and [Namaqualand Boulder 05](https://polyhaven.com/a/namaqualand_boulder_05) |
| Sandstone wall | [Sandstone Cracks](https://polyhaven.com/a/sandstone_cracks) |
| Bark variation | [Bark Willow 02](https://polyhaven.com/a/bark_willow_02) |

The visible head and eye topology is from the MPFB hm08 base mesh, fitted and tinted for this project. The extracted subset includes its source revision and license. [MPFB base mesh](https://github.com/makehumancommunity/mpfb2/blob/d9648f3257a0b9712281d466245f30d656250154/src/mpfb/data/3dobjs/base.obj) · [MakeHuman asset license](https://www.makehumancommunity.org/about/license.html)
