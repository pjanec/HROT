using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Input;
using Fdp.Toolkit.Vis2D.Abstractions;
using Hrot.UI.Common.Map3D;
using NodeEditor.Core.Action;
using NodeEditor.Primitives;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

public sealed partial class PossessionStationTests
{
    /// <summary>A station on a keymap of its own (a rebind must not leak into the process's), first person already on, one frame in.</summary>
    private static (EntityRepository World, PossessionStation Station, Fdp.Toolkit.Vis3D.MapViewSwitch View, FpsCameraDriver Driver, Keymap Keymap) K4Station()
    {
        var (w, unit, _) = World();
        w.AddComponent(unit, new PossessedBy { StationNodeId = (Fdp.Core.StationId)(0), Mode = PossessionMode.Fps, Epoch = 1 });
        var (_, sw, _) = Map();
        var keymap = new Keymap();
        var station = new PossessionStation(sw, () => w) { Keymap = keymap, OverShoulder = false };
        station.Update(0.016f);
        sw.Camera3D.Update(0.016f);
        return (w, station, sw, Assert.IsType<FpsCameraDriver>(sw.Camera3D.Driver), keymap);
    }

    private static OperatorControlFrameEvent K4Frame(EntityRepository w, Fdp.Toolkit.Vis3D.MapViewSwitch sw, Input input)
    {
        sw.Camera3D.HandleInput(input);
        w.Bus.SwapBuffers();
        return Assert.Single(w.Bus.Read<OperatorControlFrameEvent>().ToArray());
    }

    private static void Rebind(Keymap map, ActionRef action, params KeymapEntry[] rows)
    {
        Assert.True(map.Unbind(InputScope.Hat, EmbodiedKeys.Hat, action) > 0);
        foreach (var r in rows) Assert.True(map.Declare(r));
    }

