using System;
using System.Collections.Generic;
using UnityEngine;

namespace PachinkoVR
{
    /// Small procedural audio layer so the prototype has feedback before final assets exist.
    [RequireComponent(typeof(AudioSource))]
    public class PachinkoAudio : MonoBehaviour
    {
        AudioSource source;
        readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        readonly System.Random rng = new System.Random(19);

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0.35f;
            source.volume = 0.55f;

            var ambient = new GameObject("AmbientHum").AddComponent<AudioSource>();
            ambient.transform.SetParent(transform, false);
            ambient.loop = true;
            ambient.playOnAwake = false;
            ambient.spatialBlend = 0f;
            ambient.volume = 0.10f;
            ambient.clip = BuildAmbientClip();
            ambient.Play();
        }

        AudioClip BuildAmbientClip()
        {
            const int rate = 22050;
            const int seconds = 2;
            int samples = rate * seconds;
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)rate;
                float fade = Mathf.Min(1f, t / 0.15f) * Mathf.Min(1f, (seconds - t) / 0.15f);
                double v = Math.Sin(2.0 * Math.PI * 55.0 * t) * 0.35
                         + Math.Sin(2.0 * Math.PI * 110.0 * t) * 0.12
                         + Math.Sin(2.0 * Math.PI * 220.0 * t) * 0.04;
                data[i] = (float)(v * fade * 0.25);
            }
            var clip = AudioClip.Create("ambient_hum", samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void Inlet(float speed)
        {
            int variant=rng.Next(4);
            Play("steel"+variant,1490f+variant*184f,.056f,Mathf.Clamp(speed*.2f,.046f,.3f),Wave.Metal,.014f);
        }
        public void Feed() => Play("feed", 620f, 0.09f, 0.30f, Wave.Triangle, 0.18f);
        public void Launch(float power) => Play("launch", 180f + power * 120f, 0.16f, 0.45f, Wave.Saw, 0.10f);
        public void Pin(float speed) => Play("pin" + rng.Next(0, 7), 900f + rng.Next(-180, 320), 0.035f, 0.20f, Wave.Sine, 0.02f);
        public void Channel() => Play("channel", 340f, 0.18f, 0.30f, Wave.Square, 0.12f);
        public void Win() => Play("win", 760f, 0.35f, 0.45f, Wave.Triangle, 0.12f);
        public void Lose() => Play("lose", 150f, 0.25f, 0.25f, Wave.Sine, 0.10f);
        public void Plastic() => Play("clack", 430f, 0.048f, 0.23f, Wave.Triangle, 0.18f);
        public void Card() => Play("card", 520f, 0.12f, 0.35f, Wave.Square, 0.05f);
        public void Unlock()
        {
            const string key="gift";
            if(!source)return;
            if(!cache.TryGetValue(key,out var clip)){
                const int rate=44100;
                float[] notes={523.25f,659.25f,784,1046.5f};
                float[] data=new float[rate];
                for(int k=0;k<notes.Length;k++)
                for(int i=k*3400;i<data.Length;i++){
                    double t=(i-k*3400)/(double)rate;
                    double a=t*notes[k]*Math.PI*2;
                    data[i]+=(float)(.22*Math.Min(1,t*140)*Math.Exp(-7*t)*(Math.Sin(a)+.25*Math.Sin(2*a)));
                }
                clip=AudioClip.Create(key,rate,1,rate,false);
                clip.SetData(data,0);
                cache[key]=clip;
            }
            source.pitch=1;
            source.PlayOneShot(clip);
        }

        public void Payout(int index)
        {
            float f = 720f + (index % 9) * 35f + rng.Next(-15, 16);
            Play("payout" + (index % 5), f, 0.05f, 0.32f, Wave.Sine, 0.015f);
        }

        void Play(string key, float frequency, float duration, float volume, Wave wave, float decay)
        {
            if (source == null) return;
            if (!cache.TryGetValue(key, out var clip))
            {
                clip = BuildClip(key, frequency, duration, wave, decay);
                cache[key] = clip;
            }
            source.pitch = 0.96f + (float)rng.NextDouble() * 0.08f;
            source.PlayOneShot(clip, volume);
        }

        AudioClip BuildClip(string key, float frequency, float duration, Wave wave, float decay)
        {
            const int rate = 44100;
            int samples = Mathf.Max(1, Mathf.CeilToInt(rate * duration));
            var data = new float[samples];
            double phase = 0;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Exp(-t / Mathf.Max(0.005f, decay));
                double v;
                switch (wave)
                {
                    case Wave.Metal: v=.60*Math.Sin(phase)+.28*Math.Sin(phase*2.376)+.12*Math.Sin(phase*3.74);break;
                    case Wave.Square: v = Math.Sin(phase) >= 0 ? 0.6 : -0.6; break;
                    case Wave.Saw: v = 2.0 * (phase / (Math.PI * 2.0) - Math.Floor(phase / (Math.PI * 2.0) + 0.5)); break;
                    case Wave.Triangle: v = 2.0 * Math.Abs(2.0 * (phase / (Math.PI * 2.0) - Math.Floor(phase / (Math.PI * 2.0) + 0.5))) - 1.0; break;
                    default: v = Math.Sin(phase); break;
                }
                data[i] = (float)(v * env * 0.45);
                phase += Math.PI * 2.0 * frequency / rate;
            }
            var clip = AudioClip.Create(key, samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        enum Wave { Metal, Sine, Square, Saw, Triangle }
    }
}

