using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SunfishCreations.Fishing.SunfishController
{
    /// <summary>
    /// One character controller the Create Player wizard can build a fisher for. Subclass it (in an Editor assembly that
    /// references the wizard's Editor assembly) to add your own controller: the wizard finds every non-abstract subclass
    /// with a parameterless constructor automatically. Your Editor asmdef must reference
    /// <c>SunfishCreations.Fishing.SunfishController.Editor</c> (this class) and <c>SunfishCreations.Fishing</c> (for
    /// <see cref="FishingRod"/>). A fresh instance is created each time the options are listed, so
    /// do not keep state on it that must survive between calls.
    /// </summary>
    public abstract class FisherControllerOption
    {
        /// <summary>Sort order used by options that do not override <see cref="SortOrder"/>. Places them after the built-in ones.</summary>
        public const int DefaultSortOrder = 1000;

        private const string MissingTemplateFormat = "The template prefab of the '{0}' character controller is missing from the project. Reimport the package that provides it.";

        /// <summary>Name shown on the wizard's Character Controller toggle.</summary>
        public abstract string DisplayName { get; }

        /// <summary>One-line description shown under the toggle when this option is selected.</summary>
        public abstract string Description { get; }

        /// <summary>What the option needs in the project or scene, shown on the "Requires:" line. Null means "No extra components."</summary>
        public virtual string Requirements => null;

        /// <summary>Position of the option on the toggle. Lower values come first; ties are sorted by <see cref="DisplayName"/>.</summary>
        public virtual int SortOrder => DefaultSortOrder;

        /// <summary>Appended to the fisher's name and prefab file name, so fishers built for different controllers from the same model never overwrite each other. Empty by default.</summary>
        public virtual string PrefabNameSuffix => string.Empty;

        /// <summary>Error shown when <see cref="LoadTemplate"/> returns null.</summary>
        public virtual string MissingTemplateMessage => string.Format(MissingTemplateFormat, DisplayName);

        /// <summary>
        /// Whether the wizard offers "Optimize Muscle Settings" for this option. The optimization narrows the model's arm
        /// muscle ranges for the Sunfish fisher's arm poses, so it only helps controllers that play those poses. When
        /// false, the toggle is hidden and the model's import settings are never changed. False by default.
        /// </summary>
        public virtual bool SupportsMuscleOptimization => false;

        /// <summary>
        /// Whether the build turns on Read/Write for the model's head mesh. The Sunfish first person camera needs it to
        /// hide the head; controllers without that camera leave the model's import settings untouched. False by default.
        /// </summary>
        public virtual bool NeedsHeadMeshReadWrite => false;

        /// <summary>Loads the prefab every fisher built with this option is a variant of.</summary>
        /// <returns>The template prefab, or null if it is missing.</returns>
        public abstract GameObject LoadTemplate();

        /// <summary>Loads the rod the wizard suggests as Starting Rod for this option.</summary>
        /// <returns>The default rod, or null to keep the template's rod.</returns>
        public virtual FishingRod LoadDefaultRod()
        {
            return null;
        }

        /// <summary>
        /// Checks that the template has everything <see cref="BuildCharacter"/> relies on. Called before anything is
        /// written, so a broken template never leaves a fisher half built.
        /// </summary>
        /// <param name="template">The prefab returned by <see cref="LoadTemplate"/>. Never null.</param>
        /// <returns>Why the template cannot be used, or null if it is fine.</returns>
        public virtual string CheckTemplate(GameObject template)
        {
            return null;
        }

        /// <summary>
        /// Adds checks specific to this controller to the wizard's model report, after the generic Humanoid checks ran.
        /// Add to <see cref="FisherModelReport.Errors"/> to block the build, or to <see cref="FisherModelReport.Warnings"/> for notes.
        /// </summary>
        /// <param name="model">The model the user picked. May be null.</param>
        /// <param name="report">Report to add errors and warnings to.</param>
        public virtual void Validate(GameObject model, FisherModelReport report)
        {
        }

        /// <summary>
        /// Turns a fresh template instance into a fisher for the model: adds the character, sets up its Animator, fits
        /// the body helpers and creates the hand attachments. <see cref="FisherCharacterSetup"/> has the shared steps.
        /// </summary>
        /// <param name="root">Root of the template instance (prefab contents or a scene instance) to build into.</param>
        /// <param name="model">Humanoid model asset or scene object. Already checked to have a Humanoid Animator.</param>
        /// <param name="rod">Rod the fisher spawns when fishing starts. Null keeps the template's rod.</param>
        /// <param name="result">Receives the height ratio, warnings, or an error that stops the build.</param>
        public abstract void BuildCharacter(GameObject root, GameObject model, FishingRod rod, FisherBuildResult result);

        /// <summary>
        /// Called after a fisher built with this option was placed in a scene, before the install's undo group closes,
        /// so everything done here is undone together with the install. Record every change with <see cref="Undo"/>.
        /// </summary>
        /// <param name="fisher">The fisher now in the scene.</param>
        /// <param name="replacedFisher">The fisher it replaced, or null if there was none.</param>
        /// <param name="notes">Receives one line per action, shown to the user.</param>
        public virtual void OnInstalledInScene(GameObject fisher, Transform replacedFisher, List<string> notes)
        {
        }

        /// <summary>Loads an asset by GUID, wherever its folder was moved.</summary>
        /// <typeparam name="T">Type of the asset.</typeparam>
        /// <param name="guid">GUID of the asset.</param>
        /// <returns>The asset, or null if it is missing.</returns>
        protected static T LoadAssetByGuid<T>(string guid) where T : Object
        {
            return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
        }
    }

    /// <summary>Finds the character controllers the Create Player wizard can build a fisher for.</summary>
    public static class FisherControllerOptions
    {
        private const string ConstructorFailedFormat = "Arcade Fishing: could not create the character controller option '{0}', so the Create Player wizard skips it. {1}";
        private const BindingFlags ConstructorFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>
        /// Creates one instance of every non-abstract <see cref="FisherControllerOption"/> subclass that has a
        /// parameterless constructor, sorted by <see cref="FisherControllerOption.SortOrder"/> and then by
        /// <see cref="FisherControllerOption.DisplayName"/>. Nothing is cached: every call returns a new list.
        /// </summary>
        /// <returns>The available options. Without extra integrations this is the built-in Sunfish Creations option only.</returns>
        public static List<FisherControllerOption> GetAvailable()
        {
            var options = new List<FisherControllerOption>();
            foreach (Type type in TypeCache.GetTypesDerivedFrom<FisherControllerOption>())
            {
                if (type.IsAbstract || type.ContainsGenericParameters
                    || type.GetConstructor(ConstructorFlags, null, Type.EmptyTypes, null) == null)
                {
                    continue;
                }

                FisherControllerOption option = CreateOption(type);
                if (option != null)
                {
                    options.Add(option);
                }
            }

            options.Sort(CompareOptions);
            return options;
        }

        private static FisherControllerOption CreateOption(Type type)
        {
            try
            {
                return (FisherControllerOption)Activator.CreateInstance(type, true);
            }
            catch (Exception exception)
            {
                Exception cause = exception is TargetInvocationException && exception.InnerException != null
                    ? exception.InnerException
                    : exception;
                Debug.LogWarning(string.Format(ConstructorFailedFormat, type.FullName, cause.Message));
                return null;
            }
        }

        private static int CompareOptions(FisherControllerOption first, FisherControllerOption second)
        {
            int order = first.SortOrder.CompareTo(second.SortOrder);
            return order != 0 ? order : string.CompareOrdinal(first.DisplayName, second.DisplayName);
        }
    }
}
