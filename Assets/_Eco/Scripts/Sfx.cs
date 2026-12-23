using System;
using UnityEngine;

namespace Eco
{
    public enum Sound { Shoot, HostileShoot, Hit, Dash, Hurt, Kill, Boom, Lock, Unlock, Echo, Win, Lose }

    /// Sons provisórios sintetizados na inicialização, sem nenhum arquivo de áudio.
    public class Sfx : MonoBehaviour
    {
        const int Rate = 44100;
        static Sfx instance;

        [Range(0, 1)] public float volume = 0.6f;
        [Range(0, 1)] public float ambience = 0.18f;

        AudioClip[] clips;
        AudioSource[] voices;
        int next;

        void Awake()
        {
            instance = this;
            clips = new AudioClip[Enum.GetValues(typeof(Sound)).Length];
            Add(Sound.Shoot, 0.09f, 720, 180, 0.35f, 30);
            Add(Sound.HostileShoot, 0.14f, 380, 140, 0.25f, 20);
            Add(Sound.Hit, 0.07f, 260, 120, 0.7f, 45);
            Add(Sound.Dash, 0.2f, 180, 620, 0.8f, 14);
            Add(Sound.Hurt, 0.35f, 210, 60, 0.5f, 9);
            Add(Sound.Kill, 0.4f, 300, 45, 0.65f, 9);
            Add(Sound.Boom, 0.6f, 110, 32, 0.7f, 7);
            Add(Sound.Lock, 0.3f, 95, 70, 0.4f, 11);
            Add(Sound.Unlock, 0.5f, 330, 660, 0.02f, 6);
            Add(Sound.Echo, 1.4f, 70, 280, 0.2f, 2);
            Add(Sound.Win, 1.2f, 330, 990, 0.02f, 3);
            Add(Sound.Lose, 1.2f, 220, 50, 0.1f, 3);

            voices = new AudioSource[14];
            for (int i = 0; i < voices.Length; i++) voices[i] = gameObject.AddComponent<AudioSource>();

            AudioSource hum = gameObject.AddComponent<AudioSource>();
            hum.clip = Hum();
            hum.loop = true;
            hum.volume = ambience;
            hum.Play();
        }

        public static void Play(Sound sound, float gain = 1)
        {
            if (!instance) return;
            AudioSource v = instance.voices[instance.next++ % instance.voices.Length];
            v.pitch = UnityEngine.Random.Range(0.94f, 1.06f);
            v.PlayOneShot(instance.clips[(int)sound], gain * instance.volume);
        }

        void Add(Sound sound, float seconds, float from, float to, float noise, float decay)
        {
            var random = new System.Random((int)sound + 1);
            var data = new float[(int)(seconds * Rate)];
            double phase = 0;
            float smooth = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                phase += Mathf.Lerp(from, to, t / seconds) / Rate;
                float tone = (float)Math.Sin(phase * Math.PI * 2);
                tone = Mathf.Clamp(tone * 1.8f, -1, 1);
                smooth = Mathf.Lerp(smooth, (float)random.NextDouble() * 2 - 1, 0.45f);
                float envelope = Mathf.Min(1, t * 400) * Mathf.Exp(-decay * t) * Mathf.Clamp01((seconds - t) * 60);
                data[i] = Mathf.Lerp(tone, smooth, noise) * envelope * 0.7f;
            }
            AudioClip clip = AudioClip.Create(sound.ToString(), data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            clips[(int)sound] = clip;
        }

        /// Todas as frequências completam ciclos inteiros em 8 s, então o loop não estala.
        static AudioClip Hum()
        {
            var data = new float[Rate * 8];
            for (int i = 0; i < data.Length; i++)
            {
                double t = i / (double)Rate * Math.PI * 2;
                double swell = 0.65 + 0.35 * Math.Sin(t * 0.125);
                data[i] = (float)((Math.Sin(t * 55) * 0.5 + Math.Sin(t * 55.5) * 0.4 + Math.Sin(t * 82.5) * 0.2 + Math.Sin(t * 164.75) * 0.05) * swell * 0.6);
            }
            AudioClip clip = AudioClip.Create("Hum", data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}