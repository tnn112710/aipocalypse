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
    // Loads the Creature Lab (Proto_Enemies) and checks it works end to end: the installers resolve, a pedestal's card puts
    // goblins in the fight area, they leave the player alone outside it, notice the player who walks in near them and give
    // up once the player is out again. Any error logged along the way fails the test.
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

            for (float t = 0f; t < 10f && enemies.Count < 2; t += Time.deltaTime)
                yield return null;
            Assert.That(enemies.Count, Is.GreaterThanOrEqualTo(2), "goblins never arrived");
            for (float t = 0f; t < 1f; t += Time.deltaTime)
                yield return null;
            Assert.IsFalse(enemies[0].Alerted, "hunting the player from outside the area");

            // Walk in, 6 m in front of the first goblin: it sees the player.
            Vector3 goblinAt = enemies[0].transform.position;
            player.Teleport(goblinAt + new Vector3(0f, 0.05f, -6f), 0f);
            for (float t = 0f; t < 3f && !enemies[0].Alerted; t += Time.deltaTime)
                yield return null;
            Assert.IsTrue(enemies[0].Alerted, "didn't notice the player inside the area");

            // Out again: it gives up at once.
            player.Teleport(lab.Area.center - new Vector3(0f, 0f, lab.Area.extents.z + 10f), 0f);
            for (float t = 0f; t < 1f && enemies[0].Alerted; t += Time.deltaTime)
                yield return null;
            Assert.IsFalse(enemies[0].Alerted, "kept hunting the player outside the area");

            Assert.IsTrue(lab.Reset().Succeeded);
        }
    }
}
