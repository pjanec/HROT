using System;
using System.Collections.Generic;
using System.IO;
using Hrot.Gameplay;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐ CE-4815 C-2b (§19a.6 CF-4 / RV-5) — <see cref="JoinedGameplayWire"/>: ONE server wire over a DDS side and an in-process hub side. The two sides are stood in by two <see cref="LocalGameplayHub"/> server ends (each IS an
    /// <see cref="IGameplayWire"/>), so the rails run without a DDS participant. 🔴 Red-proof (compiles): <c>Requests</c> reading only the first side ⇒ <c>Requests_OnEitherSide_ReachTheProcessor</c> red.
    /// </summary>
    public sealed class JoinedGameplayWireTests
    {
        private static List<GameplaySample<T>> Take<T>(IGameplayIn<T> r) { var l = new List<GameplaySample<T>>(); r.TakeInto(l); return l; }

        private sealed class NoEnds : IGameplayWire
        {
            public IGameplayIn<DeployRequestMessage>? Requests => null; public IGameplayOut<DeployStatusMessage>? Status => null; public IGameplayOut<DeployOfferMessage>? Offers => null; public IGameplayOut<PlayerSlotMessage>? SlotWriter => null;
            public IGameplayOut<DeployRequestMessage>? RequestWriter => null; public IGameplayIn<DeployStatusMessage>? StatusReader => null; public IGameplayIn<DeployOfferMessage>? OfferReader => null; public IGameplayIn<PlayerSlotMessage>? SlotReader => null;
        }

        [Fact]
        public void Requests_OnEitherSide_ReachTheProcessor()
        {
            var ddsHub = new LocalGameplayHub(); var localHub = new LocalGameplayHub();
            var joined = new JoinedGameplayWire(ddsHub.ServerEnd(), localHub.ServerEnd());
            ddsHub.ClientEnd().RequestWriter!.Write(new DeployRequestMessage { RequestId = "remote", StationNodeId = 5 });   // a remote player
            localHub.ClientEnd().RequestWriter!.Write(new DeployRequestMessage { RequestId = "own", StationNodeId = 1 });    // the node's own station seat
            var got = Take(joined.Requests!);
            Assert.Equal(new[] { "remote", "own" }, new[] { got[0].Data.RequestId, got[1].Data.RequestId });
            Assert.Empty(Take(joined.Requests!));   // taken once
        }

        [Fact]
        public void StatusOffersAndSlots_ReachBothSides()
        {
            var ddsHub = new LocalGameplayHub(); var localHub = new LocalGameplayHub();
            var dClient = ddsHub.ClientEnd(); var lClient = localHub.ClientEnd();
            var joined = new JoinedGameplayWire(ddsHub.ServerEnd(), localHub.ServerEnd());
            joined.Status!.Write(new DeployStatusMessage { StationNodeId = 7, RequestId = "r", Accepted = true });
            joined.Offers!.Write(new DeployOfferMessage { UnitNetId = 3, SlotName = "u", Side = 1 });
            joined.SlotWriter!.Write(new PlayerSlotMessage { StationNodeId = 7, Name = "s", State = 1 });
            foreach (var c in new[] { dClient, lClient })
            {
                Assert.Equal("r", Assert.Single(Take(c.StatusReader!)).Data.RequestId);
                Assert.Equal(3, Assert.Single(Take(c.OfferReader!)).Data.UnitNetId);
                Assert.Equal(7, Assert.Single(Take(c.SlotReader!)).Data.StationNodeId);
            }
            joined.Status.DisposeInstance(new DeployStatusMessage { StationNodeId = 7 });   // the end of an instance reaches both too
            Assert.False(Assert.Single(Take(dClient.StatusReader!)).Alive); Assert.False(Assert.Single(Take(lClient.StatusReader!)).Alive);
        }

        [Fact]
        public void TheServersSlotReader_ReadsBothSides_AndThePlayerEndsAreNull()
        {
            var ddsHub = new LocalGameplayHub(); var localHub = new LocalGameplayHub();
            var dServer = ddsHub.ServerEnd(); var lServer = localHub.ServerEnd();
            var joined = new JoinedGameplayWire(dServer, lServer);
            dServer.SlotWriter!.Write(new PlayerSlotMessage { StationNodeId = 4, Name = "a", State = 1 });
            lServer.SlotWriter!.Write(new PlayerSlotMessage { StationNodeId = 9, Name = "b", State = 1 });
            var slots = Take(joined.SlotReader!);
            Assert.Equal(new[] { 4, 9 }, new[] { slots[0].Data.StationNodeId, slots[1].Data.StationNodeId });
            Assert.Null(joined.RequestWriter); Assert.Null(joined.StatusReader); Assert.Null(joined.OfferReader);
        }

        [Fact]
        public void ASideWithNoEnds_LeavesTheOtherAlone()
        {
            var hub = new LocalGameplayHub();
            var joined = new JoinedGameplayWire(new NoEnds(), hub.ServerEnd());   // a node with no DDS participant
            hub.ClientEnd().RequestWriter!.Write(new DeployRequestMessage { RequestId = "own" });
            Assert.Equal("own", Assert.Single(Take(joined.Requests!)).Data.RequestId);
            Assert.Null(new JoinedGameplayWire(new NoEnds(), new NoEnds()).Requests);
        }

        [Fact]
        public void TheLocalPackIsUnchanged_AndAPackIsNeverLocalAndJoined()
        {
            Assert.Throws<ArgumentException>(() => new GameplayServerPack(local: true, joined: true));
            _ = new GameplayServerPack(local: true); _ = new GameplayServerPack(joined: true); _ = new GameplayServerPack();
            // the CGF bootstrapper asks for the joined pack — always (RV-5: no host branch, no "when it hosts the bundle")
            string src = File.ReadAllText(Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!, "Hrot/Subsystems/Hrot.CGF/CgfNodeBootstrapper.cs"));
            Assert.Contains("joined: true", src);
        }
    }
}
