using UnityEditor;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>Shared look of the Arcade Fishing editor tooling: header banner, section cards and colors for both editor skins.</summary>
    public static class ArcadeFishingEditorStyles
    {
        private const float BannerHeight = 58f;
        private const float BannerIconSize = 32f;
        private const float BannerPadding = 12f;
        private const float BannerTitleHeight = 22f;
        private const float BannerSubtitleHeight = 16f;
        private const float BannerAccentLineHeight = 2f;
        private const float CardAccentWidth = 3f;
        private const int CardPaddingHorizontal = 12;
        private const int CardPaddingVertical = 10;
        private const int CardMarginVertical = 4;
        private const int TitleFontSize = 16;
        private const int CardTitleFontSize = 12;
        private const float SectionSpacing = 6f;
        // 32 px version so the banner icon is drawn at its native size instead of upscaling the 16 px one.
        private const string BannerIconName = "Settings@2x";
        private const string DarkSkinIconPrefix = "d_";
        private const string RequiresPrefix = "<b>Requires:</b> ";
        private const string NoRequirements = "No extra components.";
        private const string RequirementIconName = "console.infoicon.sml";
        private const float SelectorHeight = 24f;

        /// <summary>Vertical space above an option description, also used between small controls inside a card.</summary>
        public const float DescriptionSpacing = 4f;

        private static readonly Color DarkBannerColor = new Color(0.11f, 0.20f, 0.27f);
        private static readonly Color LightBannerColor = new Color(0.20f, 0.42f, 0.56f);
        private static readonly Color DarkAccentColor = new Color(0.25f, 0.70f, 0.85f);
        private static readonly Color LightAccentColor = new Color(0.10f, 0.50f, 0.68f);
        private static readonly Color BannerTitleColor = new Color(0.96f, 0.98f, 1f);
        private static readonly Color BannerSubtitleColor = new Color(0.78f, 0.87f, 0.93f);
        private static readonly Color DarkMutedTextColor = new Color(0.68f, 0.70f, 0.72f);
        private static readonly Color LightMutedTextColor = new Color(0.32f, 0.34f, 0.36f);

        private static GUIStyle bannerTitleStyle;
        private static GUIStyle bannerSubtitleStyle;
        private static GUIStyle cardStyle;
        private static GUIStyle cardTitleStyle;
        private static GUIStyle descriptionStyle;
        private static GUIStyle requirementStyle;

        /// <summary>Accent color matching the current editor skin.</summary>
        public static Color AccentColor => EditorGUIUtility.isProSkin ? DarkAccentColor : LightAccentColor;

        /// <summary>Vertical space between cards.</summary>
        public static float Spacing => SectionSpacing;

        /// <summary>Box around a group of settings.</summary>
        public static GUIStyle Card => cardStyle ??= new GUIStyle(EditorStyles.helpBox)
        {
            padding = new RectOffset(CardPaddingHorizontal, CardPaddingHorizontal, CardPaddingVertical, CardPaddingVertical),
            margin = new RectOffset(0, 0, CardMarginVertical, CardMarginVertical)
        };

        /// <summary>Bold title at the top of a card.</summary>
        public static GUIStyle CardTitle => cardTitleStyle ??= new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = CardTitleFontSize
        };

        /// <summary>Wrapped, muted text describing the selected option.</summary>
        public static GUIStyle Description => descriptionStyle ??= new GUIStyle(EditorStyles.wordWrappedMiniLabel)
        {
            normal = { textColor = MutedTextColor },
            fontSize = EditorStyles.label.fontSize - 1,
            richText = true
        };

        /// <summary>Small wrapped label with an icon listing what an option needs.</summary>
        public static GUIStyle Requirement => requirementStyle ??= new GUIStyle(EditorStyles.wordWrappedMiniLabel)
        {
            richText = true
        };

        private static Color MutedTextColor => EditorGUIUtility.isProSkin ? DarkMutedTextColor : LightMutedTextColor;

        private static GUIStyle BannerTitle => bannerTitleStyle ??= new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = TitleFontSize,
            normal = { textColor = BannerTitleColor }
        };

        private static GUIStyle BannerSubtitle => bannerSubtitleStyle ??= new GUIStyle(EditorStyles.miniLabel)
        {
            normal = { textColor = BannerSubtitleColor }
        };

        /// <summary>Draws the tinted header banner with an icon, a title and a subtitle.</summary>
        /// <param name="title">Main title.</param>
        /// <param name="subtitle">Line under the title.</param>
        public static void DrawBanner(string title, string subtitle)
        {
            Rect rect = GUILayoutUtility.GetRect(0f, BannerHeight, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(rect, EditorGUIUtility.isProSkin ? DarkBannerColor : LightBannerColor);
                Rect accentLine = new Rect(rect.x, rect.yMax - BannerAccentLineHeight, rect.width, BannerAccentLineHeight);
                EditorGUI.DrawRect(accentLine, AccentColor);
            }

            Texture icon = EditorGUIUtility.FindTexture(EditorGUIUtility.isProSkin ? DarkSkinIconPrefix + BannerIconName : BannerIconName);
            Rect iconRect = new Rect(rect.x + BannerPadding, rect.center.y - BannerIconSize * 0.5f, BannerIconSize, BannerIconSize);
            if (icon != null)
            {
                GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit);
            }

            float textX = iconRect.xMax + BannerPadding;
            float textWidth = rect.xMax - textX - BannerPadding;
            float textTop = rect.center.y - (BannerTitleHeight + BannerSubtitleHeight) * 0.5f;
            GUI.Label(new Rect(textX, textTop, textWidth, BannerTitleHeight), title, BannerTitle);
            GUI.Label(new Rect(textX, textTop + BannerTitleHeight, textWidth, BannerSubtitleHeight), subtitle, BannerSubtitle);

            GUILayout.Space(SectionSpacing);
        }

        /// <summary>Opens a card with an accent strip and a title. Close it with <see cref="EndCard"/>.</summary>
        /// <param name="title">Card title, or null to draw the card without one.</param>
        /// <param name="iconName">Optional built-in editor icon shown before the title.</param>
        public static void BeginCard(string title, string iconName = null)
        {
            Rect cardRect = EditorGUILayout.BeginVertical(Card);
            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(new Rect(cardRect.x, cardRect.y, CardAccentWidth, cardRect.height), AccentColor);
            }

            // No title: the caller draws its own header row.
            if (title == null)
            {
                return;
            }

            GUIContent titleContent = string.IsNullOrEmpty(iconName)
                ? new GUIContent(title)
                : new GUIContent(" " + title, EditorGUIUtility.IconContent(iconName).image);
            EditorGUILayout.LabelField(titleContent, CardTitle);
        }

        /// <summary>Closes a card opened with <see cref="BeginCard"/>.</summary>
        public static void EndCard()
        {
            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// Draws a bold mini label followed by a segmented toolbar, as used by the Global Settings rule cards.
        /// </summary>
        /// <param name="label">Label above the toolbar. Its tooltip is shown on hover.</param>
        /// <param name="selectedIndex">Index of the selected option, or -1 for none.</param>
        /// <param name="optionLabels">Text of each segment.</param>
        /// <param name="showMixedValue">True to draw the toolbar in the mixed value state (multi-object editing).</param>
        /// <returns>The index selected after this GUI pass.</returns>
        public static int DrawSegmentedSelector(GUIContent label, int selectedIndex, string[] optionLabels, bool showMixedValue)
        {
            EditorGUILayout.LabelField(label, EditorStyles.miniBoldLabel);

            bool previousMixedValue = EditorGUI.showMixedValue;
            EditorGUI.showMixedValue = showMixedValue;
            int newIndex = GUILayout.Toolbar(selectedIndex, optionLabels, GUILayout.Height(SelectorHeight));
            EditorGUI.showMixedValue = previousMixedValue;
            return newIndex;
        }

        /// <summary>
        /// Draws the grey description of the selected option and a "Requires:" line with an info icon below it.
        /// </summary>
        /// <param name="description">What the selected option does.</param>
        /// <param name="requirements">Components the option needs. Null or empty shows "No extra components."</param>
        public static void DrawOptionDescription(string description, string requirements)
        {
            GUILayout.Space(DescriptionSpacing);
            EditorGUILayout.LabelField(description, Description);
            string requirementText = string.IsNullOrEmpty(requirements) ? NoRequirements : requirements;
            GUIContent requirementContent = new GUIContent(RequiresPrefix + requirementText, EditorGUIUtility.IconContent(RequirementIconName).image);
            EditorGUILayout.LabelField(requirementContent, Requirement);
        }
    }
}
