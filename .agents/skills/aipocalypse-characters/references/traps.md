# Traps learned building characters

From the Goblins, the dog and the robots. Editor-wide traps (saving only what you wrote, captures, play mode) are in [EDITOR_GOTCHAS.md](../../../../docs/technicals/EDITOR_GOTCHAS.md); the kits save per asset.

- **Instantiating in the active scene dirties it.** Build models in a throwaway additive scene (`SidekickKit`, `BuildGoblin`) and preview through `PreviewRenderUtility.InstantiatePrefabInScene` (`CharacterKit.Snapshot`).
- **Unpack before restructuring.** A prefab instance's hierarchy can't change, so unpack it first: `DeoptimizeTransformHierarchy` silently does nothing on a connected instance.
- **Optimized hierarchies don't skin outside an updating Animator** (tools-unity-synty-characters §2, `optimizeHierarchy`).
- **Posing:** `AnimationClip.SampleAnimation` poses a humanoid instance in a preview scene; a PlayableGraph evaluated there didn't.
- **Root speed:** `ClipInfo.averageSpeed` is 0 when root motion is baked into the pose; take speeds from the vendor's documentation or an `[RM]` copy (tools-unity-synty-characters §4).
- **Holding a clip's last frame** (lying after a fall): `cycleOffset` with speed 0 is ignored on a non-looping clip, so the state shows its first frame. Use motion time (`timeParameterActive` on a float parameter left at 1), as the robots' `Lie_n` does.
- **Animator triggers wait:** a trigger set while no transition can take it (an act asked for while sitting) stays set and fires whenever one can, seconds later. Drop the request or `ResetTrigger` when the character settles (`Dog.Act`).
- **Root-motion clips played without root motion, and huge copied vendor clips:** when the Root bone is a clip's motion node, an Animator with root motion off drops its position and the body lands somewhere hard to predict; `Object.Instantiate` of an uncompressed FBX clip saves a key per bone and frame (a 10 s dog clip was 194 MB). How the dog solves both (a copy per state on one shared standing spot, `DogSetup.Reduce` thinning that keeps slopes, `DogClipCheck.Roots` / `Accuracy`): [DOGS.md → Vendor update](../../../../docs/technicals/DOGS.md#vendor-update-malbers-border-collie).
- **IDs:** `Object.GetInstanceID()` is obsolete (an error) in Unity 6.6. Seed per-instance randomness with `Random.Range`, or use `GetEntityId()`.
