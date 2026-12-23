using System;
using UnityEngine;

namespace Eco
{
    /// Trilha provisória em três camadas sincronizadas: estação, combate e Eco.
    public class Music : MonoBehaviour
    {
        const int Rate = 44100;
        const int Beats = 16;
        const float Tempo = 112;
        static Music instance;

        public EcoConfig config;

        readonly float[] levels = new float[3];
        AudioSource[] layers;
        float[] buffer;
        int beat;

        void Awake()
        {
            if (instance)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
            beat = Mathf.RoundToInt(60f / Tempo * Rate);

            layers = new[] { Layer("Station", Pad), Layer("Combat", Combat), Layer("Echo", Arpeggio) };
            double start = AudioSettings.dspTime + 0.2;
            foreach (AudioSource layer in layers) layer.PlayScheduled(start);
        }

        void Update()
        {
            GameLoop game = GameLoop.Instance;
            if (!game) return;
            bool running = game.State == RunState.Running;
            bool fighting = running && !game.station.Current.cleared;
            float duck = game.Paused ? 0.35f : 1;
            Fade(0, 0.55f * duck);
            Fade(1, fighting ? 0.6f * duck : 0);
            Fade(2, running && game.Echo ? 0.5f * duck : 0);
        }

        void Fade(int layer, float target)
        {
            levels[layer] = Mathf.MoveTowards(levels[layer], target, Time.unscaledDeltaTime * 0.9f);
            layers[layer].volume = levels[layer] * config.musicVolume;
        }

        AudioSource Layer(string name, Action compose)
        {
            buffer = new float[beat * Beats];
            compose();
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.clip = Sfx.Clip(name, buffer, 0.9f);
            source.loop = true;
            source.playOnAwake = false;
            source.volume = 0;
            buffer = null;
            return source;
        }

        void Pad()
        {
            float[] chord = { 110f, 164.81f, 220f, 261.63f };
            float seconds = buffer.Length / (float)Rate;
            for (int n = 0; n < chord.Length; n++)
            {
                // Ciclos inteiros por volta: o loop não estala.
                double cycles = Math.Round(chord[n] * seconds);
                for (int i = 0; i < buffer.Length; i++)
                {
                    double t = i / (double)buffer.Length * Math.PI * 2;
                    double swell = 0.6 + 0.4 * Math.Sin(t * (n + 1) + n * 1.7);
                    buffer[i] += (float)((Math.Sin(t * cycles) + 0.3 * Math.Sin(t * (cycles * 2 + 1))) * swell / (n + 1.5));
                }
            }
        }

        void Combat()
        {
            float[] roots = { 55f, 55f, 65.41f, 49f };
            for (int b = 0; b < Beats; b++)
            {
                Kick(b * beat);
                Hat(b * beat + beat / 2, 0.22f);
                Hat(b * beat + beat * 3 / 4, 0.1f);
                float root = roots[b / 4];
                Note(b * beat + beat / 2, root * 2, 0.3f, 0.6f, 7);
                Note(b * beat + beat * 3 / 4, root * (b % 4 == 3 ? 3 : 2), 0.22f, 0.45f, 9);
            }
        }

        void Arpeggio()
        {
            float[] notes = { 440f, 523.25f, 659.26f, 783.99f, 659.26f, 523.25f };
            int step = beat / 4;
            for (int i = 0; i < Beats * 4; i++)
            {
                if (i % 8 == 5) continue;
                float pitch = notes[i % notes.Length] * (i / 32 == 1 ? 1.189207f : 1);
                Note(i * step, pitch, 0.25f, 0.5f, 12);
                Note((i + 3) * step, pitch, 0.25f, 0.2f, 12);
            }
        }

        void Note(int start, float frequency, float seconds, float gain, float decay)
        {
            int length = (int)(seconds * Rate);
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                double w = t * frequency * Math.PI * 2;
                float tone = (float)(Math.Sin(w) + 0.45 * Math.Sin(w * 2) + 0.25 * Math.Sin(w * 3));
                float envelope = Mathf.Min(1, t * 250) * Mathf.Exp(-decay * t) * Mathf.Clamp01((seconds - t) * 80);
                Mix(start + i, tone * envelope * gain);
            }
        }

        void Kick(int start)
        {
            double phase = 0;
            for (int i = 0; i < Rate / 4; i++)
            {
                float t = i / (float)Rate;
                phase += (52 + 130 * Math.Exp(-t * 32)) / Rate;
                Mix(start + i, (float)Math.Sin(phase * Math.PI * 2) * Mathf.Exp(-t * 13) * Mathf.Clamp01((0.25f - t) * 60));
            }
        }

        void Hat(int start, float gain)
        {
            var random = new System.Random(start);
            float previous = 0;
            for (int i = 0; i < Rate / 20; i++)
            {
                float noise = (float)random.NextDouble() * 2 - 1;
                Mix(start + i, (noise - previous) * Mathf.Exp(-i / (float)Rate * 90) * gain);
                previous = noise;
            }
        }

        void Mix(int index, float value) => buffer[index % buffer.Length] += value;
    }
}