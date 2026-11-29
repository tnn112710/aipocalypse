# Recipes (Stylized Water 3 here)

Code shapes for building water from editor scripts, taken from `AgentScripts/Maps/WorldMap/WorldMapLayout.cs` ("WML"). Rules and gotchas: [../SKILL.md](../SKILL.md) §3 and [values-and-gotchas.md](values-and-gotchas.md) §6.

## 1. Flat body (lake, pond, pool in a building)

Mesh: generator flood fill (map-generation water.md §3), or for a rectangle `WaterMesh.Create(WaterMesh.Shape.Rectangle, size, vertexDistance)` (a square; scale the transform for a rectangle: UVs are world XZ when `_WorldSpaceUV` = 1). Save it as a mesh asset (prefabs and scenes need a persistent mesh). Write normals up, uv0 = local XZ and `Color` vertex colours with **G = −1** when the material has `_VertexColorTransparency 1` (all ours do).
```csharp
var wo = WaterObject.New(mat, meshAsset);                 // GO + MeshFilter/Renderer + WaterObject, layer Water, shadows off, Undo
wo.name = "Pool"; wo.transform.SetParent(parent, false);
wo.transform.position = new Vector3(cx, level, cz);       // Y = level: CPU queries and UnderwaterArea.Reset read it
foreach (var r in wo.GetComponentsInChildren<Renderer>()) r.sortingOrder = -10;   // ribbons and FX draw over it
```
Pool extras: the rim must be opaque geometry above the level; an `UnderwaterArea` (§4) if the camera can go under; `_Cull 0` on its material copy.

## 2. River or stream ribbon from code

WML `BuildRiverGroup` / `RiverSpline`. Order matters:
```csharp
// using RM = StylizedWater3.RiverModeler;  (namespace and class share the name)
var go = new GameObject(name); go.transform.SetParent(parent, false);       // identity: knots = world positions
var container = go.AddComponent<SplineContainer>();
container.Splines = knotLists.Select(k => RiverSpline(k, baseWidth)).ToList();  // replaces the default EMPTY spline
var m = go.AddComponent<RM.RiverModeler>();         // Reset(): default audio profile + River Foam VFX
m.material = riverMat; m.foamVFX = vfx; m.rebuildOnStart = false;
var s = m.settings;                                 // class holding structs: edit fields in place
s.geometry.baseWidth = 30f; s.geometry.minEdgeDistance = 2f; s.geometry.widthEdgeDistance = 2.5f;
s.output.maxSegmentLength = 100f; s.audio.enable = false; s.audio.profile = null;
int seg = Mathf.Max(2, Mathf.CeilToInt(Mathf.Round(longest / strip) * strip / Mathf.Max(s.output.maxSegmentLength, strip)));  // strip = clamp(minEdge, 0.1, maxSeg)
s.transparency.startGradientFalloff = startMetres / seg; s.transparency.endGradientFalloff = endMetres / seg;
m.SetSplineContainer(container);                    // LAST: from here every Spline.Changed rebuilds that spline
m.Rebuild();
for (int i = 0; i < m.rivers.Count; i++) if (m.rivers[i]) m.rivers[i].SetProperties(riverMat, i);  // first build leaves sortingOrder 0
```
`RiverSpline`: `new Spline(points(x, surfaceY, z), TangentMode.AutoSmooth, false)` (AutoSmooth tilts knots on slopes, which drives cascade foam), then a `SplineData<float4>` with `PathIndexUnit.Distance`, one point per knot at `ConvertIndexUnit(i, Knot, Distance)`, value `(fullWidth / baseWidth, 1, 1, 1)` (y = turbulence multiplier), stored with `SetFloat4Data(RM.RiverModeler.SCALE_DATA_KEY, data)`. One modeler = one material + one settings block: group splines by kind. To remove a river, delete the whole GameObject.

## 3. Draw order (water kinds and the waterfall)

| Renderer | Queue | sortingOrder | Set by |
| --- | --- | --- | --- |
| Flat sheets (still, pond, swamp) | 3000 | −10 | WML `BuildFlatWater` |
| River ribbon segments | 3002 (`Water_River`) | spline index (higher draws on top) | `SplineRiver.SetProperties` |
| River foam VFX | n/a | `queue − 3000 + 2 + spline index` | `RiverModeler.cs:357` |
| Waterfall sheet (Komorebi `Waterfall_1`, copy `Water_Waterfall`) | 3001 (`_QueueOffset` 1) | 0 | WML `WaterfallMaterial` |
| SW3 `Waterfall Impact Splashes`, BK `WaterSplash` mist | 3000 | **1** (to draw after the 3001 sheet) | WML `BuildWaterfall` |

Overlapping water double-tints (neither surface writes depth): cut outlines at mouths and fade one surface out over the other.

## 4. Underwater area per flat level

WML `BuildUnderwater` → `Area`:
```csharp
var go = new GameObject(name); go.layer = LayerMask.NameToLayer("Water");
go.transform.position = new Vector3(cx, level, cz);
var box = go.AddComponent<BoxCollider>();
var area = go.AddComponent<UnderwaterArea>();        // Reset(): box → 100×50×100, nearest WaterObject's material + level
box.isTrigger = true; box.size = new Vector3(w, 18f, d); box.center = new Vector3(0, -6f, 0);   // level −15 … level +3
area.boxCollider = box;
area.waterLevelSource = UnderwaterArea.WaterLevelSource.FixedValue; area.waterLevel = level;
area.waterMaterial = mat;                            // null → the area is ignored
area.shadingSettings ??= new UnderwaterArea.ShadingSettings(); area.shadingSettings.fogDensity = 0.25f;
area.FindShaders();                                  // editor-only lookup; serializes underwaterResources
```
One area = one flat level. River mode never renders underwater (shader `#undef`s it); under a flat-level river, add a flat sheet with a back-faces-only copy (`_Cull 1`, `Water_RiverUnderside`). Surfaces seen from below need `_Cull 0`. Sloped water gets no underwater (or a `Transform` level source moved per frame: not built). Author areas in the editor or in a prefab: at runtime `FindShaders()` returns null and `OnEnable` throws without resources.

## 5. Water height for gameplay

Only if the prompt asks. Built so far: spawning's `IWaterLevel` (`WaterBodies` for flat bodies, `RiverCourse` for rivers: splines sampled every 2 m with `SampleWidth`, no SW3 statics; SPAWNING.md). Reuse it before writing another query.

| Need | Use | Caveat |
| --- | --- | --- |
| Level of a flat body | its `WaterObject.transform.position.y` | **CPU `Gerstner.ComputeHeight` writes nothing when `_WAVES` is off** (`Gerstner.cs:43-46`): `AlignToWater`/`HeightQuerySystem.Interface` CPU mode return 0 on our wave-less water |
| Which body covers XZ | own body list + footprint test | `WaterObject.Find` = first AABB hit in registration order; includes river segments; AABBs cover dry land |
| River surface | `RiverModeler.FindNearestPointOnRiver(p, out point, …, sampleDistance)` | only inside a segment's mesh bounds; cost ≈ segment length / sampleDistance; width clamp samples near the spline start (bug, api.md §4) |
| Rendered surface incl. displacement | GPU `HeightQuerySystem.AsyncRequest` | ≤128 samples per request, ≥1 frame late, play mode main-camera-tagged camera only, 500 m range, −1000 on a miss |
| Camera underwater (post FX, UI) | `UnderwaterArea.GetFirstIntersecting(cam)` + `CameraSubmerged(cam)` | same test as the renderer |

River segment transforms sit at the curve centre: their Y is **not** a water level.
