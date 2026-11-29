using MB13.Aipocalypse.Core.Bootstrap;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace MB13.Aipocalypse.Core.NavigationSystem
{
    // Scene system: the scene's walkable graph (the Navigation prefab's AstarPath) and navmesh queries (NavmeshQuery, also
    // SpawnSystem's INavmeshQuery). Every walker (enemies, animals, robots, the dog) needs it; none needs the others.
    public sealed class NavigationInstaller : SceneInstaller
    {
        [SerializeField, Tooltip("AstarPath of the scene's Navigation prefab")] AstarPath _navigation;

        public override string Problem => _navigation == null ? "no AstarPath (Navigation prefab) assigned" : null;

        public override void Install(IContainerBuilder builder)
        {
            builder.RegisterInstance(_navigation);
            builder.Register<NavmeshQuery>(Lifetime.Singleton).AsImplementedInterfaces();
        }
    }
}
