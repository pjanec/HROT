using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Combat.Components;
using Fbt;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Common;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13320</c> (Living City S4; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §22.3) — THE CORDON'S EXPLICIT
    /// WARNING: a sentry tells an onlooker to move back, and the onlooker DISPERSES — away from the man who warned him, on his own side.
    /// </summary>
    public sealed class CordonWarningTests : System.IDisposable
    {
        private readonly EntityRepository _w = new();

        public CordonWarningTests()
        {
            HrotSharedComponentRegistry.RegisterAll(_w);
            if (!_w.IsComponentTypeRegistered<CivilianState>()) _w.RegisterComponent<CivilianState>();
            if (!_w.IsComponentTypeRegistered<Utterance>()) _w.RegisterComponent<Utterance>();
        }

        public void Dispose() => _w.Dispose();

        private Entity Man(float x, float y)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = new Vector3(x, y, 0f), Rotation = Quaternion.Identity });
            return e;
        }

        private Entity Civilian(float x, float y)
        {
            var e = Man(x, y);
            _w.AddComponent(e, new CivilianState());
            return e;
        }

        /// <summary>
        /// ⭐⭐ THE SHARED EAR: a shout is heard by anyone within earshot, and the NEAREST speaker wins — ⛔ it is not addressed to one man, so
        /// a warning shouted at a crowd reaches all of it.
        /// 🔴 Red-proof (compiles): drop the distance test in HeardWithin ⇒ a man 200 m away "hears" it.
        /// </summary>
        [Fact]
        public void CE13320_AShoutIsHeardWithinEarshot_AndTheNearestSpeakerWins()
        {
            var listener = Man(0f, 0f);
            var near = Man(10f, 0f);
            var far = Man(20f, 0f);
            var outOfEarshot = Man(400f, 0f);

            Utterances.Say(_w, far, UtteranceKind.Warning, Entity.Null, 0.0, 5f);
            Utterances.Say(_w, near, UtteranceKind.Warning, Entity.Null, 0.0, 5f);
            Utterances.Say(_w, outOfEarshot, UtteranceKind.Warning, Entity.Null, 0.0, 5f);

            Assert.True(Utterances.HeardWithin(_w, listener, UtteranceKind.Warning, 25f, 1.0, out var who));
            Assert.Equal(near, who);

            // ⛔ nobody within earshot is saying THAT
            Assert.False(Utterances.HeardWithin(_w, listener, UtteranceKind.CmdHandsUp, 25f, 1.0, out _));
            // ⛔ and a man alone hears nothing but himself, which is not news
            var lonely = Man(1000f, 1000f);
            Utterances.Say(_w, lonely, UtteranceKind.Warning, Entity.Null, 0.0, 5f);
            Assert.False(Utterances.HeardWithin(_w, lonely, UtteranceKind.Warning, 25f, 1.0, out _));
        }

        /// <summary>
        /// ⭐⭐ THE CIVILIAN'S SIDE: being warned turns him to Dispersing and stamps WHERE it came from, so he knows which way is away.
        /// 🔴 Red-proof (compiles): have WarnedOff return true without stamping From ⇒ he has no direction and stands still.
        /// </summary>
        [Fact]
        public void CE13320_AWarnedOnlooker_TurnsToDispersing_AndKnowsWhichWayIsAway()
        {
            var sentry = Man(100f, 100f);
            var onlooker = Civilian(110f, 100f);
            var p = default(CivilianBehavior.CivilianParams);
            var ws = default(CivilianBehavior.DisperseState);

            Assert.False(CivilianBehavior.WarnedOff(ref p, ref ws, onlooker, _w));   // ⛔ nobody has said anything

            Utterances.Say(_w, sentry, UtteranceKind.Warning, Entity.Null, _w.SimulationTime, 5f);
            Assert.True(CivilianBehavior.WarnedOff(ref p, ref ws, onlooker, _w));
            Assert.Equal(1, ws.Has);
            Assert.Equal(new Vector3(100f, 100f, 0f), ws.From);   // ⭐ away is away from HIM

            Assert.Equal(NodeStatus.Running, CivilianBehavior.Dispersing(ref p, ref ws, onlooker, _w));
            Assert.Equal(CivilianMode.Dispersing, _w.GetComponentRO<CivilianState>(onlooker).Mode);
        }

        /// <summary>
        /// ⭐ HE STOPS when he has made the distance — ⛔ and also when the warning is old, because a wall or a crowd can stop a man walking
        /// and he does not walk away for ever.
        /// </summary>
        [Fact]
        public void CE13320_HeStopsDispersing_OnTheDistance_OrWhenTheWarningIsOld()
        {
            var onlooker = Civilian(0f, 0f);
            var p = default(CivilianBehavior.CivilianParams);
            var ws = new CivilianBehavior.DisperseState { From = new Vector3(0f, 0f, 0f), Has = 1, Since = (SimInstant)_w.SimulationTime };

            Assert.False(CivilianBehavior.Dispersed(ref p, ref ws, onlooker, _w));   // standing on the spot, freshly warned

            // ⭐ far enough away
            _w.SetComponent(onlooker, new SimTransform { Position = new Vector3(CivilianBehavior.DisperseMetres + 1f, 0f, 0f), Rotation = Quaternion.Identity });
            Assert.True(CivilianBehavior.Dispersed(ref p, ref ws, onlooker, _w));

            // ⛔ or still close, but the shout was long ago
            _w.SetComponent(onlooker, new SimTransform { Position = new Vector3(1f, 0f, 0f), Rotation = Quaternion.Identity });
            ws.Since = (SimInstant)(_w.SimulationTime - CivilianBehavior.DisperseSeconds - 1.0);
            Assert.True(CivilianBehavior.Dispersed(ref p, ref ws, onlooker, _w));
        }

        /// <summary>
        /// ⭐⭐ THE SENTRY'S SIDE: a cordon post (Warn = 1) shouts when a civilian comes close, and ⛔ a plain HoldTheLine user (Warn = 0) never
        /// shouts at all — which is why the warning is a FLAG and not the default.
        /// 🔴 Red-proof (compiles): ignore p.Warn ⇒ every man holding any line starts shouting at passers-by.
        /// </summary>
        [Fact]
        public void CE13320_ACordonPostWarns_AndAPlainHoldTheLineDoesNot()
        {
            var sentry = Man(50f, 50f);
            Civilian(53f, 50f);   // a civilian 3 m from his post

            var warnOff = new HoldTheLineBehavior.HoldTheLineParams { Reach = 4f, Hold = 3f, Warn = 0 };
            var ws1 = default(HoldTheLineBehavior.HoldTheLineState);
            HoldTheLineBehavior.Hold(ref warnOff, ref ws1, sentry, _w);
            Assert.Equal(UtteranceKind.UtterNone, Utterances.Of(_w, sentry, _w.SimulationTime, out _));

            var warnOn = new HoldTheLineBehavior.HoldTheLineParams { Reach = 4f, Hold = 3f, Warn = 1 };
            var ws2 = default(HoldTheLineBehavior.HoldTheLineState);
            HoldTheLineBehavior.Hold(ref warnOn, ref ws2, sentry, _w);
            Assert.Equal(UtteranceKind.StepBack, Utterances.Of(_w, sentry, _w.SimulationTime, out _));   // ⭐ CE-13494 — "step back", was the general Warning
        }
    }
}
