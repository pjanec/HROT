using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Perception.Survey;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐ <c>CE-2555</c> / <c>CE-2556</c> (DA-104…DA-106, R-2166; 📄 DESIGN_Defend_And_Attack_Position.md §8c D-2o) — a defended HOUSE is held
    /// from inside, through every window that sees its sector.</summary>
    public partial class SquadManeuverTests
    {
        /// <summary>A house (building 3, non-solid): the box x 0…10, y 0…8, one storey, one room 0.4 m inside its walls.</summary>
        private static WorldSurveyPayload House(float x0 = 0, float y0 = 0, float x1 = 10, float y1 = 8)
        {
            var a = new WorldSurveyPayload { Kind = WorldSurveyKind.BuildingSurvey };
            a.Buildings.Add(new SurveyBuilding { Building = 3, CentreX = (x0 + x1) / 2, CentreY = (y0 + y1) / 2, Levels = { 0f } });
            a.Faces.Add(new SurveyFace { Building = 3, AX = x0, AY = y0, BX = x1, BY = y0, OutX = 0, OutY = -1 });
            a.Faces.Add(new SurveyFace { Building = 3, AX = x1, AY = y0, BX = x1, BY = y1, OutX = 1, OutY = 0 });
            a.Faces.Add(new SurveyFace { Building = 3, AX = x1, AY = y1, BX = x0, BY = y1, OutX = 0, OutY = 1 });
            a.Faces.Add(new SurveyFace { Building = 3, AX = x0, AY = y1, BX = x0, BY = y0, OutX = -1, OutY = 0 });
            a.Rooms.Add(new SurveyRoom { Building = 3, Index = 0, Indoors = true, FloorZ = 0f, CentreX = (x0 + x1) / 2, CentreY = (y0 + y1) / 2,
                                         Corners = new[] { x0 + 0.4f, y0 + 0.4f, x1 - 0.4f, y0 + 0.4f, x1 - 0.4f, y1 - 0.4f, x0 + 0.4f, y1 - 0.4f } });
            return a;
        }

        private static Vector3 Aim(Squad s, Entity sensor) => s.Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsSensor>(sensor).ContextPoint1;

        /// <summary>The squad's sector: an arc from <paramref name="origin"/> 330°–30° out to 200 m ⇒ its middle point 100 m north of it, its edges at
        /// 330° and 30°.</summary>
        private static void NorthArc(Squad s, Vector3 origin)
            => s.Repo.AddComponent(s.Commander, new Fdp.Toolkit.Behavior.Components.EngagementArea
            {
                ArcSet = 1, ArcOrigin = origin, LeftBearing = 330f, RightBearing = 30f, MaxRange = 200f, SetBy = BehaviorOrigin.Operator,
            });

        /// <summary>Every open ask answered with <paramref name="answer"/> (by site), the rest with nothing, for <paramref name="rounds"/> ticks.</summary>
        private static void AnswerAsks(Squad s, int rounds, Func<int, Entity, Vector3[]> answer)
        {
            for (int k = 0; k < rounds; k++)
            {
                foreach (int site in new[] { SquadDefendPlay.WindowSite, SquadDefendPlay.RoofSite, SquadDefendPlay.CoverSite })
                {
                    var q = DefendQuery(s, site);
                    if (!q.IsNull && !s.Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(q).IsReady) AnswerAll(s, q, answer(site, q));
                }
                s.Pause(0.25);
                s.Tick();
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2555</c> (DA-104) — the window ask at the sector's MIDDLE finds no window: it is asked again at the arc's LEFT edge (330° at
        /// mid-range) and then its RIGHT edge (30°), and the window the left-edge ask finds is a post. 📌 pc-defend-house: H1's only good window
        /// is 46° off its squad's sector point, so the one ask found none and Squad 2 stood about inside H1. 🔴 Red-proof: no edge passes ⇒ the
        /// second ask is never made ⇒ red.
        /// </summary>
        [Fact]
        public void CE2555_NoWindowSeesTheSectorsMiddle_TheWindowAskIsRepeatedAtItsEdges_AndAnEdgeWindowIsAPost()
        {
            var s = new Squad(members: 2);
            NorthArc(s, new Vector3(0, 20, 0));
            s.FrameSurvey = House(0, 15, 12, 26);   // a HOUSE defence (the edge windows count only there): the position and the window inside it
            s.Order("{\"Position\":[6,20,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick();
            for (int i = 0; i < 2; i++) s.Teleport(s.Members[i], new Vector3(4f + i, 20f, 0f));
            s.Tick(); s.Tick(); s.Tick();
            var aims = new System.Collections.Generic.List<Vector3>();
            var window = new Vector3(2, 25, 0);
            AnswerAsks(s, 40, (site, q) =>
            {
                if (site != SquadDefendPlay.WindowSite) return Array.Empty<Vector3>();
                aims.Add(Aim(s, q));
                return aims.Count == 2 ? new[] { window } : Array.Empty<Vector3>();
            });
            Assert.Equal(3, aims.Count);
            Assert.InRange(Vector3.Distance(aims[0], new Vector3(0, 120, 0)), 0f, 0.01f);   // the middle
            Assert.InRange(Vector3.Distance(aims[1], new Vector3(-50f, 20f + 86.6025f, 0)), 0f, 0.01f);   // 330°
            Assert.InRange(Vector3.Distance(aims[2], new Vector3(50f, 20f + 86.6025f, 0)), 0f, 0.01f);    // 30°
            var posts = s.Members.Select(m => PostureOf(s, m)).ToArray();
            Assert.Contains(posts, p => (Vector3)p.Post.Point == window && p.Post.Window);
        }

        /// <summary>
        /// ⭐ <c>CE-2555</c> (DA-104) — on OPEN ground (no house holds the position) the window ask is NOT repeated at the sector's edges: the line's
        /// own cover is its post, and two more asks would only delay it. 📐 pc-corridor-fight / of-platoon-attack: the extra asks put the centreline
        /// squads' cover posts past their first minute. 🔴 Red-proof: edges asked on open ground ⇒ three window asks ⇒ red.
        /// </summary>
        [Fact]
        public void CE2555_OnOpenGround_TheWindowAskIsNotRepeatedAtTheEdges()
        {
            var s = new Squad(members: 2);
            NorthArc(s, new Vector3(0, 20, 0));
            s.Order("{\"Position\":[6,20,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick();
            for (int i = 0; i < 2; i++) s.Teleport(s.Members[i], new Vector3(4f + i, 20f, 0f));
            s.Tick(); s.Tick(); s.Tick();
            int windowAsks = 0;
            var window = new Vector3(2, 25, 0);
            AnswerAsks(s, 40, (site, q) =>
                site == SquadDefendPlay.WindowSite ? (++windowAsks == 2 ? new[] { window } : Array.Empty<Vector3>())   // an edge window, were it asked
                : site == SquadDefendPlay.CoverSite ? new[] { new Vector3(3, 21, 0), new Vector3(9, 21, 0) }
                : Array.Empty<Vector3>());
            Assert.Equal(1, windowAsks);
            Assert.DoesNotContain(s.Members.Select(m => PostureOf(s, m)), p => (Vector3)p.Post.Point == window);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2555</c> / <c>CE-2556</c> (DA-105, DA-106) — a squad of three defends a HOUSE (its position inside the survey's house): only
        /// the house's window and the cover point inside it are posts — not another building's window nor the cover point outside its walls — and
        /// the man still without a post takes a SPARE room corner inside (a cover post, not an open one) 2.5 m from the others. 📌 pc-defend-house:
        /// Squad 2's cover posts lay outside H1 and the man left over stood upright mid-room for 180 s. 🔴 Red-proofs: the house filter off ⇒ a post
        /// outside the house; the spares off ⇒ the third man gets an OPEN dispersal spot.
        /// </summary>
        [Fact]
        public void CE2555_AHouseDefence_PostsOnlyInsideItsHouse_AndTheManLeftOverTakesASpareCornerInside()
        {
            var s = new Squad(members: 3);
            NorthArc(s, new Vector3(5, 4, 0));
            s.FrameSurvey = House();
            s.Order("{\"Position\":[5,4,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick();
            for (int i = 0; i < 3; i++) s.Teleport(s.Members[i], new Vector3(3f + 2f * i, 4f, 0f));
            s.Tick(); s.Tick(); s.Tick();
            var houseWindow = new Vector3(5, 7.25f, 0);
            AnswerAsks(s, 40, (site, q) =>
                site == SquadDefendPlay.WindowSite ? new[] { houseWindow, new Vector3(20, 7, 0) }   // the second: another building's window
                : site == SquadDefendPlay.CoverSite ? new[] { new Vector3(5, -3, 0), new Vector3(1.5f, 1.5f, 0) }   // the first: outside the walls
                : Array.Empty<Vector3>());
            var posts = s.Members.Select(m => PostureOf(s, m)).ToArray();
            Assert.All(posts, p => Assert.True(((Vector3)p.Post.Point).X > 0f && ((Vector3)p.Post.Point).X < 10f && ((Vector3)p.Post.Point).Y > 0f && ((Vector3)p.Post.Point).Y < 8f,
                                                $"a post outside the house: {(Vector3)p.Post.Point}"));
            Assert.Contains(posts, p => (Vector3)p.Post.Point == houseWindow && p.Post.Window);
            Assert.Contains(posts, p => (Vector3)p.Post.Point == new Vector3(1.5f, 1.5f, 0));
            var corners = new[] { new Vector3(0.4f, 0.4f, 0), new Vector3(9.6f, 0.4f, 0), new Vector3(9.6f, 7.6f, 0), new Vector3(0.4f, 7.6f, 0) };
            var spare = Assert.Single(posts, p => corners.Any(c => Vector3.Distance(c, p.Post.Point) < 0.01f));
            Assert.False(spare.Post.Open, "a spare is a cover post (crouched), not an open one");
            for (int i = 0; i < posts.Length; i++)
                for (int j = i + 1; j < posts.Length; j++)
                    Assert.True(Vector3.Distance(posts[i].Post.Point, posts[j].Post.Point) >= DefencePostPicker.SpacingMetres - 0.01f);
        }

        /// <summary>
        /// ⭐ <c>CE-2555</c> (DA-105) — the house offers NO post at all (its only window is another building's, its only cover point outside it): the
        /// cover point outside is taken. ⭐ <c>CE-2592</c> (user, 2026-12-20) — a house with no window that sees the sector is not a house defence,
        /// so the cover ask is made ONCE, over the whole radius. ⛔ SUPERSEDED: a house-only cover ask first, then a second, wider one (covers = 2).
        /// </summary>
        [Fact]
        public void CE2555_AHouseThatOffersNoPost_FallsBackToTheWiderRing()
        {
            var s = new Squad(members: 2);
            NorthArc(s, new Vector3(5, 4, 0));
            s.FrameSurvey = House();
            s.Order("{\"Position\":[5,4,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick();
            for (int i = 0; i < 2; i++) s.Teleport(s.Members[i], new Vector3(4f + 2f * i, 4f, 0f));
            s.Tick(); s.Tick(); s.Tick();
            int covers = 0;
            AnswerAsks(s, 40, (site, q) =>
                site == SquadDefendPlay.WindowSite ? new[] { new Vector3(20, 7, 0) }
                : site == SquadDefendPlay.CoverSite ? (++covers > 0 ? new[] { new Vector3(5, -3, 0) } : Array.Empty<Vector3>())
                : Array.Empty<Vector3>());
            Assert.Equal(1, covers);
            Assert.Contains(s.Members.Select(m => PostureOf(s, m)), p => (Vector3)p.Post.Point == new Vector3(5, -3, 0));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2592</c> (user, 2026-12-20: "The house that doesn't have any defendable points that can see the sector is not exactly
        /// defendable.") — a squad of three at a house whose windows do NOT see its sector (the window ask answers only another building's): it is
        /// not held as a house — the cover point OUTSIDE is a post, and the man left over gets no spare room corner (he disperses in the open).
        /// 📐 tut-4-defend-area: the squad sat in rooms of a row of houses with no window north and never saw the attack. 🔴 Red-proof: drop the
        /// rule ⇒ the house filter keeps the outside point out and a man takes a room corner.
        /// </summary>
        [Fact]
        public void CE2592_AHouseWithNoWindowOnTheSector_IsNotHeld_TheSquadFightsTheOpen()
        {
            var s = new Squad(members: 3);
            NorthArc(s, new Vector3(5, 4, 0));
            s.FrameSurvey = House();
            s.Order("{\"Position\":[5,4,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick();
            for (int i = 0; i < 3; i++) s.Teleport(s.Members[i], new Vector3(3f + 2f * i, 4f, 0f));
            s.Tick(); s.Tick(); s.Tick();
            var outside = new Vector3(5, 12, 0);
            AnswerAsks(s, 40, (site, q) =>
                site == SquadDefendPlay.WindowSite ? new[] { new Vector3(20, 7, 0) }   // another building's window only
                : site == SquadDefendPlay.CoverSite ? new[] { outside }
                : Array.Empty<Vector3>());
            var posts = s.Members.Select(m => PostureOf(s, m)).ToArray();
            Assert.Contains(posts, p => (Vector3)p.Post.Point == outside);
            var corners = new[] { new Vector3(0.4f, 0.4f, 0), new Vector3(9.6f, 0.4f, 0), new Vector3(9.6f, 7.6f, 0), new Vector3(0.4f, 7.6f, 0) };
            Assert.DoesNotContain(posts, p => corners.Any(c => Vector3.Distance(c, p.Post.Point) < 0.01f));
        }
        /// <summary>⭐ <c>CE-13358</c> — four men defending a straight trench's ten bays (0 … 22.5 m, every 2.5 m), posted (the defence takes the four nearest its point:
        /// 0, 2.5, 5, 7.5); then an identified enemy appears ON THE BOARDS at <paramref name="intruder"/>; the posts before and after a few ticks.</summary>
        private static (Vector3[] Bays, Vector3[] Before, Vector3[] After) TrenchDefence(Vector3 intruder)
        {
            var s = new Squad(members: 4);
            s.Holes = null;
            NorthArc(s, new Vector3(11, 4, 0));
            s.Order("{\"Position\":[11,4,0],\"SearchRadius\":30}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick();
            for (int i = 0; i < 4; i++) s.Teleport(s.Members[i], new Vector3(9f + 1.5f * i, 4f, 0f));
            s.Tick(); s.Tick(); s.Tick();
            var bays = Enumerable.Range(0, 10).Select(k => new Vector3(2.5f * k, 10f, -1.5f)).ToArray();
            s.Holes = bays;
            AnswerAsks(s, 40, (site, q) => site == SquadDefendPlay.CoverSite ? new[] { new Vector3(11, -3, 0) } : Array.Empty<Vector3>());
            var before = s.Members.Select(m => (Vector3)PostureOf(s, m).Post.Point).ToArray();
            var enemy = s.Repo.CreateEntity();
            s.Repo.AddComponent(enemy, new SimTransform { Position = intruder, Rotation = Quaternion.Identity });
            s.Pool(enemy, intruder, reporters: 1);
            for (int t = 0; t < 4; t++) s.Tick();
            return (bays, before, s.Members.Select(m => (Vector3)PostureOf(s, m).Post.Point).ToArray());
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13358</c> (TrenchDefend, Trench Fighting §5a; user: "they keep moving in the trenches, they keep fighting inside the trenches") — FALL BACK: an enemy
        /// on the boards at the trench's west end, beside the man in its first bay ⇒ that man moves to a bay at least 5 m further from him; every post still a bay.
        /// 🔴 Red-proof: the trench layer not called ⇒ he stays.
        /// </summary>
        [Fact]
        public void CE13358_AnEnemyInTheTrench_TheManWhoseBayHeReached_FallsBack()
        {
            var intruder = new Vector3(0.5f, 10f, -1.5f);
            var (bays, before, after) = TrenchDefence(intruder);
            int near = Array.FindIndex(before, b => Vector3.Distance(b, intruder) <= SquadDefendPlay.FallBackNearMetres);
            Assert.True(near >= 0, "a man is posted in the bay the enemy reaches");
            Assert.All(after, a => Assert.Contains(a, bays));
            Assert.True(Vector3.Distance(after[near], intruder) >= Vector3.Distance(before[near], intruder) + SquadDefendPlay.FallBackGainMetres - 0.01f,
                        "the man whose bay he reached falls back at least 5 m");
            for (int i = 0; i < 4; i++)   // ⭐ a DIRECTED move: nobody else leaves his bay (📐 before: the flank response shuffled all four round the bays)
                if (i != near) Near(before[i], after[i], $"man {i} keeps his bay");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13358</c> — REINFORCE: an enemy on the boards at the trench's FAR end (22.5 m), 15 m and more from every posted man ⇒ up to two of them come
        /// along the trench to free bays nearer him (never within 4 m of him); every post still a bay. 🔴 Red-proof: the trench layer not called ⇒ nobody moves.
        /// </summary>
        [Fact]
        public void CE13358_AnEnemyInTheTrench_TheFarSectionComesAlongToHelp()
        {
            var intruder = new Vector3(22.5f, 10f, -1.5f);
            var (bays, before, after) = TrenchDefence(intruder);
            Assert.All(after, a => Assert.Contains(a, bays));
            int came = Enumerable.Range(0, 4).Count(i => Vector3.Distance(after[i], intruder) < Vector3.Distance(before[i], intruder) - 3f
                                                           && Vector3.Distance(after[i], intruder) >= SquadDefendPlay.ReinforceNearestMetres);
            Assert.InRange(came, 1, SquadDefendPlay.Reinforcers);
            for (int i = 0; i < 4; i++)   // ⭐ nobody goes AWAY from him (📐 before: the flank response shuffled the squad round the bays)
                Assert.True(Vector3.Distance(after[i], intruder) <= Vector3.Distance(before[i], intruder) + 0.01f, $"man {i} does not move away from him");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13015</c> (DA-107, R-4406) — a squad of three defending a point with a TRENCH round it: the fighting-position ask answers three
        /// bays (the first twice — a bay's two lips are one point) and every man is posted in a bay, before any window or plain cover. 📐 front-trench-occupy:
        /// the squad stood round the trench, one man in a bay by chance. 🔴 Red-proof: no fighting-position stage ⇒ the cover point and dispersal spots.
        /// </summary>
        [Fact]
        public void CE13015_ASquadDefendingATrench_TakesUpItsBays()
        {
            var s = new Squad(members: 3);
            s.Holes = null;
            NorthArc(s, new Vector3(5, 4, 0));
            s.Order("{\"Position\":[5,4,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick();
            for (int i = 0; i < 3; i++) s.Teleport(s.Members[i], new Vector3(3f + 2f * i, 4f, 0f));
            s.Tick(); s.Tick(); s.Tick();
            var bays = new[] { new Vector3(0, 10, -1.5f), new Vector3(0, 10, -1.5f), new Vector3(6, 10, -1.5f), new Vector3(12, 10, -1.5f) };
            s.Holes = bays;
            AnswerAsks(s, 40, (site, q) =>
                site == SquadDefendPlay.CoverSite ? new[] { new Vector3(5, -3, 0) }
                : Array.Empty<Vector3>());
            var posts = s.Members.Select(m => (Vector3)PostureOf(s, m).Post.Point).ToArray();
            Assert.All(posts, p => Assert.Contains(p, bays));
            Assert.All(s.Members, m => Assert.True(PostureOf(s, m).Post.Hole));   // ⭐ CE-13040 — his move there may climb in
            Assert.Equal(3, posts.Distinct().Count());
        }
        /// <summary>
        /// ⭐⭐ <c>CE-13015</c> — the bay search covers the whole DEFENDED AREA, not a circle round the first man: a squad 20 m short of its trench (fired on
        /// there, DA-108) asks with its radius widened by that distance, and keeps only the bays inside the area — the three bays by the position are its
        /// posts, the one 30 m beyond the position is not. 📐 front-trench-occupy: the 30 m circle round the first man held 4 of ~24 bays.
        /// 🔴 Red-proofs (compiling mutants): the radius not widened ⇒ red; the area filter dropped ⇒ the far bay is a post ⇒ red.
        /// </summary>
        [Fact]
        public void CE13015_TheBaySearch_CoversTheDefendedArea_NotACircleRoundTheFirstMan()
        {
            var s = new Squad(members: 3);
            NorthArc(s, new Vector3(5, 20, 0));
            for (int i = 0; i < 3; i++) s.Teleport(s.Members[i], new Vector3(3f + 2f * i, 0f, 0f));
            var bays = new[] { new Vector3(-1, 24, -1.5f), new Vector3(5, 25, -1.5f), new Vector3(11, 24, -1.5f) };   // 6 m apart: posts keep 5 m (CE-2345)
            var far = new Vector3(5, 50, -1.5f);
            s.Holes = new[] { bays[0], bays[1], far, bays[2] };
            s.Order("{\"Position\":[5,20,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            for (int k = 0; k < 4; k++) s.Tick();
            s.Holes = null;   // hold the answer so the one-shot ask can be read
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
            float asked = 0f;
            for (int k = 0; k < 8 && asked == 0f; k++)
            {
                s.Tick();
                var hole = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(s.Repo, s.Commander, SquadDefendPlay.HoleSite);
                if (!hole.IsNull && s.Repo.IsAlive(hole)) asked = s.Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsSensor>(hole).SearchRadius;
            }
            float d = new Vector2(3f - 5f, 0f - 20f).Length();
            Assert.Equal(25f + d, asked, 1);
            s.Holes = new[] { bays[0], bays[1], far, bays[2] };
            AnswerAsks(s, 40, (site, q) => site == SquadDefendPlay.CoverSite ? new[] { new Vector3(5, 10, 0) } : Array.Empty<Vector3>());
            var posts = s.Members.Select(m => (Vector3)PostureOf(s, m).Post.Point).ToArray();
            Assert.All(posts, p => Assert.Contains(p, bays));
            Assert.DoesNotContain(far, posts);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13030</c> (D-16; Drone_War §6.2a) — ONE SKY WATCHER PER FIRETEAM: a six-man squad in two fireteams takes its posts; exactly one man
        /// of each team holds his post with the sky watch on; ten minutes later the watch has passed to another man of each team (the orders re-issued).
        /// 🔴 Red-proofs: everyone a watcher ⇒ red; the rota never moving ⇒ red.
        /// </summary>
        [Fact]
        public void CE13030_OneSkyWatcherPerFireteam_HandedOnEveryTenMinutes()
        {
            var s = new Squad(members: 7);   // ⭐ member 6 has no fireteam (the squad leader's place): ⛔ never a watcher beside two teams
            for (int i = 0; i < 6; i++)
                s.Repo.GetComponentRW<Fdp.Core.CommandHierarchy.UnitSubordinate>(s.Members[i]).FireTeam = i < 3 ? Fdp.Core.CommandHierarchy.FireTeam.A : Fdp.Core.CommandHierarchy.FireTeam.B;
            NorthArc(s, new Vector3(5, 20, 0));
            for (int i = 0; i < 7; i++) s.Teleport(s.Members[i], new Vector3(2f * i, 18f, 0f));
            s.Order("{\"Position\":[5,20,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            AnswerAsks(s, 60, (site, q) => Array.Empty<Vector3>());
            int[] Watchers() => Enumerable.Range(0, 7).Where(i => PostureOf(s, s.Members[i]).SkyWatch).ToArray();
            var first = Watchers();
            Assert.Single(first, i => i < 3);
            Assert.Single(first, i => i >= 3 && i < 6);
            Assert.DoesNotContain(6, first);
            // ⭐ time runs ON (steps under ResumeGapSeconds, so the "back from a pause" re-issue never fires): at the watch's end ONLY the rota's
            //   epoch changes — the orders must go out again for the watch to pass
            void RunFor(double seconds) { for (double t = 0; t < seconds; t += 0.4) { s.Pause(0.384); s.Tick(); } }
            RunFor(SquadManeuverRunner.SkyWatchRotateSeconds - 30);
            Assert.Equal(first, Watchers());
            RunFor(60);
            var second = Watchers();
            Assert.Single(second, i => i < 3);
            Assert.Single(second, i => i >= 3 && i < 6);
            Assert.DoesNotContain(6, second);
            Assert.NotEqual(first, second);
        }

        /// <summary>
        /// ⭐ <c>CE-13030</c> — the posture's sky-watch node keeps the <c>AirWatch</c> mark on the watcher HIMSELF, takes it off when the order no longer
        /// names him, and leaving the posture clears a mark it set (never one it did not). 🔴 Red-proof: the off branch dropped ⇒ the mark stays on.
        /// </summary>
        [Fact]
        public void CE13030_TheSkyWatchNode_KeepsTheMarkOnTheWatcher_AndClearsIt()
        {
            using var w = new EntityRepository();
            w.RegisterComponent<Fdp.Toolkit.Perception.Components.AirWatch>();
            var man = w.CreateEntity();
            var on = new SkyWatchParams { On = 1 };
            var ws = new SkyWatchState();
            SkyWatchNodes.Watch(ref on, ref ws, man, w);
            Assert.Equal(1, w.GetComponentRO<Fdp.Toolkit.Perception.Components.AirWatch>(man).On);
            var off = new SkyWatchParams { On = 0 };
            SkyWatchNodes.Watch(ref off, ref ws, man, w);
            Assert.Equal(0, w.GetComponentRO<Fdp.Toolkit.Perception.Components.AirWatch>(man).On);
            SkyWatchNodes.Watch(ref on, ref ws, man, w);
            SkyWatchNodes.Deactivate_Watch(ref on, ref ws, man, w);
            Assert.Equal(0, w.GetComponentRO<Fdp.Toolkit.Perception.Components.AirWatch>(man).On);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13015</c> — a trench's BAYS are taken at the post spacing (2.5 m), not spread like open cover posts (8 m / 5 m): six men and a
        /// 15 m stretch of trench with a bay every 2.5 m — every man gets a bay. 📐 front-trench-occupy: 16 bays answered, 4 men got one.
        /// 🔴 Red-proof: bays counted as cover posts again ⇒ only ~4 men fit.
        /// </summary>
        [Fact]
        public void CE13015_TrenchBays_AreTakenAtThePostSpacing_NotSpreadLikeOpenCover()
        {
            var s = new Squad(members: 6);
            NorthArc(s, new Vector3(5, 20, 0));
            for (int i = 0; i < 6; i++) s.Teleport(s.Members[i], new Vector3(2f * i, 10f, 0f));
            var trench = Enumerable.Range(0, 7).Select(k => new Vector3(-2.5f + 2.5f * k, 24f, -1.5f)).ToArray();
            s.Holes = trench;
            s.Order("{\"Position\":[5,20,0],\"SearchRadius\":30}", BehaviorNames.SquadDefend);
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
            AnswerAsks(s, 60, (site, q) => Array.Empty<Vector3>());
            var posts = s.Members.Select(m => (Vector3)PostureOf(s, m).Post.Point).ToArray();
            Assert.All(posts, p => Assert.Contains(p, trench));
            Assert.Equal(6, posts.Distinct().Count());
            // ⭐ and he arrives inside the bay's occupant radius, so he HOLDS it (not 0.9 m beside it, in the trench)
            Assert.All(s.Members, m => Assert.True(PostureOf(s, m).Advance.ArrivalRadius <= Fdp.Toolkit.Terrain.FightingPositions.OccupantRadius));
            // ⭐ and his post counts him ON it only inside the bay's occupant radius (the posture's occupy check reads the post radius)
            Assert.All(s.Members, m => Assert.True(PostureOf(s, m).Post.Radius > 0f && PostureOf(s, m).Post.Radius <= Fdp.Toolkit.Terrain.FightingPositions.OccupantRadius));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13015</c> — an answer holds the ~8 bays nearest its ASKER (16 points, one per lip), so one ask posts a squad on a short stretch
        /// and leaves the rest in the open; the men still without a post ask again from where they stand, while a round finds new bays. A 50 m
        /// trench, six men along 10 m: every man gets a bay, ≥ 2.5 m apart (the post spacing — bays are not spread like open cover). 📐 front-trench-occupy: 5 of 9 men got a bay. 🔴 Red-proof: one round only ⇒
        /// a man without a bay.
        /// </summary>
        [Fact]
        public void CE13015_MenLeftWithoutABay_AskAgain_FromWhereTheyStand()
        {
            var s = new Squad(members: 6);
            NorthArc(s, new Vector3(5, 20, 0));
            for (int i = 0; i < 6; i++) s.Teleport(s.Members[i], new Vector3(2f * i, 0f, 0f));
            var trench = Enumerable.Range(0, 21).Select(k => new Vector3(-20f + 2.5f * k, 24f, -1.5f)).ToArray();
            s.HolesNear = at => trench.OrderBy(b => Vector3.Distance(b, at)).Take(8).SelectMany(b => new[] { b, b }).ToArray();
            s.Order("{\"Position\":[5,20,0],\"SearchRadius\":30}", BehaviorNames.SquadDefend);
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
            AnswerAsks(s, 60, (site, q) => Array.Empty<Vector3>());
            var posts = s.Members.Select(m => (Vector3)PostureOf(s, m).Post.Point).ToArray();
            Assert.All(posts, p => Assert.Contains(p, trench));
            for (int i = 0; i < posts.Length; i++)
                for (int j = i + 1; j < posts.Length; j++) Assert.True(Vector3.Distance(posts[i], posts[j]) >= DefencePostPicker.SpacingMetres - 1e-3f, $"{posts[i]} {posts[j]}");   // bays: the post spacing (CE-13015)
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2604</c> — two men standing BEHIND the stretch of trench the first round gave out still get a bay: a later round asks at an END of the
        /// bays already taken (nearest that end), not round the man — asked round him it returned the same eight bays and the rounds stopped.
        /// 📐 <c>tut-m1-ground</c>: 6 of ~24 bays posted, two men left holding in the open 35 m behind. 🔴 Red-proof: ask round the man ⇒ two without a bay.
        /// </summary>
        [Fact]
        public void CE2604_MenBehindTheTakenStretch_StillGetABay_TheNextRoundAsksAtItsEnd()
        {
            var s = new Squad(members: 10);
            NorthArc(s, new Vector3(4, 20, 0));
            s.Teleport(s.Members[0], new Vector3(4f, 20f, 0f));
            for (int i = 1; i < 8; i++) s.Teleport(s.Members[i], new Vector3(-6f + 2.5f * i, 20f, 0f));
            s.Teleport(s.Members[8], new Vector3(3f, -12f, 0f));   // 36 m back, behind the middle of the stretch round 1 gives out
            s.Teleport(s.Members[9], new Vector3(5f, -12f, 0f));
            var trench = Enumerable.Range(0, 21).Select(k => new Vector3(-20f + 2.5f * k, 24f, -1.5f)).ToArray();
            s.HolesNear = at => trench.OrderBy(b => Vector3.Distance(b, at)).Take(8).SelectMany(b => new[] { b, b }).ToArray();
            s.Order("{\"Position\":[4,20,0],\"SearchRadius\":30}", BehaviorNames.SquadDefend);
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
            AnswerAsks(s, 80, (site, q) => Array.Empty<Vector3>());
            var posts = s.Members.Select(m => (Vector3)PostureOf(s, m).Post.Point).ToArray();
            Assert.All(posts, p => Assert.Contains(p, trench));   // ★ all ten in the trench, the two from behind included
            for (int i = 0; i < posts.Length; i++)
                for (int j = i + 1; j < posts.Length; j++) Assert.True(Vector3.Distance(posts[i], posts[j]) >= DefencePostPicker.SpacingMetres - 1e-3f, $"{posts[i]} {posts[j]}");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13206</c> — a trench whose bays are CLOSER than the post spacing (2.25 m): nine men, each answer the 16 bays nearest the ask —
        /// every man gets a bay, the ninth included. 📐 front-trench-occupy: the first round's 16 bays filled the post list (capacity 16), only 8 men
        /// fit them at 2.5 m, and the end round's new bays had no room ⇒ the A Rifleman held in the open 25 m behind. 🔴 Red-proof: store every
        /// answered bay ⇒ a man without one.
        /// </summary>
        [Fact]
        public void CE13206_BaysCloserThanThePostSpacing_DoNotFillThePostList_TheNinthManGetsABay()
        {
            var s = new Squad(members: 9);
            NorthArc(s, new Vector3(5, 20, 0));
            for (int i = 0; i < 8; i++) s.Teleport(s.Members[i], new Vector3(-3f + 2f * i, 14f, 0f));
            s.Teleport(s.Members[8], new Vector3(2f, -5f, 0f));   // 25 m behind the trench
            var trench = Enumerable.Range(0, 27).Select(k => new Vector3(-25f + 2.25f * k, 24f, -1.5f)).ToArray();
            s.HolesNear = at => trench.OrderBy(b => Vector3.Distance(b, at)).Take(16).ToArray();
            s.Order("{\"Position\":[5,20,0],\"SearchRadius\":30}", BehaviorNames.SquadDefend);
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
            AnswerAsks(s, 80, (site, q) => Array.Empty<Vector3>());
            var posts = s.Members.Select(m => (Vector3)PostureOf(s, m).Post.Point).ToArray();
            Assert.All(posts, p => Assert.Contains(p, trench));   // ★ all nine in the trench
            for (int i = 0; i < posts.Length; i++)
                for (int j = i + 1; j < posts.Length; j++) Assert.True(Vector3.Distance(posts[i], posts[j]) >= DefencePostPicker.SpacingMetres - 1e-3f, $"{posts[i]} {posts[j]}");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13015</c> (DA-108) — a squad 16 m short of its defended point but inside its area (radius 25): marching in while quiet; once
        /// it is FIRED ON it stops the march and takes its posts from where it stands (the post asks go out). 📐 front-trench-occupy: fired on 20 m
        /// short of its trench, the march never arrived and the squad stood in the open for 180 s. 🔴 Red-proof: drop the rule ⇒ still Moving.
        /// </summary>
        [Fact]
        public void CE13015_ASquadFiredOnInsideItsArea_StopsMarching_AndTakesItsPosts()
        {
            var s = new Squad(members: 3);
            NorthArc(s, new Vector3(5, 20, 0));
            for (int i = 0; i < 3; i++) s.Teleport(s.Members[i], new Vector3(3f + 2f * i, 4f, 0f));
            s.Order("{\"Position\":[5,20,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            for (int k = 0; k < 6; k++) s.Tick();
            Assert.Equal(Fdp.Toolkit.Squad.Maneuvers.SquadDefendManeuver.PhaseMoving, s.Phase);   // quiet: the march goes on
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
            for (int k = 0; k < 6; k++) s.Tick();
            Assert.Equal(Fdp.Toolkit.Squad.Maneuvers.SquadDefendManeuver.PhasePosting, s.Phase);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13017</c> — the march IN to a defended point the lead cannot step onto (a trench's floor): stuck 4 m short, INSIDE the area,
        /// he has arrived — the squad takes its posts, and the lead is NOT handed on. Stuck 25 m short (outside the 12 m area) he is still handed
        /// on (CE-5051). 📐 front-trench-exit: each hand-over re-slotted the squad behind the next lead and it crept 100 m south of its trench.
        /// 🔴 Red-proof: drop the near-enough arrival ⇒ the near lead is handed on and the squad stays Moving.
        /// </summary>
        [Fact]
        public void CE13017_AMarchLeadStuckInsideTheDefendedArea_HasArrived_NotHandedOn()
        {
            static Entity LeadOf(Squad q) => q.LastOrders().First(kv => Vector2.Distance(new Vector2(kv.Value.Objective.X, kv.Value.Objective.Y), new Vector2(5f, 20f)) < 0.5f).Key;
            Squad Start()
            {
                var q = new Squad(members: 3);
                NorthArc(q, new Vector3(5, 20, 0));
                for (int i = 0; i < 3; i++) q.Teleport(q.Members[i], new Vector3(3f + 2f * i, -10f, 0f));
                q.Order("{\"Position\":[5,20,0],\"SearchRadius\":12}", BehaviorNames.SquadDefend);
                for (int k = 0; k < 6; k++) q.Tick();
                Assert.Equal(Fdp.Toolkit.Squad.Maneuvers.SquadDefendManeuver.PhaseMoving, q.Phase);
                return q;
            }
            var near = Start();
            var lead = LeadOf(near);
            near.Teleport(lead, new Vector3(5f, 16f, 0f));   // the lip: 4 m short, inside the 12 m area, and no further
            foreach (var m in near.Members) if (m != lead) near.Teleport(m, new Vector3(m == near.Members[0] || (lead == near.Members[0] && m == near.Members[1]) ? 2f : 8f, 12f, 0f));   // the others close behind (not lagging: no halt)
            for (int k = 0; k < 400; k++) near.Tick();      // > LeadStuckSeconds (5 s): stuck — and NOT handed on
            Assert.Equal(lead, LeadOf(near));
            for (int k = 0; k < 1300; k++) near.Tick();     // the march's settle (SettleSeconds 20 s): it ends, the squad posts
            Assert.NotEqual(Fdp.Toolkit.Squad.Maneuvers.SquadDefendManeuver.PhaseMoving, near.Phase);

            var far = Start();
            var farLead = LeadOf(far);
            far.Teleport(farLead, new Vector3(5f, -5f, 0f));   // stuck 25 m short: outside the area (the others 5 m behind: no halt)
            for (int k = 0; k < 900; k++) far.Tick();
            Assert.NotEqual(farLead, LeadOf(far));             // ⭐ CE-5051 — handed on, as before
            Assert.Equal(Fdp.Toolkit.Squad.Maneuvers.SquadDefendManeuver.PhaseMoving, far.Phase);
        }
    }
}
