using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.UI.Common.Audio
{
    /// <summary>
    /// ⭐ CE-1120 (docs/designs/audio/DESIGN_FPS_Audio.md AU-7, §1 sequence) — what plays: one-shots wait out their speed-of-sound DELAY,
    /// then take a voice; loops are held by a KEY while their source asks for them each frame and stop the frame it does not. At most
    /// <see cref="MaxVoices"/> voices: a new sound takes the place of the weakest voice (lowest priority, then quietest) only if it is
    /// stronger, else it is dropped. Pure above <see cref="IAudioOutput"/>.
    /// </summary>
    public sealed class SoundMixer
    {
        public const int MaxVoices = 32;

        /// <summary>The most loops at once (engines' layers, beds), inside <see cref="MaxVoices"/>.</summary>
        public const int MaxLoops = 20;   // ⭐ PM-6 — a mover holds two (a jet three) loops: was 12

        private readonly record struct Pending(long Clip, Vector3 At, bool Positional, float Gain, float Pitch, byte Priority, double PlayAt, long Slot);

        private sealed class Voice
        {
            public int Id;
            public long Clip;
            public byte Priority;
            public float Gain;
            public bool Loop;
            public long Key;
            public bool Touched;
            public long Slot;
        }

        private readonly List<Pending> _pending = new();
        private readonly List<Voice> _voices = new();
        // ⭐ hot path (R-2084): a voice is taken from a pool and given back, never allocated per play (a frame of the layer allocates nothing)
        private readonly Stack<Voice> _pool = new();

        private Voice NewVoice(int id, long clip, byte priority, float gain, bool loop, long key, long slot)
        {
            var v = _pool.Count > 0 ? _pool.Pop() : new Voice();
            v.Id = id; v.Clip = clip; v.Priority = priority; v.Gain = gain; v.Loop = loop; v.Key = key; v.Touched = loop; v.Slot = slot;
            return v;
        }

        private static readonly Comparison<Pending> StrongestFirst = (a, b) => b.Priority != a.Priority ? b.Priority.CompareTo(a.Priority) : b.Gain.CompareTo(a.Gain);
        private readonly Dictionary<long, Voice> _loops = new();
        private readonly Dictionary<long, Voice> _slots = new();   // ⭐ PM-9 — the one voice a slot holds

        /// <summary>Per category volume (AU-9), multiplied into every gain; the category's index is <c>SoundCategory</c>.</summary>
        public float[] CategoryVolume { get; } = NewVolumes();   // ⭐ CE-2372 — one per category, Voices included

        private static float[] NewVolumes() { var a = new float[Enum.GetValues<SoundCategory>().Length]; Array.Fill(a, 1f); return a; }

        /// <summary>⭐ <c>CE-1305</c> TE-11 — the playback rate the scene is heard at (sim seconds per film second; 1 = real time, 0 = paused): the director's
        /// (<see cref="AudioDirector.Rate"/>), set by the layer each frame.</summary>
        public double Rate { get; set; } = 1d;

        /// <summary>⭐ TE-11 — the gain factor of a sound of <paramref name="category"/> at <see cref="Rate"/> (<see cref="SoundAtRate.Gain"/>, the one rule).</summary>
        public float RateGain(SoundCategory category) => SoundAtRate.Gain(category, Rate);

        /// <summary>Counters for the rails: started, dropped (budget / range), waiting for their delay.</summary>
        public int Started { get; private set; }
        public int Dropped { get; private set; }
        public int Waiting => _pending.Count;
        public int Voices => _voices.Count;

        /// <summary>⭐ PM-A — the model clips' variants: a play of a model type takes its next variant; null ⇒ every play is the clip itself.</summary>
        public SoundClipLibrary? Models { get; set; }

        /// <summary>A one-shot: <paramref name="gain"/> already distance-scaled; it plays after <paramref name="delay"/> seconds, panned
        /// from where the ear is THEN (a positional sound) or centred.</summary>
        /// <param name="slot">⭐ PM-9 — non-zero: the sounds that share this slot hold ONE voice: a new one takes over the slot's previous voice (an automatic weapon's rounds: one MG at 900 rounds/min must not hold 5 of the 32 voices).</param>
        public void Request(long clip, Vector3 at, bool positional, float gain, float pitch, byte priority, double now, double delay, long slot = 0)
        {
            if (clip == 0 || gain <= 1e-4f) { Dropped++; return; }
            _pending.Add(new Pending(clip, at, positional, gain, pitch, priority, now + Math.Max(0.0, delay), slot));
        }

        /// <summary>A loop held by <paramref name="key"/> this frame (an engine by its entity, a bed by its kind).</summary>
        public void Hold(IAudioOutput output, long key, long clip, float gain, float pan, float pitch, byte priority)
        {
            if (_loops.TryGetValue(key, out var v) && v.Clip == clip && output.IsPlaying(v.Id))
            {
                v.Gain = gain;
                v.Touched = true;
                output.Set(v.Id, gain, pan, pitch);
                return;
            }
            if (v != null) StopVoice(output, v);
            if (gain <= 1e-4f) return;
            int loops = 0;
            foreach (var x in _voices) if (x.Loop) loops++;
            if ((loops >= MaxLoops || _voices.Count >= MaxVoices) && !MakeRoom(output, priority, gain, loopsOnly: loops >= MaxLoops)) { Dropped++; return; }
            int id = output.Loop(clip, gain, pan, pitch);
            if (id < 0) return;
            var nv = NewVoice(id, clip, priority, gain, loop: true, key, 0);
            _voices.Add(nv);
            _loops[key] = nv;
            if (SoundVerifyLog.Enabled) SoundVerifyLog.Record(SoundClipLibrary.TypeOf(clip), Models?.IsModel(SoundClipLibrary.TypeOf(clip)) ?? false, true, gain);
        }

        /// <summary>Once a frame, after the sources asked: due one-shots start, loops nobody held stop, finished voices are freed.</summary>
        public void Update(IAudioOutput output, double now, in Ear ear)
        {
            for (int i = _voices.Count - 1; i >= 0; i--)
            {
                var v = _voices[i];
                if (!v.Loop) { if (!output.IsPlaying(v.Id)) { _voices.RemoveAt(i); Release(v); } }                 // a finished one-shot is freed
                else if (!v.Touched || !output.IsPlaying(v.Id)) StopVoice(output, v);                              // a loop nobody held stops
                else v.Touched = false;
            }

            _pending.Sort(StrongestFirst);
            for (int i = 0; i < _pending.Count; i++)
            {
                var p = _pending[i];
                if (p.PlayAt > now) continue;
                _pending.RemoveAt(i--);
                if (p.Slot != 0 && _slots.TryGetValue(p.Slot, out var held)) { _slots.Remove(p.Slot); StopVoice(output, held); }   // ⭐ PM-9 — the slot's previous voice makes way
                if (_voices.Count >= MaxVoices && !MakeRoom(output, p.Priority, p.Gain, loopsOnly: false)) { Dropped++; continue; }
                float pan = p.Positional ? Spatializer.Pan(ear, p.At) : 0f;
                int id = output.Play(Models?.Pick(p.Clip) ?? p.Clip, Math.Clamp(p.Gain, 0f, 1f), pan, p.Pitch);
                if (id < 0) continue;
                var started = NewVoice(id, p.Clip, p.Priority, p.Gain, loop: false, 0, p.Slot);
                _voices.Add(started);
                if (p.Slot != 0) _slots[p.Slot] = started;
                Started++;
                if (SoundVerifyLog.Enabled) SoundVerifyLog.Record(SoundClipLibrary.TypeOf(p.Clip), Models?.IsModel(SoundClipLibrary.TypeOf(p.Clip)) ?? false, false, p.Gain);
            }
            output.Tick();
        }

        /// <summary>Everything stops (the unit is lost).</summary>
        public void Clear(IAudioOutput output)
        {
            foreach (var v in _voices) { output.Stop(v.Id); _pool.Push(v); }
            _voices.Clear();
            _loops.Clear();
            _slots.Clear();
            _pending.Clear();
        }

        private bool MakeRoom(IAudioOutput output, byte priority, float gain, bool loopsOnly)
        {
            Voice? weakest = null;
            foreach (var v in _voices)
            {
                if (loopsOnly && !v.Loop) continue;
                if (weakest == null || v.Priority < weakest.Priority || (v.Priority == weakest.Priority && v.Gain < weakest.Gain)) weakest = v;
            }
            if (weakest == null || weakest.Priority > priority || (weakest.Priority == priority && weakest.Gain >= gain)) return false;
            StopVoice(output, weakest);
            return true;
        }

        private void StopVoice(IAudioOutput output, Voice v)
        {
            output.Stop(v.Id);
            _voices.Remove(v);
            Release(v);
        }

        /// <summary>A voice leaves the mixer: nothing may still point at it (the loop key, the slot), then it goes back to the pool.</summary>
        private void Release(Voice v)
        {
            if (v.Loop && _loops.TryGetValue(v.Key, out var held) && held == v) _loops.Remove(v.Key);
            if (v.Slot != 0 && _slots.TryGetValue(v.Slot, out var slotted) && slotted == v) _slots.Remove(v.Slot);
            _pool.Push(v);
        }
    }
}
