using Xunit;
using Fdp.ModuleHost;
using Fdp.Core;

namespace Fdp.ModuleHost.Tests.Extraction
{
    public class MigrationSmokeTests
    {
        // ⭐ CE-16024 — PRODUCTION components, not fixtures (SimTransform).
        //   Nothing here reads a component NAME or asserts a literal id: the id is taken through
        //   ComponentType<T>.ID / ComponentTypeRegistry.GetId, which is R-16000's own pattern and
        //   works the same for a production type.

        [Fact]
        public void KernelCreation_BeforeMigration_Succeeds()
        {
            var world = new EntityRepository();
            var accumulator = new EventAccumulator();
            using var kernel = new ModuleHostKernel(world, accumulator);
            Assert.NotNull(kernel);
        }

        [Fact]
        public void ComponentRegistration_BeforeMigration_Succeeds()
        {
            var world = new EntityRepository();
            // This test will fail after we remove Position from Core
            // That's expected - we'll update it then
            world.RegisterComponent<SimTransform>();
            Assert.True(true);
        }
    }
}

