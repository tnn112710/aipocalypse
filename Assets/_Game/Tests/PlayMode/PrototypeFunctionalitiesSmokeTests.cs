using System.Collections;
using System.Linq;
using MB13.Aipocalypse.Core.Bootstrap;
using MB13.Aipocalypse.Core.CampfireSystem;
using MB13.Aipocalypse.Core.Combat;
using MB13.Aipocalypse.Core.DefenseSystem;
using MB13.Aipocalypse.Core.Debugging;
using MB13.Aipocalypse.Core.EnemySystem;
using MB13.Aipocalypse.Core.PlayerSystem;
using MB13.Aipocalypse.Core.WorldTimeSystem;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;
using VContainer.Unity;

namespace MB13.Aipocalypse.Tests
{
    // Loads Prototype_Functionalities and checks it works end to end: the firing range lies behind the player (dummies with
    // heads, two moving, a board that counts hits), the gun readouts on the HUD start hidden, the pause menu's dev tools run
    // real commands (Gun stats shows its panel), the clock starts at noon, the interactions corner is there, the Creature Lab's installers resolve, a pedestal's card puts Kobolds in the fight area, they leave
    // the player alone outside it, notice the player who walks in near them and give up once the player is out again. Any
    // error logged along the way fails the test.
    public sealed class PrototypeFunctionalitiesSmokeTests
    {
        const string ScenePath = "Assets/_Game/Scenes/Prototypes/Prototype_Functionalities.unity";

        [UnityTest]
        public IEnumerator PrototypeScene_HasTheRangeAndSpawnsAndFightsWithoutErrors()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            yield return null;

            var player = Object.FindAnyObjectByType<Player>();
            Assert.IsNotNull(player, "no Player in the scene");
            TargetDummy[] dummies = Object.FindObjectsByType<TargetDummy>(FindObjectsInactive.Exclude);
            Assert.That(dummies.Length, Is.GreaterThanOrEqualTo(5), "no firing range");
            Assert.That(dummies.Max(d => d.transform.position.z), Is.LessThan(player.transform.position.z), "the range isn't behind the player");
            var readout = Object.FindAnyObjectByType<GunReadout>();
            var trace = Object.FindAnyObjectByType<AimTrace>();
            Assert.IsNotNull(readout, "no gun readout on the HUD");
            Assert.IsNotNull(trace, "no aim trace on the HUD");
            Assert.IsFalse(readout.GetComponent<Canvas>().enabled || readout.enabled, "the gun readout shows at start");
            Assert.IsFalse(trace.GetComponent<Canvas>().enabled || trace.enabled, "the aim trace shows at start");

            var tools = Object.FindAnyObjectByType<DevToolsPanel>();
            Assert.IsNotNull(tools, "no dev tools in the pause menu");
            IObjectResolver container = LifetimeScope.Find<GameLifetimeScope>().Container;
            var commands = container.Resolve<CommandRegistry>();
            foreach (DevToolsPanel.Tool tool in tools.Tools)
            {
                Assert.IsNotNull(tool.Button, tool.Label + " has no button");
                Assert.That(tool.Options.Count, Is.GreaterThan(0), tool.Label + " has no options");
                var statements = tool.Options.SelectMany(o => DevToolsPanel.Statements(o.Statement)).ToList();
                if (!string.IsNullOrEmpty(tool.State))
                    statements.Add(tool.State);
                foreach (string statement in statements)
                    Assert.IsTrue(commands.TryGet(statement.Split(' ')[0], out _), $"{tool.Label}: no command '{statement}'");
            }
            tools.Tools.First(t => t.Label == "Gun stats").Button.onClick.Invoke();
            Assert.IsTrue(readout.GetComponent<Canvas>().enabled && readout.enabled, "Gun stats didn't show the readout");

            // The clock starts on Day, frozen (Time of day's first option runs at start).
            var clock = container.Resolve<WorldClock>();
            Assert.That(clock.Now.Hour, Is.EqualTo(12f).Within(0.1f), "the clock didn't start at noon");

            // Heads take twice the damage; the board counts hits on dummies; two dummies move.
            Assert.That(dummies.All(d => d.GetComponentInChildren<Hitbox>() != null), "a dummy has no head");
            Assert.That(Object.FindObjectsByType<MovingTarget>(FindObjectsInactive.Exclude).Length, Is.EqualTo(2));
            var board = Object.FindAnyObjectByType<RangeScoreboard>();
            Assert.IsNotNull(board, "no range board");
            TargetDummy near = dummies.First(d => d.name == "Dummy_10m");
            container.Resolve<DamageService>().Deal(near, new DamageInfo(20f, DamageType.Gunshot, near.transform.position, critical: true));
            Assert.That(board.Stats.Hits, Is.EqualTo(1));
            Assert.That(board.Stats.HeadHits, Is.EqualTo(1));

            // The interactions corner: a campfire, a gate in its fence.
            Assert.IsNotNull(Object.FindAnyObjectByType<Campfire>(), "no campfire");
            Assert.That(Object.FindObjectsByType<BarrierSegment>(FindObjectsInactive.Exclude).Length, Is.GreaterThanOrEqualTo(5), "no fence");
            var scope = LifetimeScope.Find<GameLifetimeScope>();
            Assert.IsNotNull(scope, "no GameLifetimeScope");
            var enemies = scope.Container.Resolve<EnemyRegistry>();
            var lab = scope.Container.Resolve<CreatureLab>();
            Assert.IsNotNull(lab, "Creature Lab not installed");

            EnemySpawnCard kobold = scope.Container.Resolve<EnemySystemSettings>().Cards.First(c => c != null && c.name.StartsWith("Kobold"));
            lab.State.Count = 2;
            CommandResult result = lab.Spawn(kobold);
            Assert.IsTrue(result.Succeeded, result.Message);

            for (float t = 0f; t < 10f && enemies.Count < 2; t += Time.deltaTime)
                yield return null;
            Assert.That(enemies.Count, Is.GreaterThanOrEqualTo(2), "kobolds never arrived");
            for (float t = 0f; t < 1f; t += Time.deltaTime)
                yield return null;
            Assert.IsFalse(enemies[0].Senses.Alerted, "hunting the player from outside the area");

            // Walk in, 6 m in front of the first kobold: it sees the player.
            Vector3 koboldAt = enemies[0].transform.position;
            player.Teleport(koboldAt + new Vector3(0f, 0.05f, -6f), 0f);
            for (float t = 0f; t < 3f && !enemies[0].Senses.Alerted; t += Time.deltaTime)
                yield return null;
            Assert.IsTrue(enemies[0].Senses.Alerted, "didn't notice the player inside the area");

            // Out again: it gives up at once.
            player.Teleport(lab.Area.center - new Vector3(0f, 0f, lab.Area.extents.z + 10f), 0f);
            for (float t = 0f; t < 1f && enemies[0].Senses.Alerted; t += Time.deltaTime)
                yield return null;
            Assert.IsFalse(enemies[0].Senses.Alerted, "kept hunting the player outside the area");

            Assert.IsTrue(lab.Reset().Succeeded);
        }
    }
}