    /// <summary>
    /// ⭐⭐ B-10 K4 (docs/UX/DESIGN_Input_And_Commands.md §6g) — the FPS station's keys are ROWS of the Embodied hat's scope: every key it reads is declared as a Press, Hold or Axis row, labelled,
    /// and no two actions share a chord of one kind (the keymap refuses it at start-up).
    /// ✅ Red-proof: an Axis row of the defaults dropped (W) ⇒ the forward row is missing; two Hold rows on one chord ⇒ `Validate` names it.
    /// </summary>
    [Fact]
    public void K4_TheEmbodiedHatDeclaresEveryFpsKey_AsPressHoldAndAxisRows_LabelledAndWithoutAConflict()
    {
        var map = new Keymap();
        EmbodiedKeys.Declare(map);
        EmbodiedKeys.Declare(map);                                                          // idempotent: a second start adds nothing
        int count = map.Count;
        EmbodiedKeys.Declare(map);
        Assert.Equal(count, map.Count);
        Assert.Empty(map.Validate());

        KeymapEntry? Find(ActionRef a, KeyTrigger t, EditorKey key) => Enumerable.Range(0, map.Count).Select(i => map[i])
            .Where(e => e.Scope == InputScope.Hat && e.WindowKind == EmbodiedKeys.Hat && e.Action.Equals(a) && e.Trigger == t && e.Chord.Key == key).Cast<KeymapEntry?>().FirstOrDefault();
        Assert.Equal(1f, Find(EmbodiedKeys.MoveForward, KeyTrigger.Axis, EditorKey.W)!.Value.Scale);
        Assert.Equal(-1f, Find(EmbodiedKeys.MoveForward, KeyTrigger.Axis, EditorKey.S)!.Value.Scale);
        Assert.NotNull(Find(EmbodiedKeys.Sprint, KeyTrigger.Hold, EditorKey.Unknown));         // a modifier alone: Shift
        Assert.Equal(KeyModifiers.Shift, Find(EmbodiedKeys.Sprint, KeyTrigger.Hold, EditorKey.Unknown)!.Value.Chord.Modifiers);
        Assert.NotNull(Find(EmbodiedKeys.Zoom, KeyTrigger.Hold, EditorKey.MouseRight));
        Assert.NotNull(Find(EmbodiedKeys.LookX, KeyTrigger.Axis, EditorKey.MouseDeltaX));
        Assert.NotNull(Find(EmbodiedKeys.TeamNext, KeyTrigger.Press, EditorKey.J));
        Assert.Equal(KeyModifiers.Shift, Find(EmbodiedKeys.TeamPrevious, KeyTrigger.Press, EditorKey.J)!.Value.Chord.Modifiers);
        // ⭐ S1d-3 (devices Q-5's lean) — B / Shift+B cycle the view's source; through a device LMB (the Fire row) and RMB are its buttons, the middle
        //   button designates; ⛔ CE-1219's B hold is gone (D-75)
        Assert.NotNull(Find(EmbodiedKeys.ViewNext, KeyTrigger.Press, EditorKey.B));
        Assert.Equal(KeyModifiers.Shift, Find(EmbodiedKeys.ViewPrevious, KeyTrigger.Press, EditorKey.B)!.Value.Chord.Modifiers);
        Assert.Equal(KeyModifiers.Alt, Find(EmbodiedKeys.ViewShared, KeyTrigger.Press, EditorKey.B)!.Value.Chord.Modifiers);   // ⭐ CE-4751
        // ⛔ SD-S5v (D-125) — the by-index mouse rows are retired: RMB is only the Zoom hold (through a device: LOOK), no press row on it
        Assert.DoesNotContain(Enumerable.Range(0, map.Count), i => map[i].Chord.Key == EditorKey.MouseRight && map[i].Trigger == KeyTrigger.Press && map[i].WindowKind == EmbodiedKeys.Hat);
        Assert.NotNull(Find(EmbodiedKeys.Designate, KeyTrigger.Press, EditorKey.MouseMiddle));
        Assert.DoesNotContain(Enumerable.Range(0, map.Count), i => map[i].Chord.Key == EditorKey.B && map[i].Trigger == KeyTrigger.Hold);
        // ⭐ SD-S2a (devices §3.13c D-103) — the pad: the left stick moves, the right stick looks, LT aims, RT fires, A uses / climbs; and the DEVICE place
        //   (its own qualifier, so the same stick is no conflict): the sticks are the device's axes 0–3, A B X Y LB RB its channels 0–5
        Assert.Equal(-1f, Find(EmbodiedKeys.MoveForward, KeyTrigger.Axis, EditorKey.PadLeftY)!.Value.Scale);
        Assert.Equal(-1f, Find(EmbodiedKeys.MoveSide, KeyTrigger.Axis, EditorKey.PadLeftX)!.Value.Scale);
        Assert.Equal(EmbodiedKeys.PadLookPixelsPerFrame, Find(EmbodiedKeys.LookX, KeyTrigger.Axis, EditorKey.PadRightX)!.Value.Scale);
        Assert.NotNull(Find(EmbodiedKeys.LookY, KeyTrigger.Axis, EditorKey.PadRightY));
        Assert.NotNull(Find(EmbodiedKeys.Zoom, KeyTrigger.Hold, EditorKey.PadTriggerL));
        Assert.NotNull(Find(EmbodiedKeys.Trigger, KeyTrigger.Hold, EditorKey.PadTriggerR));
        Assert.NotNull(Find(EmbodiedKeys.Fire, KeyTrigger.Press, EditorKey.PadTriggerR));
        Assert.NotNull(Find(EmbodiedKeys.Use, KeyTrigger.Press, EditorKey.PadA));
        Assert.NotNull(Find(EmbodiedKeys.Climb, KeyTrigger.Axis, EditorKey.PadA));
        Assert.NotNull(Find(EmbodiedKeys.ViewNext, KeyTrigger.Press, EditorKey.PadBack));
        KeymapEntry? FindDevice(ActionRef a, KeyTrigger t, EditorKey key) => Enumerable.Range(0, map.Count).Select(i => map[i])
            .Where(e => e.Scope == InputScope.Hat && e.WindowKind == EmbodiedKeys.DeviceHat && e.Action.Equals(a) && e.Trigger == t && e.Chord.Key == key).Cast<KeymapEntry?>().FirstOrDefault();
        var axisKeys = new[] { EditorKey.PadLeftX, EditorKey.PadLeftY, EditorKey.PadRightX, EditorKey.PadRightY };
        for (int i = 0; i < 4; i++) Assert.NotNull(FindDevice(EmbodiedKeys.DeviceAxis(i), KeyTrigger.Axis, axisKeys[i]));
        var channelKeys = new[] { EditorKey.PadA, EditorKey.PadB, EditorKey.PadX, EditorKey.PadY, EditorKey.PadLB, EditorKey.PadRB };
        for (int i = 0; i < EmbodiedKeys.PadDeviceChannels; i++) Assert.NotNull(FindDevice(EmbodiedKeys.DeviceChannel(i), KeyTrigger.Press, channelKeys[i]));
        Assert.Equal("W", new KeymapReader(map, InputScope.Hat, EmbodiedKeys.Hat).ChordOf(EmbodiedKeys.MoveForward));   // a HUD hint still names the key
        // the pad's rows are listed in the Keyboard shortcuts window like the rest, in words
        var listed = new Fdp.Presentation.Input.ShortcutRows(map).Rows("");
        Assert.Contains(listed, r => r.Binding == "Pad left stick Y (axis \u22121)" && r.Action == "Move forward / back");
        Assert.Contains(listed, r => r.Binding == "Pad A" && r.Action == "Device button 1" && r.Scope == EmbodiedKeys.DeviceHat + " hat");

        // every row is labelled for the Keyboard shortcuts window (a label that is just the id means the declarer forgot it)
        for (int i = 0; i < map.Count; i++)
            Assert.NotEqual(map[i].Action.ToString(), map.LabelOf(map[i].Action));
        // and all three kinds are present
        Assert.Contains(Enumerable.Range(0, map.Count), i => map[i].Trigger == KeyTrigger.Press);
        Assert.Contains(Enumerable.Range(0, map.Count), i => map[i].Trigger == KeyTrigger.Hold);
        Assert.Contains(Enumerable.Range(0, map.Count), i => map[i].Trigger == KeyTrigger.Axis);

        // a conflict is refused: a second Hold on Shift for another action
        map.Declare(new KeymapEntry(new KeyBinding(EditorKey.Unknown, KeyModifiers.Shift), InputScope.Hat, EmbodiedKeys.Hat, ActionRef.Command("fps.test"), KeyTrigger.Hold));
        Assert.Single(map.Validate());
    }

