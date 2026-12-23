using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Replication.Systems
{
    [UpdateInPhase(SystemPhase.PostSimulation)]
    [TickMode(TickPolicy.EveryFrame)]
    public class SubEntityCleanupSystem : IEcsModuleSystem
    {
        private EntityQuery? _partQuery;

        public void Execute(ISimulationView view, float dt)
        {
            // Main-thread PostSimulation: safe to cast.
            if (view is not EntityRepository repo) return;

            EnsureQueriesInitialized(repo);

            // ⭐ CE-4982 — 0 B per steady frame (it now runs on every host, the editor included): the dead parts are gathered into a reused buffer and
            //   destroyed after the walk. ⛔ Was a `new EntityCommandBuffer()` every frame.
            _dead.Clear();
            foreach (var entity in _partQuery!)
            {
                var meta = repo.GetComponent<PartMetadata>(entity);
                if (!repo.IsAlive(meta.ParentEntity))
                    _dead.Add(entity);
            }
            for (int i = 0; i < _dead.Count; i++)
                if (repo.IsAlive(_dead[i])) repo.DestroyEntity(_dead[i]);
        }

        [Fdp.Core.FrameScratch("this pass's dead parts: cleared before the walk, destroyed after it")]
        private readonly System.Collections.Generic.List<Entity> _dead = new();

        private void EnsureQueriesInitialized(EntityRepository repo)
        {
            if (_partQuery != null) return;

            _partQuery = repo.Query()
                .With<PartMetadata>()
                .Build();
        }
    }
}
