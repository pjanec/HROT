using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Squad.Command;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13499</c> (📄 docs/designs/city-life/DESIGN_Dispatch_Radio.md) — an incident HQ's radio: once a tick, after the book has changed, it NOTES what its units did (came on scene, went away)
    /// and, when the channel is free, SAYS the next thing not said yet. ⭐ What is not said yet is the queue: the flags stand in the book itself, so nothing is queued twice and nothing is lost.
    /// <para>The order: the answer to what was just said · the calls · what units ask for · who is sent · who arrived · who is done; within each the older incident first.</para>
    /// <para>⛔ It decides nothing and changes no order (R-4212: it writes only the HQ's own book; the line goes out after the phase). 0 B on a tick that says nothing.</para>
    /// </summary>
    public static class IncidentRadio
    {
        /// <summary>A vehicle this far from the scene, having been there, has left it (m).</summary>
        public const float LeftM = 120f;
        /// <summary>A helicopter is over the scene within this of it: the marksman's small circle, a watching machine's wide one (m).</summary>
        public const float HunterOverM = 110f, WatcherOverM = 450f;

        public static void Tick(ref IncidentBook book, Entity self, EntityRepository world, SimInstant now, float onSceneM)
        {
            bool open = false;
            for (int i = 0; i < IncidentBook.Capacity; i++) open |= book.Slots[i].State != IncidentState.None;
            if (!open) return;
            if (world.HasComponent<UnitRoster>(self)) Note(ref book, self, world, onSceneM);
            if (now < book.RadioFreeAt || !Next(ref book, self, world, out var line, out var from, out var to, out var subject)) return;
            book.RadioFreeAt = (SimInstant)(now.Seconds + DispatchRadio.SecondsOf(line.Kind) + DispatchRadio.GapSeconds);
            Say(world, self, line, from, to, subject, now);
        }

        private static void Say(EntityRepository world, Entity self, CommandReport line, Entity from, Entity to, Entity subject, SimInstant now)
        {
            if (!world.Bus.IsRegisteredManaged<SquadReportNotification>()) return;
            line.ObservedAt = now;
            Objectives.RuleAfterPhase.Run(world, self, w => w.Bus.PublishManaged(new SquadReportNotification
            {
                FromUnit = from, ToUnit = to, Subject = subject, Report = line, SentAt = now,
            }));
        }

        // ── what the units did ───────────────────────────────────────────────────────────────────────────────────

        private static void Note(ref IncidentBook book, Entity self, EntityRepository world, float onSceneM)
        {
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int r = 0; r < roster.Count; r++)
            {
                var g = roster.SubordinateEntities[r];
                if (g.IsNull || !world.IsAlive(g)) continue;
                var v = SupportCommandBehavior.CarOf(world, g);
                if (v.IsNull) v = g;   // a bare fire engine is its own
                if (!CombatLife.IsAlive(world, v) || !world.HasComponent<SimTransform>(v)) continue;
                int id = CommandPictureOps.NetIdOf(world, v);
                for (int i = 0; i < IncidentBook.Capacity; i++)
                {
                    ref var p = ref book.Slots[i];
                    if (p.State is IncidentState.None or IncidentState.Closed) continue;
                    for (int u = 0; u < p.UnitCount; u++)
                        if (p.Units[u] == id) Note(ref p, u, v, world, onSceneM);
                }
            }
        }

        private static void Note(ref IncidentPicture p, int u, Entity v, EntityRepository world, float onSceneM)
        {
            var said = (RadioSaid)p.UnitRadio[u];
            var at = (Vector3)world.GetComponentRO<SimTransform>(v).Position;
            float off = Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(p.Point.X, p.Point.Y));
            if ((said & RadioSaid.CameOnScene) == 0)
            {
                if (IsThere(in p, v, world, off, onSceneM)) p.UnitRadio[u] |= (byte)RadioSaid.CameOnScene;
            }
            else if ((said & RadioSaid.WentAway) == 0 && !p.Ordered(p.Units[u], IncidentOrders.GaveFollow) && !SupportCommandBehavior.IsAircraft(world, v)
                     && off > LeftM && !IncidentScene.Standing(world, v)) p.UnitRadio[u] |= (byte)RadioSaid.WentAway;
            if (p.Ordered(p.Units[u], IncidentOrders.GaveHome)) p.UnitRadio[u] |= (byte)RadioSaid.WentAway;
        }

        /// <summary>It stands at its place, or near the scene; a helicopter is over it.</summary>
        private static bool IsThere(in IncidentPicture p, Entity v, EntityRepository world, float off, float onSceneM)
        {
            if (SupportCommandBehavior.IsAircraft(world, v)) return off <= (p.LargeAnimal != 0 ? HunterOverM : WatcherOverM);
            if (!IncidentScene.Standing(world, v)) return false;
            if (off <= onSceneM) return true;
            var service = SupportCommandBehavior.ServiceOf(world, v)?.Service;
            return service is EmergencyService.Police or EmergencyService.Ambulance or EmergencyService.ArmedResponse
                   && IncidentMachine.OnScene(in p, world, v, service == EmergencyService.Ambulance ? SupportAsset.Ambulance : SupportAsset.Police);
        }

        // ── what is said next ────────────────────────────────────────────────────────────────────────────────────

        private static bool Next(ref IncidentBook book, Entity self, EntityRepository world, out CommandReport line, out Entity from, out Entity to, out Entity subject)
        {
            for (int step = 0; step < 6; step++)
                for (int k = 0, last = 0; k < IncidentBook.Capacity; k++)
                {
                    int i = Older(in book, last);
                    if (i < 0) break;
                    last = book.Slots[i].Id;
                    if (Next(ref book, i, step, self, world, out line, out from, out to, out subject)) return true;
                }
            line = default; from = to = subject = Entity.Null;
            return false;
        }

        /// <summary>The slot with the smallest incident number above <paramref name="last"/>, or −1.</summary>
        private static int Older(in IncidentBook book, int last)
        {
            int best = -1;
            for (int i = 0; i < IncidentBook.Capacity; i++)
                if (book.Slots[i].State != IncidentState.None && book.Slots[i].Id > last && (best < 0 || book.Slots[i].Id < book.Slots[best].Id)) best = i;
            return best;
        }

        private static bool Next(ref IncidentBook book, int slot, int step, Entity self, EntityRepository world, out CommandReport line, out Entity from, out Entity to, out Entity subject)
        {
            ref var p = ref book.Slots[slot];
            line = default; from = to = subject = Entity.Null;
            switch (step)
            {
                case 1:
                    if (p.CallSaid != 0) return false;
                    p.CallSaid = 1;
                    from = UnitOf(world, p.CallerNetId); to = self;
                    if (from.IsNull) from = self;   // who called is gone, or nobody can say
                    line = Said(ReportKind.CallReceived, (byte)p.Kind, in p);
                    return true;
                case 2:
                    for (int bit = (int)RadioHelp.AskedAmbulance; bit <= (int)RadioHelp.AskedPolice; bit <<= 1)
                    {
                        var help = (RadioHelp)bit;
                        if ((p.HelpAsked & help) == 0 || (p.HelpSaid & help) != 0) continue;
                        p.HelpSaid |= help;
                        int by = help == RadioHelp.AskedAmbulance ? p.AmbulanceAskedBy : help == RadioHelp.AskedFire ? p.FireAskedBy : p.PoliceAskedBy;
                        int asks = IndexOfSender(in p, self, world, by);
                        if (asks < 0) continue;
                        from = UnitOf(world, self, p.Units[asks]); to = self; subject = from;
                        if (from.IsNull || !Name(ref book, slot, asks, from, self, world, out var word)) continue;
                        line = Said(ReportKind.HelpRequested, (byte)(help == RadioHelp.AskedAmbulance ? RequestKind.Casevac : help == RadioHelp.AskedFire ? RequestKind.FireService : RequestKind.Police), in p);
                        line.Phase = (ushort)word; line.Count = p.UnitNumber[asks];
                        return true;
                    }
                    return false;
                default:
                    for (int u = 0; u < p.UnitCount; u++)
                    {
                        var said = (RadioSaid)p.UnitRadio[u];
                        if (!Owes(said, step, p.State, out var kind, out var mark)) continue;
                        var unit = UnitOf(world, self, p.Units[u]);
                        if (unit.IsNull || !CombatLife.IsAlive(world, unit) || !Name(ref book, slot, u, unit, self, world, out var word))
                        {
                            p.UnitRadio[u] |= (byte)(RadioSaid.SaidDispatch | RadioSaid.SaidAck | RadioSaid.SaidOnScene | RadioSaid.SaidClear);   // gone, or not a unit that answers Control (the news): nothing more is said of it
                            continue;
                        }
                        p.UnitRadio[u] |= (byte)mark;
                        bool order = kind == ReportKind.UnitDispatched;
                        from = order ? self : unit; to = order ? unit : self; subject = unit;
                        line = Said(kind, (byte)p.Kind, in p);
                        line.Phase = (ushort)word; line.Count = p.UnitNumber[u];
                        return true;
                    }
                    return false;
            }
        }

        /// <summary>Does a unit still have the line of this <paramref name="step"/> to say.</summary>
        private static bool Owes(RadioSaid said, int step, IncidentState state, out ReportKind kind, out RadioSaid mark)
        {
            bool over = (said & RadioSaid.WentAway) != 0 || state == IncidentState.Closed;
            (kind, mark) = step switch
            {
                0 => (ReportKind.DispatchAck, RadioSaid.SaidAck),
                3 => (ReportKind.UnitDispatched, RadioSaid.SaidDispatch),
                4 => (ReportKind.UnitOnScene, RadioSaid.SaidOnScene),
                _ => (ReportKind.UnitClear, RadioSaid.SaidClear),
            };
            if ((said & mark) != 0) return false;
            return step switch
            {
                0 => (said & RadioSaid.SaidDispatch) != 0,
                3 => true,
                4 => (said & RadioSaid.CameOnScene) != 0,
                _ => over && (said & (RadioSaid.CameOnScene | RadioSaid.SaidOnScene)) != RadioSaid.CameOnScene,   // one that came says so before it says it is done
            };
        }

        private static CommandReport Said(ReportKind kind, byte subtype, in IncidentPicture p) => new() { Kind = kind, Subtype = subtype, At = p.Point };

        private static Entity UnitOf(EntityRepository world, int netId)
            => netId == 0 ? Entity.Null : Fdp.Toolkit.Replication.Services.NetworkIdResolver.ResolveNetworkId(world, netId);

        /// <summary>A unit of the book: the vehicle in the HQ's roster, else (it has left it) whoever has the id.</summary>
        private static Entity UnitOf(EntityRepository world, Entity self, int netId)
        {
            if (netId == 0 || !world.HasComponent<UnitRoster>(self)) return UnitOf(world, netId);
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g)) continue;
                var v = SupportCommandBehavior.CarOf(world, g);
                if (v.IsNull) v = g;
                if (CommandPictureOps.NetIdOf(world, v) == netId) return v;
            }
            return UnitOf(world, netId);
        }

        /// <summary>Which unit of the incident <paramref name="by"/> is: itself, its group, or a man of either; −1 when none.</summary>
        private static int IndexOfSender(in IncidentPicture p, Entity self, EntityRepository world, int by)
        {
            for (int u = 0; u < p.UnitCount; u++) if (p.Units[u] == by) return u;
            for (int c = 0; c < p.CrewCount; c++)
                if (world.IsAlive(p.Crew[c]) && CommandPictureOps.NetIdOf(world, p.Crew[c]) == by)
                    for (int u = 0; u < p.UnitCount; u++) if (p.Units[u] == p.CrewUnit[c]) return u;
            if (!world.HasComponent<UnitRoster>(self)) return -1;
            var sender = UnitOf(world, by);
            var group = !sender.IsNull && world.HasComponent<UnitSubordinate>(sender) ? world.GetComponentRO<UnitSubordinate>(sender).Commander : Entity.Null;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
            {
                var g = roster.SubordinateEntities[i];
                if (g.IsNull || !world.IsAlive(g) || g != group && CommandPictureOps.NetIdOf(world, g) != by) continue;
                var v = SupportCommandBehavior.CarOf(world, g);
                if (v.IsNull) continue;
                int id = CommandPictureOps.NetIdOf(world, v);
                for (int u = 0; u < p.UnitCount; u++) if (p.Units[u] == id) return u;
            }
            return -1;
        }

        // ── callsigns (DR-5) ─────────────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// The unit's callsign, given when it is first spoken to and kept: the number in its own name when that IS the callsign ("Patrol 2"), else the one it has in another incident of the book, else the
        /// smallest no other unit has. False = it has none (a news helicopter does not answer to Control).
        /// </summary>
        private static bool Name(ref IncidentBook book, int slot, int u, Entity unit, Entity self, EntityRepository world, out RadioCall word)
        {
            word = WordOf(world, unit);
            if (word == RadioCall.NoCallsign) return false;
            ref var p = ref book.Slots[slot];
            if (p.UnitNumber[u] != 0) return true;
            int own = NumberOf(world, unit, word);
            if (own == 0)
                for (int i = 0; i < IncidentBook.Capacity && own == 0; i++)
                    if (i != slot && book.Slots[i].State != IncidentState.None)
                        for (int o = 0; o < book.Slots[i].UnitCount; o++) if (book.Slots[i].Units[o] == p.Units[u]) { own = book.Slots[i].UnitNumber[o]; break; }
            if (own == 0) { own = 1; while (own < byte.MaxValue && Taken(in book, self, world, word, own)) own++; }
            p.UnitNumber[u] = (byte)own;
            return true;
        }

        private static bool Taken(in IncidentBook book, Entity self, EntityRepository world, RadioCall word, int number)
        {
            for (int i = 0; i < IncidentBook.Capacity; i++)
            {
                if (book.Slots[i].State == IncidentState.None) continue;
                for (int o = 0; o < book.Slots[i].UnitCount; o++)
                    if (book.Slots[i].UnitNumber[o] == number && UnitOf(world, self, book.Slots[i].Units[o]) is { IsNull: false } other && WordOf(world, other) == word) return true;
            }
            if (!world.HasComponent<UnitRoster>(self)) return false;
            ref readonly var roster = ref world.GetComponentRO<UnitRoster>(self);
            for (int i = 0; i < roster.Count; i++)
                if (roster.SubordinateEntities[i] is var g && !g.IsNull && world.IsAlive(g) && NumberOf(world, g, word) == number) return true;
            return false;
        }

        private static RadioCall WordOf(EntityRepository world, Entity unit)
        {
            var service = SupportCommandBehavior.ServiceOf(world, unit)?.Service;
            if (service is null or EmergencyService.News) return RadioCall.NoCallsign;
            if (SupportCommandBehavior.IsAircraft(world, unit)) return RadioCall.RescueCall;
            return service switch { EmergencyService.Ambulance => RadioCall.AmbulanceCall, EmergencyService.Fire => RadioCall.EngineCall, _ => RadioCall.Patrol };
        }

        private static int NumberOf(EntityRepository world, Entity unit, RadioCall word)
        {
            if (!world.IsComponentTypeRegistered<EntityInfo>() || !world.HasComponent<EntityInfo>(unit)) return 0;
            Span<char> name = stackalloc char[64];
            int n = world.GetComponentRO<EntityInfo>(unit).Name.CopyTo(name);
            return DispatchRadio.NumberInName(name[..n], word);
        }
    }
}