    /// <summary>
    /// ⭐⭐ B-10 K4 — the SAME controls, through the keymap, drive the SAME frame as before (W, Shift, the zoom button, the trigger) — and a rebind in the keymap MOVES them: the new key walks / runs / zooms,
    /// the old one does nothing. One Axis, one Hold-with-modifier, one Hold-with-mouse-button, one Press.
    /// ✅ Red-proof (compiling mutations, each reverting ONE read to the provider's raw key): `_keys.Axis(MoveForward)` ⇒ the frame reads W off the provider ⇒ the rebound I does not walk; `_keys.Held(Sprint)` ⇒ raw
    /// LeftShift ⇒ the rebound Alt does not run; `_keys.Held(Zoom)` ⇒ raw right button ⇒ the rebound middle button does not zoom; `_keys.Pressed(Shoulder)` ⇒ raw O ⇒ the rebound P does not toggle.
    /// </summary>
    [Fact]
    public void K4_TheFpsControlsRunThroughTheKeymap_AndARebindMovesEachKind()
    {
        var (w, station, sw, driver, map) = K4Station();
        using (w)
        {
            // today's keys, through the keymap
            Assert.Equal(1f, K4Frame(w, sw, new Input { Keys = { (int)Raylib_cs.KeyboardKey.W } }).Forward);
            Assert.Equal(-1f, K4Frame(w, sw, new Input { Keys = { (int)Raylib_cs.KeyboardKey.S } }).Forward);
            Assert.Equal((byte)0, K4Frame(w, sw, new Input { Keys = { (int)Raylib_cs.KeyboardKey.W, (int)Raylib_cs.KeyboardKey.LeftShift } }).Gait);   // Shift + W: runs and still walks
            Assert.Equal(1f, K4Frame(w, sw, new Input { Keys = { (int)Raylib_cs.KeyboardKey.W, (int)Raylib_cs.KeyboardKey.LeftShift } }).Forward);
            Assert.False(driver.Zooming);
            K4Frame(w, sw, new Input { RightDown = true });
            Assert.True(driver.Zooming);

            // an AXIS rebound: forward moves from W to I
            Rebind(map, EmbodiedKeys.MoveForward,
                new KeymapEntry(new KeyBinding(EditorKey.I, KeyModifiers.None), InputScope.Hat, EmbodiedKeys.Hat, EmbodiedKeys.MoveForward, KeyTrigger.Axis, 1f));
            Assert.Equal(1f, K4Frame(w, sw, new Input { Keys = { (int)Raylib_cs.KeyboardKey.I } }).Forward);
            Assert.Equal(0f, K4Frame(w, sw, new Input { Keys = { (int)Raylib_cs.KeyboardKey.W } }).Forward);

            // a HOLD on a modifier rebound: the run moves from Shift to Alt
            Rebind(map, EmbodiedKeys.Sprint, new KeymapEntry(new KeyBinding(EditorKey.Unknown, KeyModifiers.Alt), InputScope.Hat, EmbodiedKeys.Hat, EmbodiedKeys.Sprint, KeyTrigger.Hold));
            Assert.Equal((byte)0, K4Frame(w, sw, new Input { Keys = { (int)Raylib_cs.KeyboardKey.LeftAlt } }).Gait);
            Assert.Equal((byte)1, K4Frame(w, sw, new Input { Keys = { (int)Raylib_cs.KeyboardKey.LeftShift } }).Gait);

            // a HOLD on a mouse button rebound: the zoom moves from the right button to the middle one
            Rebind(map, EmbodiedKeys.Zoom, new KeymapEntry(new KeyBinding(EditorKey.MouseMiddle, KeyModifiers.None), InputScope.Hat, EmbodiedKeys.Hat, EmbodiedKeys.Zoom, KeyTrigger.Hold));
            K4Frame(w, sw, new Input { RightDown = true });
            Assert.False(driver.Zooming);
            K4Frame(w, sw, new Input { MiddleDown = true });
            Assert.True(driver.Zooming);

            // a PRESS rebound: the shoulder view moves from O to P
            Rebind(map, EmbodiedKeys.Shoulder, new KeymapEntry(new KeyBinding(EditorKey.P, KeyModifiers.None), InputScope.Hat, EmbodiedKeys.Hat, EmbodiedKeys.Shoulder));
            bool before = station.OverShoulder;
            K4Frame(w, sw, new Input { Pressed = { (int)Raylib_cs.KeyboardKey.O } });
            Assert.Equal(before, station.OverShoulder);
            K4Frame(w, sw, new Input { Pressed = { (int)Raylib_cs.KeyboardKey.P } });
            Assert.Equal(!before, station.OverShoulder);
        }
    }

