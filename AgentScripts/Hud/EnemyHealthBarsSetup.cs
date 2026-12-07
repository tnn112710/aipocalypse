using MB13.Aipocalypse.Core.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Builds the EnemyHealthBars node in HUD.prefab: full screen, its own canvas (bars move every frame without rebuilding the
// HUD's), under the loot markers; one inactive bar template (Back, Fill) that EnemyHealthBarsHud clones. The bar uses the
// player health bar's Layer Lab sprite (HealthBarStyle). Safe to re-run: the node is rebuilt.
// Run: unity command script run --file AgentScripts/Hud/EnemyHealthBarsSetup.cs --entry EnemyHealthBarsSetup.Build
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

    static RectTransform Ui(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }
}
