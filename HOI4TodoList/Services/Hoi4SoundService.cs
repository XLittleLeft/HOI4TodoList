using System.Media;

namespace HOI4TodoList.Services
{
    public enum Hoi4Sfx
    {
        UiClick,
        UiHover,
        PaperTab,
        DecisionEnact,
        DecisionComplete,
        FocusStart,
        FocusComplete,
        AlertWarning
    }

    /// <summary>
    /// Zero-dependency procedural PCM WAV synthesizer reproducing Hearts of Iron IV style
    /// mechanical clicks, paper/dossier rustles, stamp thuds, telegraph warnings, and brass horn fanfares.
    /// </summary>
    public static class Hoi4SoundService
    {
        private static readonly Dictionary<Hoi4Sfx, byte[]> WavCache = new();
        private static readonly Lock SyncLock = new();
        private static bool _initialized;
        private static DateTime _prioritySoundUntilUtc = DateTime.MinValue;
        private static DateTime _lastHoverUtc = DateTime.MinValue;

        public static bool Enabled { get; set; } = true;

        public static void Initialize()
        {
            if (_initialized) return;
            lock (SyncLock)
            {
                if (_initialized) return;
                WavCache[Hoi4Sfx.UiClick] = BuildMechanicalClick();
                WavCache[Hoi4Sfx.UiHover] = BuildSubtleHoverTick();
                WavCache[Hoi4Sfx.PaperTab] = BuildPaperFlipAndLatch();
                WavCache[Hoi4Sfx.DecisionEnact] = BuildMilitaryStamp();
                WavCache[Hoi4Sfx.DecisionComplete] = BuildMedalChimeChord();
                WavCache[Hoi4Sfx.FocusStart] = BuildFocusMobilizeDrum();
                WavCache[Hoi4Sfx.FocusComplete] = BuildBrassHornFanfare();
                WavCache[Hoi4Sfx.AlertWarning] = BuildWarRoomAlert();
                _initialized = true;
            }
        }

        public static void Play(Hoi4Sfx sfx)
        {
            if (!Enabled) return;
            Initialize();

            var now = DateTime.UtcNow;

            // Throttle hover ticks so fast mouse movement stays pleasant
            if (sfx == Hoi4Sfx.UiHover)
            {
                if ((now - _lastHoverUtc).TotalMilliseconds < 75) return;
                _lastHoverUtc = now;
            }

            bool isPriority = sfx is Hoi4Sfx.FocusComplete or Hoi4Sfx.FocusStart or Hoi4Sfx.DecisionComplete or Hoi4Sfx.AlertWarning or Hoi4Sfx.DecisionEnact;

            // Don't let light UI hover/click interrupt a playing brass fanfare or completion chime
            if (!isPriority && now < _prioritySoundUntilUtc)
            {
                return;
            }

            if (isPriority)
            {
                double holdMs = sfx switch
                {
                    Hoi4Sfx.FocusComplete => 950,
                    Hoi4Sfx.FocusStart => 460,
                    Hoi4Sfx.AlertWarning => 480,
                    Hoi4Sfx.DecisionComplete => 420,
                    _ => 240
                };
                _prioritySoundUntilUtc = now.AddMilliseconds(holdMs);
            }

            if (!WavCache.TryGetValue(sfx, out var wavBytes)) return;

            Task.Run(() =>
            {
                try
                {
                    using var ms = new MemoryStream(wavBytes, writable: false);
                    using var player = new SoundPlayer(ms);
                    player.PlaySync();
                }
                catch
                {
                    // Ignore audio device absence (e.g., headless remote desktop without audio endpoint)
                }
            });
        }

        // ==================== PROCEDURAL SYNTHESIS ====================

        private const int SampleRate = 44100;

