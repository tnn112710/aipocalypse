using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace MB13.Aipocalypse.Tests
{
    // Keeps scene systems removable: a class may take another scene system's service directly (constructor or [Inject]) only
    // when its installer's Problem asks for that system, so leaving the system out skips the dependant instead of breaking the
    // scope. Everything else reaches across through events or IObjectResolver.TryResolve.
    public sealed class SceneDependencyTests
    {
        const string Core = "MB13.Aipocalypse.Core.";

        // The scene systems (a SceneInstaller each) by namespace; AstarPath is NavigationInstaller's.
        static readonly HashSet<string> SceneSystems = new()
        {
            "WorldTimeSystem", "EnvironmentSystem", "EnemySystem", "RaidSystem", "DefenseSystem", "SpawnSystem", "AmbientSystem",
            "SleepSystem", "AnimalSystem", "RobotSystem", "DogSystem", "ForecastSystem", "CampfireSystem", "NavigationSystem",
            "PlayerSystem.Needs", "GraphicsSystem.ScreenLooks",
        };

        // Every direct cross-system dependency today, and why the scope stays whole without the other system.
        static readonly Dictionary<string, string> Declared = new()
        {
            ["AmbientSystem.Flock -> SpawnSystem.SpawnSystemSettings"] = "AmbientInstaller needs SpawnInstaller",
            ["AnimalSystem.Animal -> NavigationSystem.AstarPath"] = "AnimalInstaller needs NavigationInstaller",
            ["AnimalSystem.PenGate -> NavigationSystem.AstarPath"] = "AnimalInstaller needs NavigationInstaller",
            ["AnimalSystem.AnimalManager -> WorldTimeSystem.WorldClock"] = "AnimalInstaller needs WorldTimeInstaller",
            ["Debugging.RaidAutopilot -> EnemySystem.EnemyRegistry"] = "registered by EnemyInstaller itself",
            ["Debugging.CreatureLab -> EnemySystem.EnemyManager"] = "CreatureLabInstaller needs EnemyInstaller",
            ["Debugging.CreatureLab -> EnemySystem.EnemyRegistry"] = "CreatureLabInstaller needs EnemyInstaller",
            ["Debugging.CreatureLab -> EnemySystem.EnemySystemSettings"] = "CreatureLabInstaller needs EnemyInstaller",
            ["Debugging.CreatureLab -> SpawnSystem.SpawnService"] = "CreatureLabInstaller needs SpawnInstaller",
            ["Debugging.CreatureLab -> SpawnSystem.INavmeshQuery"] = "CreatureLabInstaller needs NavigationInstaller",
            ["Debugging.EnemyDebugOverlay -> EnemySystem.EnemyRegistry"] = "CreatureLabInstaller needs EnemyInstaller",
            ["Debugging.LabCommands -> EnemySystem.EnemySystemSettings"] = "CreatureLabInstaller needs EnemyInstaller",
            ["Debugging.LabTelemetry -> EnemySystem.EnemyRegistry"] = "CreatureLabInstaller needs EnemyInstaller",
            ["Debugging.LabAutopilot -> EnemySystem.EnemyRegistry"] = "CreatureLabInstaller needs EnemyInstaller",
            ["Debugging.LabBot -> EnemySystem.EnemyRegistry"] = "CreatureLabInstaller needs EnemyInstaller",
            ["Debugging.LabArena -> SpawnSystem.SpawnService"] = "CreatureLabInstaller needs SpawnInstaller",
            ["DogSystem.DogLegs -> NavigationSystem.AstarPath"] = "DogInstaller needs NavigationInstaller",
            ["DogSystem.DogManager -> NavigationSystem.AstarPath"] = "DogInstaller needs NavigationInstaller",
            ["DogSystem.DogManager -> WorldTimeSystem.WorldClock"] = "DogInstaller needs WorldTimeInstaller",
            ["DogSystem.DogSenses -> NavigationSystem.AstarPath"] = "built by DogManager, which has it",
            ["DogSystem.DogSenses -> EnvironmentSystem.WeatherService"] = "built by DogManager with a TryResolve'd one (may be null)",
            ["DogSystem.DogSenses -> SleepSystem.SleepService"] = "built by DogManager with a TryResolve'd one (may be null)",
            ["DogSystem.DogFight -> EnemySystem.EnemyRegistry"] = "built by DogManager with a TryResolve'd one (may be null)",
            ["EnemySystem.EnemyBrain -> NavigationSystem.AstarPath"] = "EnemyInstaller needs NavigationInstaller",
            ["EnemySystem.BodySizeGraphs -> NavigationSystem.AstarPath"] = "EnemyInstaller needs NavigationInstaller",
            ["EnemySystem.TargetSelector -> SpawnSystem.INavmeshQuery"] = "EnemyInstaller needs NavigationInstaller (it registers the query)",
            ["EnvironmentSystem.AmbienceService -> WorldTimeSystem.WorldClock"] = "EnvironmentInstaller registers it only with a WorldTimeInstaller",
            ["RaidSystem.DeathTimeRule -> WorldTimeSystem.WorldClock"] = "RaidInstaller needs WorldTimeInstaller",
            ["RaidSystem.RaidDirector -> WorldTimeSystem.WorldClock"] = "RaidInstaller needs WorldTimeInstaller",
            ["RaidSystem.RaidSpawner -> SpawnSystem.SpawnService"] = "RaidInstaller needs SpawnInstaller",
            ["RobotSystem.RobotGroundLegs -> NavigationSystem.AstarPath"] = "RobotInstaller needs NavigationInstaller",
            ["RobotSystem.RobotManager -> WorldTimeSystem.WorldClock"] = "RobotInstaller needs WorldTimeInstaller",
            ["SleepSystem.SleepService -> WorldTimeSystem.WorldClock"] = "SleepInstaller needs WorldTimeInstaller",
        };

        [Test]
        public void DirectDependenciesOnOtherSceneSystems_AreDeclared()
        {
            SortedSet<string> found = Find();
            string[] undeclared = found.Where(edge => !Declared.ContainsKey(edge)).ToArray();
            string[] stale = Declared.Keys.Where(edge => !found.Contains(edge)).ToArray();
            Assert.IsEmpty(undeclared, "a scene system takes another one's service directly: TryResolve it instead, or make the " +
                "installer's Problem ask for that system and list the dependency here");
            Assert.IsEmpty(stale, "listed dependencies that no longer exist: remove them from Declared");
        }

        static SortedSet<string> Find()
        {
            var edges = new SortedSet<string>();
            IEnumerable<Assembly> game = AppDomain.CurrentDomain.GetAssemblies().Where(a =>
                a.GetName().Name.StartsWith("MB13.Aipocalypse") && !a.GetName().Name.Contains("Tests") && !a.GetName().Name.Contains("Editor"));
            foreach (Assembly assembly in game)
            foreach (Type type in assembly.GetTypes())
            {
                // Plain data (events, structs) isn't injected.
                string from = SystemOf(type);
                if (from == null || type.IsValueType || from == "Events")
                    continue;
                foreach (MethodBase method in Injected(type))
                foreach (ParameterInfo parameter in method.GetParameters())
                {
                    string to = SystemOf(parameter.ParameterType);
                    if (to != null && to != from && SceneSystems.Contains(to))
                        edges.Add($"{from}.{type.Name} -> {to}.{parameter.ParameterType.Name}");
                }
            }
            return edges;
        }

        static IEnumerable<MethodBase> Injected(Type type)
        {
            foreach (ConstructorInfo constructor in type.GetConstructors(BindingFlags.Public | BindingFlags.Instance))
                yield return constructor;
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                if (method.GetCustomAttributes(true).Any(a => a.GetType().Name == "InjectAttribute"))
                    yield return method;
        }

        static string SystemOf(Type type)
        {
            if (type.FullName == "AstarPath")
                return "NavigationSystem";
            if (type.IsGenericType || type.Namespace == null || !type.Namespace.StartsWith(Core))
                return null;
            string rest = type.Namespace.Substring(Core.Length);
            if (rest.StartsWith("PlayerSystem.Needs") || rest.StartsWith("GraphicsSystem.ScreenLooks"))
                return string.Join(".", rest.Split('.').Take(2));
            return rest.Split('.')[0];
        }
    }
}
