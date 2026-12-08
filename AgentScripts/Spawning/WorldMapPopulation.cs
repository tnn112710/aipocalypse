// Open-world population of WorldMap (edit mode, WorldMap open):
//   unity command script run --file AgentScripts/Spawning/WorldMapPopulation.cs --entry WorldMapPopulation.Setup
// Lists the rivers on the SpawnInstaller (fish in rivers), collects the scene's SpawnAreas and saves the scene. Running it
// again updates the same objects. The goblin camp it placed went with the goblins on 2026-12-09 (no SpawnArea left).
// Saving WorldMap from the editor also writes unrelated changes now (EDITOR_GOTCHAS.md): diff and keep only this hunk.
using System.Collections.Generic;
using MB13.Aipocalypse.Core.SpawnSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RM = StylizedWater3.RiverModeler;

public static class WorldMapPopulation
{
    public static string Setup()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "WorldMap") return "open WorldMap first";
        var installer = Object.FindAnyObjectByType<SpawnInstaller>();
        if (installer == null) return "no SpawnInstaller";

        var rivers = new List<RM.RiverModeler>(Object.FindObjectsByType<RM.RiverModeler>(FindObjectsInactive.Exclude));
        rivers.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        var spawning = new SerializedObject(installer);
        SerializedProperty list = spawning.FindProperty("_rivers");
        list.arraySize = rivers.Count;
        for (int i = 0; i < rivers.Count; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = rivers[i];
        spawning.ApplyModifiedPropertiesWithoutUndo();
        installer.CollectSpawnAreas();

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);
        return $"{rivers.Count} rivers ({string.Join(", ", rivers.ConvertAll(r => r.name))}), saved {saved}";
    }
}
