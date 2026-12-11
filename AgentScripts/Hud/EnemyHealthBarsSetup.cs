using MB13.Aipocalypse.Core.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Builds the EnemyHealthBars node in HUD.prefab: full screen, its own canvas (bars move every frame without rebuilding the
// HUD's), under the loot markers; one inactive bar template (Back, Fill) that EnemyHealthBarsHud clones. The bar uses the
// player health bar's Layer Lab sprite (HealthBarStyle), with three rank pips over its left end (Pips: EnemyHealthBarsHud shows
// one per rank). Safe to re-run: the node is rebuilt. AddPips adds only the pips to the existing bar, keeping the view's tuning.
// Run: unity command script run --file AgentScripts/Hud/EnemyHealthBarsSetup.cs --entry EnemyHealthBarsSetup.Build (or .AddPips)
public static class EnemyHealthBarsSetup
{
    const string HudPath = "Assets/_Game/_Core/UI/Prefabs/HUD.prefab";
    const string HealthStylePath = "Assets/_Game/Data/UI/HealthBarStyle.asset";
    const string NodeName = "EnemyHealthBars";
    // Pixels at 1080p, close by (EnemyHealthBarsHud shrinks it with distance).
    static readonly Vector2 BarSize = new(110f, 12f);
    const float Border = 2f;

    public static string Build()
    {
        var style = AssetDatabase.LoadAssetAtPath<StatBarStyle>(HealthStylePath);
        GameObject hud = PrefabUtility.LoadPrefabContents(HudPath);
        try
        {
            Transform old = hud.transform.Find(NodeName);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            RectTransform node = Ui(NodeName, hud.transform);
            node.anchorMin = Vector2.zero;
            node.anchorMax = Vector2.one;
            node.offsetMin = node.offsetMax = Vector2.zero;
            Transform markers = hud.transform.Find("LootMarkers");
            node.SetSiblingIndex(markers != null ? markers.GetSiblingIndex() : hud.transform.childCount - 1);
            node.gameObject.AddComponent<Canvas>();

            RectTransform bar = Ui("Bar", node);
            bar.anchorMin = bar.anchorMax = Vector2.zero;
            bar.pivot = new Vector2(0.5f, 0f);
            bar.sizeDelta = BarSize;
            Image back = bar.gameObject.AddComponent<Image>();
            back.sprite = style != null ? style.BackgroundSprite : null;
            back.type = Image.Type.Sliced;
            back.color = new Color(0.047f, 0.094f, 0.157f, 0.85f);
            back.raycastTarget = false;
            RectTransform fillRect = Ui("Fill", bar);
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(Border, Border);
            fillRect.offsetMax = new Vector2(-Border, -Border);
            Image fill = fillRect.gameObject.AddComponent<Image>();
            fill.sprite = style != null ? style.FillSprite : null;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.raycastTarget = false;
            var shadow = bar.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            Pips(bar);
            bar.gameObject.SetActive(false);

            var view = node.gameObject.AddComponent<EnemyHealthBarsHud>();
            var so = new SerializedObject(view);
            so.FindProperty("_template").objectReferenceValue = bar;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(hud, HudPath, out bool saved);
            return saved ? $"{HudPath}: {NodeName} (bar {BarSize.x}x{BarSize.y} px)" : "failed to save " + HudPath;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(hud);
        }
    }

    public static string AddPips()
    {
        GameObject hud = PrefabUtility.LoadPrefabContents(HudPath);
        try
        {
            Transform bar = hud.transform.Find(NodeName + "/Bar");
            if (bar == null)
                return "no " + NodeName + "/Bar in " + HudPath + ": run Build";
            Pips((RectTransform)bar);
            PrefabUtility.SaveAsPrefabAsset(hud, HudPath, out bool saved);
            return saved ? $"{HudPath}: rank pips on {NodeName}/Bar" : "failed to save " + HudPath;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(hud);
        }
    }

    // Three small diamonds just above the bar's left end, rebuilt if there.
    static void Pips(RectTransform bar) => Pips(bar, new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(3f, 4f), PipSize);

    // Three diamonds in a row under `parent`, rebuilt if there (EnemyAwarenessSetup has its own copy: script run compiles one file).
    static void Pips(RectTransform parent, Vector2 anchor, Vector2 pivot, Vector2 position, float size)
    {
        Transform old = parent.Find("Pips");
        if (old != null)
            Object.DestroyImmediate(old.gameObject);
        float gap = size / 3f;
        RectTransform pips = Ui("Pips", parent);
        pips.anchorMin = pips.anchorMax = anchor;
        pips.pivot = pivot;
        pips.anchoredPosition = position;
        pips.sizeDelta = new Vector2(size * 3f + gap * 2f, size);
        for (int i = 0; i < 3; i++)
        {
            RectTransform pip = Ui($"Pip{i + 1}", pips);
            pip.anchorMin = pip.anchorMax = new Vector2(0f, 0.5f);
            pip.sizeDelta = new Vector2(size * 0.72f, size * 0.72f);
            pip.anchoredPosition = new Vector2(size * 0.5f + i * (size + gap), 0f);
            pip.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image image = pip.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            var outline = pip.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
            outline.effectDistance = new Vector2(1f, -1f);
            pip.gameObject.SetActive(false);
        }
    }

    const float PipSize = 9f;

    static RectTransform Ui(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }
}
