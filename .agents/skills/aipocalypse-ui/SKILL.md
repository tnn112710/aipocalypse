---
name: aipocalypse-ui
description: UI in aipocalypse — uGUI only, passive widgets fed by presenters (PlayerHudView), InputService UI requests, ModalScreen pause, Layer Lab look, Saira fonts, CSV text. Use for HUD, menus, inventory screen, prompts, UI text, fonts, aspect ratios.
---

# UI (aipocalypse)

The entry point to `docs/technicals/UI.md` (long: read only the section for the widget you touch). Text rules: `LOCALIZATION.md`; script map: `CODE_STRUCTURE.md`. Where they disagree with this file, the docs win.

## Framework

- **uGUI + TextMeshPro only.** No UI Toolkit (`UIDocument`, UXML, USS) in the game. Ignore UI Toolkit advice from generic skills (`unity:ui-uitk`, the UI Toolkit parts of Antigravity's `create-ui`).
- **One HUD prefab:** `Assets/_Game/_Core/UI/Prefabs/HUD.prefab`, Screen Space Overlay, CanvasScaler 1920×1080 at match 0.5, a `SafeFrame` (inset 48 / 40 px) with corner anchors. New info goes under its region (UI.md → Canvas and scaling, "Region per corner"). Give anything that changes often its own nested Canvas.
- **HUD is not clickable:** its images aren't raycast targets and its canvas has no `GraphicRaycaster`. A clickable screen gets its own Canvas (override sorting), a `GraphicRaycaster` and an EventSystem active only while open.
- **Zero allocations per frame:** skip unchanged values, `TMP_Text.SetText("{0}", value)` with a cached format, no string building. A closed screen disables its Canvas (alpha 0 still batches every element).

## Code pattern

- **Widgets are passive** (`_Core/UI/Widgets/`: `StatBar`, `HotbarSlotView`, `ItemSlotView`, `InteractPromptView`, `ClockView`…): they show the values they're given and know no player, item, stat or event. Looks (sprites, colours, fonts) live in a `*Style` ScriptableObject in `Assets/_Game/Data/UI/`; size and anchors stay on the prefab. Widget prefabs: `_Core/UI/Prefabs/Widgets/`.
- **Presenters feed them** (`_Core/UI/Hud/`). Player data: derive from `PlayerHudView`, which is injected with `PlayerRegistry` and `ISubscriber<ActivePlayerChanged>`; override `Bind(IPlayer)` / `Unbind(IPlayer)` and read `Player` (an `IPlayer`, never the `Player` MonoBehaviour). Anything else: `[Inject]` the service or subscribe to its MessagePipe events (dispose on destroy). Poll continuous values in `LateUpdate`; use events for rare changes.
- **Injection:** `HudScope` (an `EntityScope`) on the HUD root injects every view from the scene's `GameLifetimeScope`, or the root scope. The HUD is standalone: it works without a player and through death. `MainMenu.unity` has its own `HudScope`.
- Adding a meter, widget or presenter: UI.md → Adding HUD info. List new scripts in CODE_STRUCTURE.md.

## Input, cursor, pause

- **Only `InputService`:** `RequestUI(owner)` / `ReleaseUI(owner)` turn the UI map on, the Player map off and free the cursor (requests stack; `IsUIRequested`). Never enable actions or set `Cursor.lockState` yourself. Point an EventSystem's `InputSystemUIInputModule` at the service's UI map with `InputService.ConfigureUiModule(module)` while the module's GameObject is inactive. Read presses through its properties (`UiConfirmPressed`, `UiCancelPressed`, `PausePressed`…); key captions come from `GetKeyLabel(...)` (allocates: call when shown, not per frame).
- **Pause only through `TimeService`:** `RequestPause(owner)` / `ReleasePause(owner)`, `IsPaused`. UI fades and tweens run on unscaled time.
- **Modal screens use `ModalScreen`** (`_Core/UI/ModalScreen.cs`, as `PauseMenu` and `InventoryScreen` do): `Bind(owner, eventSystem, input, time)`, `Open(pause)`, `Close()` (releases input and pause first); `OpenedThisFrame` keeps the opening key from closing it. Close on destroy too (scene loads).

## Look

- **Layer Lab GUI Pro – Survival Clean, sprites only:** the tintable white `*_Custom` sprites under `_StoreAssets/UI/Layer Lab/GUI Pro-SurvivalClean/ResourcesData/Sprites/Components/`. Never its prefabs, never its Oxanium fonts (no Vietnamese, two weights lack French accents). `AgentScripts/UI/LayerLabSetup.All` writes sprites and palette into the styles and re-skins the baked prefabs; change the palette there. Sprite roles: UI.md → Rules.
- Synty Interface Apocalypse HUD supplies icons, minimap and QTE art and the font source. Never use or nest Synty or Layer Lab prefabs (sample scripts, animators).
- **Fonts: Saira Condensed** through static TMP copies `Data/UI/Fonts/SairaHeader`, `SairaBold`, `SairaBody` (+ `_Underlay` presets), built by `AgentScripts/UI/FontSetup.All`. Static, because a dynamic atlas grows during Play and the editor saves it. Text with a new character → re-run `FontSetup.All` (`LocalizationTests` fails until then).
- **Themes:** HUD navy / cyan; menus brown with an orange highlight from `Data/UI/MenuStyle.asset` (`MenuButtonColors` applies it at runtime; `AgentScripts/UI/MenuTheme.Bake` refreshes the copies stored in prefabs).
- **StatBar shape:** `StatBar._shape` is a `Mask` on `Bar` that clips background, trail and fill to `StatBarStyle.ShapeSprite` (off when empty). Fill and Trail are always `Filled` images.

## Screen shapes

- The CanvasScaler keeps every 16:9 resolution identical. Fixed-size full-screen layouts (inventory, pause `Page` / `Slots`, main menu `Page` / `Slots`) carry `ShrinkToFit`: below 1920×1080 in either axis it scales the layout down uniformly and widens its rect; it never grows and runs in Play only. **A new full-screen layout of fixed panels gets one too.**
- Check at 1920×1080, 3440×1440 (21:9), 2560×1600 (16:10) and 1280×800 (Steam Deck).
- **Reading a size after a layout change:** a popup placed in the same frame (`ItemTooltipView`, `ItemContextMenu`) calls `LayoutRebuilder.ForceRebuildLayoutImmediate` first. In an async flow, `await layoutGroup.WaitForLayoutAsync(ct)` (or `MarkAndWaitForLayoutRebuildAsync`, uGUI 2.7) replaces "wait a frame, then read". Never `UniTask.Yield` / `DelayFrame` for layout.

## Text

- **No display text in code, prefabs or assets.** The CSVs in `Assets/_Game/Data/Localization/Csv/` (`UI`, `HUD`, `Items`, `Interaction`, `Creatures`) are the source of truth; never edit the tables in Unity. New row: `Key`, empty `Id`, English in `en`, `vi` / `fr` empty. Not Excel (it corrupts encoding and `Id`s).
- **Code-owned text:** `static readonly LocalizedString X = Loc.UI("key");` (`Loc.Hud`, `Loc.Items`, `Loc.Interaction`, `Loc.Creatures`), then `X.Text()` (cached per language) or `X.Format(...)` (allocates: events only). Data: a `[SerializeField] LocalizedString` field. Fixed labels: a `LocalizeStringEvent`, listed in `LocalizationKit.Labels`, bound by `LocalizationKit.ApplyLabels()`.
- Never `GetLocalizedString()` per frame. Text set once refreshes on `LanguageChanged`. Leave room for longer words and Vietnamese accents above capitals.

## Building and verifying

- UI is built by setup scripts in `AgentScripts/` (`Save/SaveSetup.Hud` / `.MainMenu`, `Inventory/InventorySetup`, `Hud/*Setup.Build`, `UI/*`; UI.md names the one per widget), run with `unity command script run --file <script> --entry <Class.Method>`. Change values in the script and re-run instead of hand-editing what it owns.
- After inventory layout changes run `InventorySetup.Bake` (or `BakeCurrent` right after leaving Play), so layout values are stored in HUD.prefab and WorldMap doesn't collect HUD overrides.
- **Captures:** overlay UI exists only in Play mode, so capture in Play (`Application.runInBackground = true`) with `capture game_view --output-path <path outside Assets>/ui.png`. The UI is laid out at the Game view's size and the image is scaled to `width` × `height`: set the Game view to the target resolution first and pass the same size, or the shot is stretched.
- Run the EditMode tests: `LocalizationTests` checks keys, labels and font glyphs.

## Traps

- A vendor or dynamic font asset gets rewritten by Play: use the static Saira copies.
- A HUD bar instance that overrides its RectTransform size stops following `StatBar.prefab` (revert the override).
- A 9-sliced sprite on a Fill / Trail stretches; an empty style sprite draws a flat rectangle.
- The HUD root CanvasGroup fades out on death and isn't interactable: a screen that must stay visible or clickable sets `ignoreParentGroups` (death screen, pause menu, inventory).
- Damage number colours live on the prefabs; tinting a pooled one at spawn sticks.
- A layout-driven value computed in the scene and not baked writes overrides onto the HUD instance in WorldMap.