    /// <summary>
    /// ⭐ B-10 K4 — an Axis from the MOUSE: the look is two Axis rows (movement X / Y), so a rebind with a negative scale inverts it and the wheel's camera distance is one too.
    /// ✅ Red-proof: `delta = input.MouseDelta` (the raw read back) ⇒ the inverted look does not invert.
    /// </summary>
    [Fact]
    public void K4_TheMouseLookIsAnAxis_AScaleOfMinusOneInvertsIt()
    {
        var (w, _, sw, driver, map) = K4Station();
        using (w)
        {
            float y0 = driver.Yaw;
            K4Frame(w, sw, new Input { MouseDelta = new Vector2(-100f, 0f) });
            float normal = driver.Yaw - y0;
            Assert.True(normal > 0f);                                                       // today: a mouse to the left turns him to his left

            Rebind(map, EmbodiedKeys.LookX, new KeymapEntry(new KeyBinding(EditorKey.MouseDeltaX, KeyModifiers.None), InputScope.Hat, EmbodiedKeys.Hat, EmbodiedKeys.LookX, KeyTrigger.Axis, -1f));
            float y1 = driver.Yaw;
            K4Frame(w, sw, new Input { MouseDelta = new Vector2(-100f, 0f) });
            Assert.Equal(-normal, driver.Yaw - y1, 4);                                      // inverted, by the keymap alone
        }
    }

