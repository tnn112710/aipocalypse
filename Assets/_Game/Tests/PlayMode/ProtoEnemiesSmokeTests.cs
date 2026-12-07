using System.Collections;
using System.Linq;
using MB13.Aipocalypse.Core.Bootstrap;
using MB13.Aipocalypse.Core.Debugging;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.PlayerSystem;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;
using VContainer.Unity;

namespace MB13.Aipocalypse.Tests
{
    // Loads the Creature Lab (Proto_Enemies) and checks it works end to end: the installers resolve, a pedestal's card spawns
    // goblins at the arena gate, and they arrive already hunting the player. Any error logged along the way fails the test.
    public sealed class ProtoEnemiesSmokeTests
    {
        const string ScenePath = "Assets/_Game/Scenes/Prototypes/Proto_Enemies.unity";

        [UnityTest]
        public IEnumerator ProtoEnemiesScene_LoadsSpawnsAndFightsWithoutErrors()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            yield return null;

            var player = Object.FindAnyObjectByType<Player>();
            Assert.IsNotNull(player, "no Player in the scene");
            var scope = LifetimeScope.Find<GameLifetimeScope>();
            Assert.IsNotNull(scope, "no GameLifetimeScope");
            var enemies = scope.Container.Resolve<EnemyRegistry>();
            var lab = scope.Container.Resolve<CreatureLab>();
            Assert.IsNotNull(lab, "Creature Lab not installed");

            EnemySpawnCard goblin = scope.Container.Resolve<EnemySystemSettings>().Cards.First(c => c != null && c.name.StartsWith("Goblin_"));
            lab.State.Count = 2;
            CommandResult result = lab.Spawn(goblin);
            Assert.IsTrue(result.Succeeded, result.Message);

            for (float t = 0f; t < 10f && !(enemies.Count >= 2 && Enumerable.Range(0, enemies.Count).All(i => enemies[i].Alerted)); t += Time.deltaTime)
                yield return null;
            Assert.That(enemies.Count, Is.GreaterThanOrEqualTo(2), "goblins never arrived");
            for (int i = 0; i < enemies.Count; i++)
                Assert.IsTrue(enemies[i].Alerted, "a lab spawn wasn't hunting the player");

            Assert.IsTrue(lab.Reset().Succeeded);
        }
    }
}
