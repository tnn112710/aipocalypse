using System;
using System.Linq;
using System.Text;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// A rule evaluated against <see cref="ArcadeFishingGlobalSettings"/>. On a field the field is hidden in the Inspector
    /// while the rule is not met; on a class the Inspector shows a banner telling the component is inactive.
    /// Several conditions on the same member must all be met.
    /// </summary>
    public interface IGlobalSettingsCondition
    {
        /// <summary>True when the current global settings match this condition.</summary>
        bool IsMet();

        /// <summary>Short, readable description of what the condition needs, like "Fishing Mode: Tug Of War".</summary>
        string Describe();
    }

    /// <summary>Base for attributes that show a field or mark a component as relevant only for some global settings.</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public abstract class GlobalSettingsConditionAttribute : Attribute, IGlobalSettingsCondition
    {
        private const string ValueSeparator = " or ";

        /// <inheritdoc/>
        public abstract bool IsMet();

        /// <inheritdoc/>
        public abstract string Describe();

        /// <summary>True when <paramref name="current"/> is one of <paramref name="acceptedValues"/>.</summary>
        /// <param name="current">Current value of the global setting.</param>
        /// <param name="acceptedValues">Values for which the condition is met.</param>
        protected static bool Matches<TEnum>(TEnum current, TEnum[] acceptedValues) where TEnum : struct, Enum
        {
            return acceptedValues != null && acceptedValues.Contains(current);
        }

        /// <summary>Builds a description like "Fishing Mode: Reeling or Tug Of War".</summary>
        /// <param name="settingName">Readable name of the global setting.</param>
        /// <param name="acceptedValues">Values for which the condition is met.</param>
        protected static string Describe<TEnum>(string settingName, TEnum[] acceptedValues) where TEnum : struct, Enum
        {
            string values = acceptedValues == null
                ? string.Empty
                : string.Join(ValueSeparator, acceptedValues.Select(value => GlobalSettingsNames.Nicify(value.ToString())));
            return $"{settingName}: {values}";
        }
    }

    /// <summary>Shows the member only for the listed fishing modes.</summary>
    public sealed class ShowForFishingModeAttribute : GlobalSettingsConditionAttribute
    {
        private readonly FishingMode[] modes;

        /// <summary>Creates the condition.</summary>
        /// <param name="modes">Fishing modes for which the member is relevant.</param>
        public ShowForFishingModeAttribute(params FishingMode[] modes)
        {
            this.modes = modes;
        }

        /// <inheritdoc/>
        public override bool IsMet() => Matches(ArcadeFishingGlobalSettings.CurrentFishingMode, modes);

        /// <inheritdoc/>
        public override string Describe() => Describe(GlobalSettingsNames.FishingMode, modes);
    }

    /// <summary>Shows the member only for the listed cast modes.</summary>
    public sealed class ShowForCastModeAttribute : GlobalSettingsConditionAttribute
    {
        private readonly FishingCastMode[] modes;

        /// <summary>Creates the condition.</summary>
        /// <param name="modes">Cast modes for which the member is relevant.</param>
        public ShowForCastModeAttribute(params FishingCastMode[] modes)
        {
            this.modes = modes;
        }

        /// <inheritdoc/>
        public override bool IsMet() => Matches(ArcadeFishingGlobalSettings.CurrentCastMode, modes);

        /// <inheritdoc/>
        public override string Describe() => Describe(GlobalSettingsNames.CastMode, modes);
    }

    /// <summary>Shows the member only for the listed start modes.</summary>
    public sealed class ShowForStartModeAttribute : GlobalSettingsConditionAttribute
    {
        private readonly FishingStartMode[] modes;

        /// <summary>Creates the condition.</summary>
        /// <param name="modes">Start modes for which the member is relevant.</param>
        public ShowForStartModeAttribute(params FishingStartMode[] modes)
        {
            this.modes = modes;
        }

        /// <inheritdoc/>
        public override bool IsMet() => Matches(ArcadeFishingGlobalSettings.CurrentStartMode, modes);

        /// <inheritdoc/>
        public override string Describe() => Describe(GlobalSettingsNames.StartMode, modes);
    }

    /// <summary>Shows the member only for the listed bite sources.</summary>
    public sealed class ShowForBiteSourceAttribute : GlobalSettingsConditionAttribute
    {
        private readonly FishBiteSource[] sources;

        /// <summary>Creates the condition.</summary>
        /// <param name="sources">Bite sources for which the member is relevant.</param>
        public ShowForBiteSourceAttribute(params FishBiteSource[] sources)
        {
            this.sources = sources;
        }

        /// <inheritdoc/>
        public override bool IsMet() => Matches(ArcadeFishingGlobalSettings.CurrentBiteSource, sources);

        /// <inheritdoc/>
        public override string Describe() => Describe(GlobalSettingsNames.BiteSource, sources);
    }

    /// <summary>
    /// Overrides the Inspector label of a field drawn by a global-settings-aware Inspector. Lets several mode-specific
    /// fields, of which only one is visible at a time, share one display name while keeping separate saved values.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
    public sealed class InspectorLabelAttribute : Attribute
    {
        /// <summary>Label shown in the Inspector instead of the field name.</summary>
        public string Label { get; }

        /// <summary>Creates the label override.</summary>
        /// <param name="label">Label shown in the Inspector.</param>
        public InspectorLabelAttribute(string label)
        {
            Label = label;
        }
    }

    /// <summary>Display names shared by the global settings tooling.</summary>
    public static class GlobalSettingsNames
    {
        /// <summary>Display name of the fishing mode setting.</summary>
        public const string FishingMode = "Fishing Mode";

        /// <summary>Display name of the cast mode setting.</summary>
        public const string CastMode = "Cast Mode";

        /// <summary>Display name of the start mode setting.</summary>
        public const string StartMode = "Start Mode";

        /// <summary>Display name of the bite source setting.</summary>
        public const string BiteSource = "Bite Source";

        /// <summary>Display name of the tutorial display mode setting.</summary>
        public const string TutorialDisplayMode = "Display Tutorial";

        /// <summary>Turns a PascalCase identifier into spaced words, like "TugOfWar" into "Tug Of War". Works in builds.</summary>
        /// <param name="identifier">Identifier to convert.</param>
        public static string Nicify(string identifier)
        {
            if (string.IsNullOrEmpty(identifier))
            {
                return identifier;
            }

            var builder = new StringBuilder(identifier.Length * 2);
            for (int i = 0; i < identifier.Length; i++)
            {
                char character = identifier[i];
                if (i > 0 && char.IsUpper(character) && !char.IsUpper(identifier[i - 1]))
                {
                    builder.Append(' ');
                }

                builder.Append(character);
            }

            return builder.ToString();
        }
    }
}
