using System;
using UnityEngine;

namespace Eco
{
    public enum Sound { Shoot, HostileShoot, Hit, Dash, Hurt, Kill, Boom, Lock, Unlock, Echo, Win, Lose, Shield, Resist, Caught, Learned }

    /// Efeitos provisórios sintetizados na inicialização. Sobrevive ao reinício da cena.
    public class Sfx : MonoBehaviour
    {
        const int Rate = 44100;
        static Sfx instance;

        public EcoConfig config;

        AudioClip[] clips;
        AudioSource[] voices;
        int next;

        void Awake()
        {
            if (instance)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);

            clips = new AudioClip[Enum.GetValues(typeof(Sound)).Length];
            Add(Sound.Shoot, 0.1f, 880, 170, 0.4f, 26);
            Add(Sound.HostileShoot, 0.16f, 460, 150, 0.25f, 18);
            Add(Sound.Hit, 0.08f, 420, 160, 0.6f, 36);
            Add(Sound.Dash, 0.2f, 220, 760, 0.8f, 13);
            Add(Sound.Hurt, 0.38f, 260, 75, 0.5f, 8);
            Add(Sound.Kill, 0.42f, 380, 60, 0.6f, 8);
            Add(Sound.Boom, 0.6f, 150, 42, 0.65f, 7);
            Add(Sound.Lock, 0.3f, 140, 85, 0.4f, 11);
            Add(Sound.Unlock, 0.5f, 330, 660, 0.02f, 6);
            Add(Sound.Echo, 1.4f, 90, 360, 0.2f, 2);
            Add(Sound.Shield, 0.9f, 120, 240, 0.15f, 3);
            Add(Sound.Resist, 0.45f, 520, 1040, 0.02f, 6);
            Add(Sound.Caught, 0.4f, 240, 95, 0.08f, 6);
            Add(Sound.Learned, 0.5f, 700, 620, 0.02f, 5);
            Add(Sound.Win, 1.2f, 330, 990, 0.02f, 3);
            Add(Sound.Lose, 1.2f, 260, 65, 0.1f, 3);

            // No navegador o som decodifica depois do pedido; sem isto, a primeira vez de cada um sai muda.
            foreach (SoundBank bank in config.sounds)
                foreach (AudioClip clip in bank.clips)
                    clip.LoadAudioData();

            voices = new AudioSource[16];
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
            }
        }

        public static void Play(Sound sound, float gain = 1)
        {
            if (!instance) return;
            AudioClip clip = instance.clips[(int)sound];
            foreach (SoundBank bank in instance.config.sounds)
            {
                if (bank.sound != sound || bank.clips.Length == 0) continue;
                clip = bank.clips[UnityEngine.Random.Range(0, bank.clips.Length)];
                gain *= bank.gain;
                break;
            }
            AudioSource v = instance.voices[instance.next++ % instance.voices.Length];
            v.pitch = UnityEngine.Random.Range(0.94f, 1.06f);
            v.PlayOneShot(clip, gain * instance.config.effectsVolume);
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
                float tone = Mathf.Clamp((float)Math.Sin(phase * Math.PI * 2) * 1.8f, -1, 1);
                smooth = Mathf.Lerp(smooth, (float)random.NextDouble() * 2 - 1, 0.45f);
                float envelope = Mathf.Min(1, t * 400) * Mathf.Exp(-decay * t) * Mathf.Clamp01((seconds - t) * 60);
                data[i] = Mathf.Lerp(tone, smooth, noise) * envelope;
            }
            clips[(int)sound] = Clip(sound.ToString(), data, 0.95f);
        }

        /// Cria o clipe com o pico sempre no mesmo nível, para os volumes de mixagem valerem.
        public static AudioClip Clip(string name, float[] data, float peak)
        {
            float highest = 0.0001f;
            foreach (float v in data) highest = Mathf.Max(highest, Mathf.Abs(v));
            for (int i = 0; i < data.Length; i++) data[i] *= peak / highest;
            AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}