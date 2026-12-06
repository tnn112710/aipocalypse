using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SunfishCreations.Fishing
{
    /// <summary>
    /// Keeps every <see cref="FishSpawner"/>'s wander area list in sync with its Fish Wander Area children
    /// whenever the hierarchy changes in Edit Mode.
    /// </summary>
    [InitializeOnLoad]
    public static class FishSpawnerAreaCollector
    {
        private const string UndoName = "Refresh Fish Spawner Areas";

        static FishSpawnerAreaCollector()
        {
            EditorApplication.hierarchyChanged -= RefreshAllSpawners;
            EditorApplication.hierarchyChanged += RefreshAllSpawners;
        }

        /// <summary>Refreshes the wander area list of every spawner in the open scenes and the open prefab.</summary>
        public static void RefreshAllSpawners()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            foreach (FishSpawner spawner in Object.FindObjectsByType<FishSpawner>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Refresh(spawner);
            }

            PrefabStage prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            if (prefabStage != null && prefabStage.prefabContentsRoot != null)
            {
                foreach (FishSpawner spawner in prefabStage.prefabContentsRoot.GetComponentsInChildren<FishSpawner>(true))
                {
                    Refresh(spawner);
                }
            }
        }

        /// <summary>Refreshes one spawner's wander area list, with undo, when it differs from its children.</summary>
        /// <param name="spawner">Spawner to refresh.</param>
        public static void Refresh(FishSpawner spawner)
        {
            if (spawner == null)
            {
                return;
            }

            // Undo needs the state before the change, so record first and only keep it when something changed.
            Undo.RecordObject(spawner, UndoName);
            if (spawner.RefreshWanderAreas())
            {
                EditorUtility.SetDirty(spawner);
                PrefabUtility.RecordPrefabInstancePropertyModifications(spawner);
            }
        }
    }
}
