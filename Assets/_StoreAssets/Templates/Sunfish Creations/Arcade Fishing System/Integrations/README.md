# Arcade Fishing System – Third-Party Controller Integrations

📚 Ready-made integrations and the latest guides are online: [Integrations guide](https://sunfish-studios.gitbook.io/main/arcade-fishing-system/integrations/integrations)

This folder holds integrations for character controllers that are not made by Sunfish Creations (for example Unity Starter Assets). Support for the Sunfish character controller lives in `Scripts/Sunfish Controller`. It also works as a reference implementation.

The core assembly `SunfishCreations.Fishing` has no controller references. It reaches the character only through `FishingCharacterBridge` (`Scripts/Character/FishingCharacterBridge.cs`).

## Adding a controller

1. Create a folder `Integrations/<Controller Name>/Scripts` with its own asmdef. Reference `SunfishCreations.Fishing`, `SunfishCreations.Common` and the controller's assembly.
2. Subclass `FishingCharacterBridge` and add it anywhere under the character root, next to the fishing components (`FishingSession`, `FishingCaster`, `FishCatchPresenter`, ...).
3. Implement the abstract members:
   - **Session**
     - `TryBeginFishing` enters an exclusive state that blocks movement, jumping, interaction and item dropping.
     - `EndFishing` leaves that state.
     - Call `FishingSession.NotifyFishingEnded()` whenever the state ends, including when the controller ends it on its own.
   - **Animation**
     - `SetFishingAnimation`, `SetLocomotionAnimation`, `SetAnimationStatus`, `SetAnimationTrigger` and `ResetAnimationTrigger`.
   - **Input**
     - `UsePressed` and `UseReleased` (the main action button).
     - `MoveInput`.
   - **Movement**
     - `CurrentSpeed`.
   - **Hands and equipment**
     - `LeftHand` and `HasEquippedItem`.
     - `ItemEquipped` and `EquippedItemDropped`.
     - `TryHoldSpawnedRod`, which parents a spawned rod to the hand.
4. Override the virtual members when the defaults don't fit:
   - `SetAimFacing` turns the body with the camera while aiming. The default does nothing.
   - `FaceDirection` rotates the root and its Rigidbody by default.
   - `SetBodyLocked` makes the root Rigidbody kinematic by default. Override it for `CharacterController` based characters.
   - `GetItemHolder` returns the hand socket the rod is parented to in each hand. The default is the left hand bone.
   - `TryGetGripPose` gives the rod pose under that holder while reeling. With the Sunfish character controller, the rod's `ItemGripPoint` is aligned to the `HandSocket`, so it works on any humanoid.
   - `SetGameplayInputBlocked` blocks input and releases the cursor while the tutorial is open.
5. If the controller has an item system, forward its equip, use and drop calls to `FishingRod`:
   - `NotifyEquipped`
   - `BeginUse`, `EndUse` and `CancelUse`
   - `NotifyDropped`

   See `SunfishFishingRodItem` for an example.

## Controllers without an animated body

A first person controller with no body or Animator, like the Starter Assets `PlayerCapsule`, can't play the fishing states. Their animator behaviours are what release and retract the bobber and despawn the caught fish. Use the `FishingViewmodel` component from the [Starter Assets integration](https://sunfish-studios.gitbook.io/main/arcade-fishing-system/integrations/integrations) (a separate download) instead:

- Place it on a pivot under the camera, with the rod `HandSocket` as a child.
- Forward the bridge's animation calls to it.

It moves the rod through one pose per fishing state and fires those events on timers. See `StarterAssetsFirstPersonFishingBridge` in that integration.

## Animator contract

The fishing states live in their own **Fishing** layer, so the character's base layers are never touched. To install it, right-click the character's Animator Controller in the Project window and pick **Sunfish Creations > Install Fishing Layer**.

- The layer is copied from `Animations/Fishing Layer Template.controller`. Edit fishing states there, then run the tool again on each controller. Running it again replaces the installed layer.
- The layer is full body, set to Override with weight 1. Its default `Empty` state lets the base layer show through until a fishing state plays.

The installer adds these parameters when they are missing:

- `StateID` (int): the fishing state id, written by `SetFishingAnimation`. Locomotion is written by `SetLocomotionAnimation`.
- `StateStatus` (int): the values in `FishingAnimationStatus`.
- `FishingCast` (trigger): plays the cast. Fishing never plays the controller's own use animation. The rod withdraws the generic `UseItem` trigger when it is used.
- The blend tree parameters of the fishing states (`HorizontalRaw`, `VerticalRaw`, `Speed`).

The fishing animator behaviours (`FishingBobberTriggerBehaviour`, `FishingHandIKBehaviour`, `FishingRodBendBehaviour` and `FishingFishDespawnBehaviour`) find their targets under the animator's root. The character must therefore be the root of its hierarchy.