    /// <summary>
    /// ⭐ B-10 K4 — the shift of a chord decides which action a key is: J takes the next man, Shift+J the previous one, and Shift+J is never also J.
    /// ✅ Red-proof: the shadowing rule of the reader removed ⇒ Shift+J also reads as J.
    /// </summary>
    [Fact]
    public void K4_ShiftJ_IsThePreviousMan_AndNeverAlsoTheNextOne()
    {
        var map = new Keymap();
        EmbodiedKeys.Declare(map);
        var reader = new KeymapReader(map, InputScope.Hat, EmbodiedKeys.Hat);
        var hand = new ManualChordInput();
        reader.Input = hand;
        hand.Press(EditorKey.J);
        Assert.True(reader.Pressed(EmbodiedKeys.TeamNext));
        Assert.False(reader.Pressed(EmbodiedKeys.TeamPrevious));
        hand.NextFrame(); hand.Release(EditorKey.J);
        hand.Modifiers = KeyModifiers.Shift;
        hand.Press(EditorKey.J);
        Assert.True(reader.Pressed(EmbodiedKeys.TeamPrevious));
        Assert.False(reader.Pressed(EmbodiedKeys.TeamNext));
    }

    /// <summary>
    /// ⭐⭐ R-2084 / B-10 K4 — reading the FPS rows allocates nothing in a steady frame: every kind (Press, Hold, Axis, a mouse value) over the real provider adapter.
    /// ✅ Red-proof: the reader's per-version cache removed (a list built per call) ⇒ bytes &gt; 0.
    /// </summary>
    [Fact]
    public void K4_ReadingTheFpsRows_AllocatesNothingInASteadyFrame()
    {
        var (w, _, sw, driver, _) = K4Station();
        using (w)
        {
            var input = new Input { MouseDelta = new Vector2(3f, 1f), Keys = { (int)Raylib_cs.KeyboardKey.W, (int)Raylib_cs.KeyboardKey.LeftShift }, Pressed = { (int)Raylib_cs.KeyboardKey.O } };
            driver.Bind(input);
            var keys = driver.Keys;
            float sink = 0f;
            void Pass()
            {
                sink += keys.Axis(EmbodiedKeys.MoveForward) + keys.Axis(EmbodiedKeys.LookX) + keys.Axis(EmbodiedKeys.Climb) + keys.Axis(EmbodiedKeys.CameraDistance);
                if (keys.Held(EmbodiedKeys.Sprint)) sink++;
                if (keys.Held(EmbodiedKeys.Zoom)) sink++;
                if (keys.Pressed(EmbodiedKeys.Shoulder)) sink++;
                if (keys.Pressed(EmbodiedKeys.TeamNext)) sink++;
            }
            for (int i = 0; i < 3; i++) Pass();   // warm: the rows of each action are found once per keymap version
            // ⚠ measured: inside a full class run the JIT's tiering (call counting / tier-up of the readers) allocates on THIS thread for a few hundred calls
            //   (112 … 4120 B, 0 with DOTNET_TieredCompilation=0). A real per-frame allocation shows in EVERY window; the runtime's settles ⇒ the steady cost is the
            //   smallest of several 200-pass windows, and it must be 0.
            long steady = long.MaxValue;
            for (int round = 0; round < 8 && steady != 0; round++)
            {
                long a = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 200; i++) Pass();
                steady = Math.Min(steady, GC.GetAllocatedBytesForCurrentThread() - a);
            }
            Assert.Equal(0L, steady);
            Assert.True(sink > 0f);
        }
    }

    /// <summary>
    /// ⭐⭐ SD-S2a (docs/designs/devices/DESIGN_Simulated_Devices.md §3.13c D-102 / D-103) — the PAD drives the station through the keymap: with no device shown the left stick walks him;
    /// with a view bound to a device the sticks are the DEVICE's axes (the device frame's <c>Axes</c>, through the one deadzone) and A … RB its channels 0–5, and the same stick no longer
    /// walks him (the device place shadows the body's row) — the keyboard's W still does. Back cycles the view like B.
    /// 🔴 Red-proof (compiles): <c>_keys.Inner</c> never set in <c>Bind</c> ⇒ the stick walks him while it flies the device ⇒ red.
    /// </summary>
    [Fact]
    public void SDS2a_ThePad_WalksHim_AndThroughABoundDeviceIsItsAxesAndChannels()
    {
        var (w, unit, map) = World();
        using (w)
        {
            w.AddComponent(unit, new PossessedBy { StationNodeId = (Fdp.Core.StationId)(0), Mode = PossessionMode.Fps, Epoch = 1 });
            w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInfo>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DevicePose>();
            w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            w.Bus.Register<Fdp.Toolkit.Behavior.Devices.DeviceInputEvent>();
            var probe = new DeviceInputProbe();   // ⭐ SD-S5v — the device's merged input
            var d = w.CreateEntity();
            w.AddComponent(d, new SimTransform { Position = new Vector3(100f, 50f, 1.5f), Rotation = Quaternion.Identity });
            w.AddComponent(d, new Fdp.Toolkit.Behavior.Devices.DeviceInfo { DeviceType = 78, Behavior = new FixedString64(Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceBinoculars) });
            w.AddComponent(d, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 7001 });
            w.AddComponent(d, new PossessedBy { StationNodeId = (Fdp.Core.StationId)(0), Mode = PossessionMode.Operated, Epoch = 1 });
            w.AddComponent(d, new Fdp.Toolkit.Behavior.Devices.DevicePose { Orientation = Quaternion.Identity, FovDegrees = 5f });
            map.Register(7001, d);
            var (_, sw, _) = Map();
            var station = new PossessionStation(sw, () => w) { Keymap = new Keymap(), OverShoulder = false };
            station.Update(0.016f);
            sw.Camera3D.Update(0.016f);
            (OperatorControlFrameEvent Body, Fdp.Toolkit.Behavior.Devices.DeviceControl Device) Frame(Input input)
            {
                station.Update(0.016f);
                sw.Camera3D.HandleInput(input);
                w.Bus.SwapBuffers();
                var body = Assert.Single(w.Bus.Read<OperatorControlFrameEvent>().ToArray());
                probe.Read(w);
                return (body, probe.Of(d));
            }
            Input Pad(float leftY = 0f, float rightX = 0f, params MapGamepadButton[] pressed)
            {
                var i = new Input { PadConnected = true };
                i.PadAxes[(int)Fdp.Toolkit.Vis2D.Abstractions.MapGamepadAxis.LeftY] = leftY;
                i.PadAxes[(int)Fdp.Toolkit.Vis2D.Abstractions.MapGamepadAxis.RightX] = rightX;
                foreach (var b in pressed) i.PadPressed.Add(b);
                return i;
            }

            var eye = Frame(Pad(leftY: -1f));                                                  // no device shown: the stick walks him
            Assert.True(station.BoundDevice.IsNull);
            Assert.Equal(1f, eye.Body.Forward, 4);
            Assert.Equal(0f, eye.Device.Axes[1]);

            Frame(Pad(pressed: MapGamepadButton.MiddleLeft));                                  // Back: the view's next source, the device
            Assert.Equal(d, station.BoundDevice);

            var fly = Frame(Pad(-1f, 0.5f, MapGamepadButton.RightFaceDown, MapGamepadButton.RightTrigger1));   // stick up, right stick half, A and RB
            Assert.Equal(0f, fly.Body.Forward);                                               // the device's now — he does not walk
            Assert.Equal(1f, fly.Device.Axes[1], 4);                                          // axis 1 = the left stick, up +
            Assert.Equal((0.5f - KeymapReader.PadDeadzone) / (1f - KeymapReader.PadDeadzone), fly.Device.Axes[2], 4);   // axis 2 = the right stick X, the one deadzone
            Assert.Equal(1, fly.Device.Presses[0]);                                           // A = channel 0
            Assert.Equal(1, fly.Device.Presses[5]);                                           // RB = channel 5
            Assert.Equal(0, fly.Device.Presses[1]);

            var keys = new Input { PadConnected = true, Keys = { (int)Raylib_cs.KeyboardKey.W } };
            Assert.Equal(1f, Frame(keys).Body.Forward);                                       // the keyboard's W is not the device's: it still walks him
            var rest = Frame(Pad());
            Assert.Equal(0f, rest.Device.Axes[1]);                                            // the stick let go: the device's axis at rest
        }
    }
}
