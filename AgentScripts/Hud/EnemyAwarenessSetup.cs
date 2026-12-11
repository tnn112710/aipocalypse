using MB13.Aipocalypse.Core.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Builds the EnemyAwareness node in HUD.prefab (user, 2026-12-11: item 72): full screen, its own canvas, just above the enemy
// health bars; one inactive icon template that EnemyAwarenessHud clones: Back (a dim eye), Back/Fill (the eye filling bottom-up
// with the spot meter), Alert (the "!") and Pips (rank I-III diamonds above, like the health bars' pips). Layer Lab Survival Clean picto icons (white, tinted by the view). Safe to re-run.
// Run: unity command script run --file AgentScripts/Hud/EnemyAwarenessSetup.cs --entry EnemyAwarenessSetup.Build
public static class EnemyAwarenessSetup
{
    const string HudPath = "Assets/_Game/_Core/UI/Prefabs/HUD.prefab";
    const string Icons = "Assets/_StoreAssets/UI/Layer Lab/GUI Pro-SurvivalClean/ResourcesData/Sprites/Components/Icon_PictoIcons(x2)/256/";
    const string NodeName = "EnemyAwareness";
    // Pixels at 1080p, close by (EnemyAwarenessHud shrinks it with distance).
    static readonly Vector2 EyeSize = new(46f, 46f);
    static readonly Vector2 AlertSize = new(44f, 44f);
    const float PipSize = 12f;

    public static string Build()
    {
        var eye = AssetDatabase.LoadAssetAtPath<Sprite>(Icons + "Icon_Eye_Show.Png") ?? throw new System.Exception("no eye icon");
        var alert = AssetDatabase.LoadAssetAtPath<Sprite>(Icons + "Icon_Warning.Png") ?? throw new System.Exception("no warning icon");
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
            Transform bars = hud.transform.Find("EnemyHealthBars");
            node.SetSiblingIndex(bars != null ? bars.GetSiblingIndex() + 1 : hud.transform.childCount - 1);
            node.gameObject.AddComponent<Canvas>();

            RectTransform icon = Ui("Icon", node);
            icon.anchorMin = icon.anchorMax = Vector2.zero;
            icon.pivot = new Vector2(0.5f, 0f);
            icon.sizeDelta = EyeSize;

            RectTransform backRect = Ui("Back", icon);
            Stretch(backRect);
            Image back = MakeImage(backRect, eye, new Color(0f, 0f, 0f, 0.55f));
            var shadow = back.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            RectTransform fillRect = Ui("Fill", backRect);
            Stretch(fillRect);
            Image fill = MakeImage(fillRect, eye, Color.white);
            fill.type = UnityEngine.UI.Image.Type.Filled;
            fill.fillMethod = UnityEngine.UI.Image.FillMethod.Vertical;
            fill.fillOrigin = (int)UnityEngine.UI.Image.OriginVertical.Bottom;
            fill.fillAmount = 0f;

            RectTransform alertRect = Ui("Alert", icon);
            alertRect.anchorMin = alertRect.anchorMax = new Vector2(0.5f, 0f);
            alertRect.pivot = new Vector2(0.5f, 0f);
            alertRect.sizeDelta = AlertSize;
            Image bang = MakeImage(alertRect, alert, Color.red);
            var outline = bang.gameObject.AddComponent<Shadow>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.6f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            alertRect.gameObject.SetActive(false);
            Pips(icon, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 3f), PipSize);
            icon.gameObject.SetActive(false);

            var view = node.gameObject.AddComponent<EnemyAwarenessHud>();
            var so = new SerializedObject(view);
            so.FindProperty("_template").objectReferenceValue = icon;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(hud, HudPath, out bool saved);
            return saved ? $"{HudPath}: {NodeName} (eye {EyeSize.x} px, alert {AlertSize.x} px)" : "failed to save " + HudPath;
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
            var icon = hud.transform.Find(NodeName + "/Icon") as RectTransform;
            if (icon == null)
                return "no " + NodeName + "/Icon in " + HudPath + ": run Build";
            Pips(icon, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 3f), PipSize);
            PrefabUtility.SaveAsPrefabAsset(hud, HudPath, out bool saved);
            return saved ? $"{HudPath}: rank pips on {NodeName}/Icon" : "failed to save " + HudPath;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(hud);
        }
    }

    // Three diamonds in a row (as EnemyHealthBarsSetup builds on the bars), rebuilt if there.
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

    static Image MakeImage(RectTransform rect, Sprite sprite, Color color)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static RectTransform Ui(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }
}