        private static byte[] BuildSubtleHoverTick()
        {
            int n = (int)(SampleRate * 0.018);
            var samples = new double[n];
            var rng = new Random(1936);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 260.0);
                double tone = Math.Sin(2 * Math.PI * 1150 * t) * 0.55;
                double noise = (rng.NextDouble() * 2 - 1) * 0.35;
                samples[i] = (tone + noise) * env * 0.14;
            }
            return EncodeWav(samples);
        }

        private static byte[] BuildMechanicalClick()
        {
            int n = (int)(SampleRate * 0.048);
            var samples = new double[n];
            var rng = new Random(1939);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Dual transient: sharp switch contact at t=0 and subtle steel release at t=14ms
                double env1 = Math.Exp(-t * 170.0);
                double env2 = t > 0.013 ? Math.Exp(-(t - 0.013) * 210.0) * 0.55 : 0.0;
                double body = Math.Sin(2 * Math.PI * 320 * t) + 0.5 * Math.Sin(2 * Math.PI * 780 * t);
                double clickNoise = (rng.NextDouble() * 2 - 1) * 0.7;
                samples[i] = (body * 0.6 + clickNoise * 0.4) * (env1 + env2) * 0.34;
            }
            return EncodeWav(LowPass(samples, 0.48));
        }

        private static byte[] BuildPaperFlipAndLatch()
        {
            int n = (int)(SampleRate * 0.115);
            var samples = new double[n];
            var rng = new Random(1940);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Soft paper swoosh envelope peaking around 28ms + light brass tab latch
                double paperEnv = Math.Sin(Math.Min(1.0, t / 0.095) * Math.PI) * Math.Exp(-t * 18.0);
                double noise = (rng.NextDouble() * 2 - 1);
                double latch = t > 0.065
                    ? Math.Sin(2 * Math.PI * 520 * (t - 0.065)) * Math.Exp(-(t - 0.065) * 130.0) * 0.45
                    : 0;
                samples[i] = (noise * paperEnv * 0.30) + latch * 0.35;
            }
            return EncodeWav(LowPass(samples, 0.25));
        }

        private static byte[] BuildMilitaryStamp()
        {
            int n = (int)(SampleRate * 0.24);
            var samples = new double[n];
            var rng = new Random(1941);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Heavy ink-stamp desk thump + crisp metallic ring
                double thumpFreq = 135.0 * Math.Exp(-t * 18.0) + 55.0;
                double thump = Math.Sin(2 * Math.PI * thumpFreq * t) * Math.Exp(-t * 24.0);
                double impactNoise = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 75.0) * 0.45;
                double brassOver = (Math.Sin(2 * Math.PI * 587.33 * t) + 0.4 * Math.Sin(2 * Math.PI * 880.0 * t))
                                   * Math.Exp(-t * 14.0) * 0.22;
                samples[i] = (thump * 0.65 + impactNoise + brassOver) * 0.52;
            }
            return EncodeWav(LowPass(samples, 0.42));
        }

        private static byte[] BuildMedalChimeChord()
        {
            int n = (int)(SampleRate * 0.48);
            var samples = new double[n];
            // Ascending crisp military medal chord: D5 -> F#5 -> A5
            (double Start, double Freq)[] notes =
            [
                (0.00, 587.33),
                (0.06, 739.99),
                (0.12, 880.00)
            ];

            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double sum = 0;
                foreach (var note in notes)
                {
                    if (t < note.Start) continue;
                    double dt = t - note.Start;
                    double env = (1.0 - Math.Exp(-dt * 180.0)) * Math.Exp(-dt * 7.5);
                    double wave = Math.Sin(2 * Math.PI * note.Freq * dt)
                                + 0.35 * Math.Sin(2 * Math.PI * note.Freq * 2.0 * dt)
                                + 0.12 * Math.Sin(2 * Math.PI * note.Freq * 3.0 * dt);
                    sum += wave * env * 0.24;
                }
                samples[i] = sum;
            }
            return EncodeWav(samples);
        }

        private static byte[] BuildFocusMobilizeDrum()
        {
            int n = (int)(SampleRate * 0.52);
            var samples = new double[n];
            var rng = new Random(1942);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Deep timpani strike + gear ratchet + solemn brass fifth (C3 + G3)
                double drumEnv = Math.Exp(-t * 9.5);
                double drumPhase = 2 * Math.PI * (92.0 * t + 3.5 * (1 - Math.Exp(-t * 25.0)));
                double drum = Math.Sin(drumPhase) * drumEnv * 0.55;

                double hornEnv = Math.Min(1.0, t / 0.05) * Math.Exp(-t * 4.5);
                double horn = (BrassWave(130.81, t) + 0.75 * BrassWave(196.00, t)) * hornEnv * 0.22;

                double gear = (t > 0.04 && t < 0.08)
                    ? (rng.NextDouble() * 2 - 1) * Math.Exp(-(t - 0.04) * 95.0) * 0.25
                    : 0;

                samples[i] = (drum + horn + gear) * 0.62;
            }
            return EncodeWav(LowPass(samples, 0.28));
        }

        private static byte[] BuildBrassHornFanfare()
        {
            // Majestic HOI4-inspired National Focus Completed brass horn fanfare (~1.05s)
            int n = (int)(SampleRate * 1.05);
            var samples = new double[n];

            // Three-step heroic brass motif: G4 -> C5 -> E5+G5 sustained chord with bass C3/G3
            (double Start, double Dur, double Freq, double Gain)[] voices =
            [
                (0.00, 0.20, 392.00, 0.26), // G4 pickup
                (0.00, 0.95, 130.81, 0.20), // C3 bass foundation
                (0.16, 0.24, 523.25, 0.28), // C5 step
                (0.36, 0.68, 659.25, 0.26), // E5 triumphant top
                (0.36, 0.68, 523.25, 0.20), // C5 harmony
                (0.36, 0.68, 392.00, 0.18)  // G4 harmony
            ];

            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double sum = 0;
                foreach (var v in voices)
                {
                    if (t < v.Start || t > v.Start + v.Dur + 0.18) continue;
                    double dt = t - v.Start;
                    double attack = Math.Min(1.0, dt / 0.032);
                    double decay = dt < v.Dur ? 1.0 - 0.15 * (dt / v.Dur) : Math.Exp(-(dt - v.Dur) * 14.0);
                    sum += BrassWave(v.Freq, dt) * attack * decay * v.Gain;
                }
                samples[i] = sum * 0.68;
            }
            return EncodeWav(LowPass(samples, 0.24));
        }

        private static byte[] BuildWarRoomAlert()
        {
            int n = (int)(SampleRate * 0.50);
            var samples = new double[n];
            // Urgent two-pulse war-room telegraph/warning bell: A4 -> E4
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double v = 0;
                if (t < 0.22)
                {
                    double env = Math.Min(1.0, t / 0.01) * Math.Exp(-t * 11.0);
                    v = (BrassWave(440.0, t) + 0.35 * Math.Sin(2 * Math.PI * 880.0 * t)) * env;
                }
                if (t >= 0.20)
                {
                    double dt = t - 0.20;
                    double env = Math.Min(1.0, dt / 0.01) * Math.Exp(-dt * 9.0);
                    v += (BrassWave(329.63, dt) + 0.35 * Math.Sin(2 * Math.PI * 659.25 * dt)) * env;
                }
                samples[i] = v * 0.36;
            }
            return EncodeWav(LowPass(samples, 0.32));
        }

        private static double BrassWave(double freq, double t)
        {
            // Warm brass harmonic series (fundamental + rich 2nd, 3rd, 4th harmonics)
            double w = 2 * Math.PI * freq * t;
            return 0.55 * Math.Sin(w)
                 + 0.26 * Math.Sin(2 * w)
                 + 0.13 * Math.Sin(3 * w)
                 + 0.06 * Math.Sin(4 * w);
        }

        private static double[] LowPass(double[] input, double alpha)
        {
            var output = new double[input.Length];
            double prev = 0;
            for (int i = 0; i < input.Length; i++)
            {
                prev += alpha * (input[i] - prev);
                output[i] = prev;
            }
            return output;
        }

        private static byte[] EncodeWav(double[] samples)
        {
            int numSamples = samples.Length;
            int dataBytes = numSamples * 2; // 16-bit mono PCM
            using var ms = new MemoryStream(44 + dataBytes);
            using var bw = new BinaryWriter(ms);

            // RIFF WAVE Header
            bw.Write("RIFF"u8);
            bw.Write(36 + dataBytes);
            bw.Write("WAVE"u8);
            bw.Write("fmt "u8);
            bw.Write(16);               // PCM chunk size
            bw.Write((short)1);         // AudioFormat = 1 (PCM)
            bw.Write((short)1);         // NumChannels = 1 (Mono)
            bw.Write(SampleRate);       // SampleRate
            bw.Write(SampleRate * 2);   // ByteRate
            bw.Write((short)2);         // BlockAlign
            bw.Write((short)16);        // BitsPerSample
            bw.Write("data"u8);
            bw.Write(dataBytes);

            for (int i = 0; i < numSamples; i++)
            {
                double clamped = Math.Clamp(samples[i], -0.98, 0.98);
                short pcm = (short)Math.Round(clamped * short.MaxValue);
                bw.Write(pcm);
            }

            return ms.ToArray();
        }
    }
}
