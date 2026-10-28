# THORBA: map handoff

THORBA is a bomb-defusal map for a CS-style game: an abandoned Middle-Eastern city with two bomb sites, A and B. This package holds the finished map scene with everything it needs, except two free Asset Store packs you download yourself.

Made in **Unity 6000.6.6f1** with **URP 17.6**. Test-imported into a fresh Unity 6 URP project: see *Tested* at the end.

## 1. Import

1. Use a Unity 6 project with URP.
2. **First**, download and import two free packs from the Unity Asset Store. Keep their default folders.

   | Pack | Publisher | Folder | Parts the map uses |
   |---|---|---|---|
   | **Pipes FREE Collection** | DEXSOFT | `Assets/Pipes` | `Prefabs`, `Source` |
   | **RPG/FPS Game Assets for PC/Mobile (Industrial Set)** | Dmitrii Kutsenko | `Assets/RPG_FPS_game_assets_industrial` | `Containers/Cargo_container_v1`, `Dumpsters/Dumpsters_v1`, `Other_props/Conditioners/Conditioner_v1` |

   You can untick everything else in those packs when you import.
   Import them before opening the map: a scene opened (and saved) with those packs missing loses those props.
3. Import `Thorba_Map.unitypackage` (Assets → Import Package → Custom Package).
4. Open `Assets/Thorba/Thorba.unity`.

**Keep** `Assets/Thorba/Editor/ThorbaModelImport.cs` and `ThorbaTextureImport.cs`. They set the import settings of the map's models and textures. They also turn round some facade panels in `Thorba_Kit.fbx` that were modelled facing into the wall; without them, windows and doors show the wall behind. You can move the `Thorba` folder, but keep its `Models` and `Props` subfolder names.

## 2. What is in the scene

**Scale and axes:** 1 unit = 1 m, Y up.
- Every route and ledge was checked with a player capsule 0.8 m wide and 1.83 m tall, stepping 0.45 m and walking slopes up to 45°.
- With a smaller step or slope limit, a few stairs and ramps may need a look.

| Object | What it is | In your game |
|---|---|---|
| `Directional Light` | The sun: a Mixed light (baked bounce light, real-time soft shadows) | Keep |
| `THORBA` | The map | Keep |
| `THORBA/Greybox` | **The collision** (72 colliders, see below) | Keep |
| `THORBA/Gameplay` | Spawns, bomb sites and callouts (see below) | Hook into your own systems |
| `THORBA/WalkTest` | Our walk-test player: `ThorbaWalker`, `CharacterController` and a camera | Delete; use your player |
| `WalkthroughCamera` | A fly-through camera for videos | Delete or disable |
| Everything else under `THORBA` | Visual dressing only: facades, props, kerbs, steps, decals, vegetation | Keep |

**Collision.** Visual = collision: the collision follows what you see.
- **Colliders:** only `THORBA/Greybox` collides:
  - 28 floor slabs (`FL_*`), which also render as the ground;
  - the building mass (`MASS_City`);
  - 38 cover boxes (`PR_*`);
  - 5 passage roofs (`RF_*`).
- **Cover boxes:** all 38 are invisible, with a dressed model (crates, cars, carts, stalls) filling the same space.
- **Everything else** is visual only and has no colliders: props, steps, kerbs and facade pieces.
- **Below 2.3 m**, nothing sticks out more than a few cm from a wall or a cover box, so the colliders match what you see.

**Gameplay.** Under `THORBA/Gameplay`:
- **Spawn points:** `Spawn_T_1` to `5` and `Spawn_CT_6` to `10` (`ThorbaSpawnPoint`). The `team` field is T or CT, and the object's forward axis (+Z) is the facing at round start.
- **Bomb sites:** `BombSite_A` and `BombSite_B` (`ThorbaBombSite`). Each has a trigger `BoxCollider` and a `Contains(worldPoint)` method for your plant logic.
- **Callouts:** `Callouts` (`ThorbaCallouts`). `GetCallout(position)` returns the place name for the HUD, such as "Rampart Road". Where zones overlap, the smallest wins.
- **Using your own classes:** read the positions and zones from these and delete the scripts.
- **Map images:** `thorba_topdown.svg` and `thorba_tactical.svg`, next to this package, show the layout with its callouts and routes (open them in a browser). Map x is Unity X, and map y is Unity Z.

## 3. Look and lighting

- **Lighting:**
  - Baked lightmaps (2), light probes, one reflection probe and 15 baked point lights in the interiors, with the settings in `Thorba.lighting`.
  - **In a Unity 6 older than 6000.6**, the baked lighting file can't be read (it was saved by a newer editor). The map then has only the real-time sun: dark interiors and no bounce light. Click **Generate Lighting** once in Window → Rendering → Lighting.
  - If the lighting looks blotchy or wrong after import in any other version, do the same.
  - Lightmap UVs are made on import, so a different Unity version can unwrap them slightly differently.
- **Sky and fog:** a custom skybox (`TH_Sky`, shader `Thorba/Sky`) and warm distance fog, both set in the scene's Lighting settings.
- **Post-processing:** a global Volume with `TH_PostFX` (bloom, tonemapping, white balance, vignette, colour adjustments). Turn on **Post Processing** on your camera to see it.
- **Our URP settings:**
  - HDR on, shadow distance 60 m with 4 cascades.
  - The renderer has a **Screen Space Ambient Occlusion** feature. Add it to your URP renderer for the same look (optional).
- **Materials:** the map's materials (`Assets/Thorba/Materials`) are already URP. Don't run the Render Pipeline Converter on `Assets/Thorba`.
  - The map uses no material from the two packs, only their meshes and textures. So nothing needs converting there either, even though some of the packs' own materials are built-in.

## 4. Performance (not yet tuned for phones)

The whole map, everything on, is about:
- 383k triangles in 1,134 renderers;
- 86 materials;
- 181 textures, 105 of them 2K or larger.

A mobile pass is planned but not done. For phones, start by setting the Android max texture size to 1024 on the big textures.

## 5. Licences

- **Our work** (layout, models, textures, materials and scripts in `Assets/Thorba`): yours to use in your game.
- **Poly Haven** textures and props: CC0, free for anything.
- **BlenderKit models** (the van, the car and the tyre stacks): Royalty Free. Fine inside your game; please don't re-share the raw files.
- **The two Asset Store packs:** under the Asset Store licence, which is why you download them yourself.

## Tested

Both tests used a fresh project from Unity's own URP template. The two packs came from the Asset Store, then this package was imported, in the order above.
- **Unity 6000.6.6f1:**
  - Nothing is missing: no scripts, prefabs, meshes, materials or textures.
  - Nothing renders pink.
  - All 1,134 renderers and 75 colliders are there.
  - The baked lighting loads: 2 lightmaps and 2,075 light probes.
  - The facade panels face out.
  - `preview_fresh_import.jpg`, next to this package, shows six views from that test.
- **Unity 6000.4.11f1:** the same, except the baked lighting (see section 3). Generate Lighting took 34 seconds and brought it back.

The import itself takes about a minute.
