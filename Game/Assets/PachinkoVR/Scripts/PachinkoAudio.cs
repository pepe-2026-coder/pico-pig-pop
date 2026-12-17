using System;
using System.Collections.Generic;
using UnityEngine;

namespace PachinkoVR
{
    /// Classic and timed music share one volume. All gameplay cues share a separate bus.
    [RequireComponent(typeof(AudioSource))]
    public class PachinkoAudio : MonoBehaviour
    {
        AudioSource source,classic,rush;
        bool musicPaused;
        AudioClip arrival;
        public void PortalAppears(){
            source.pitch=1;
            source.PlayOneShot(arrival,.82f);
        }
        public void BeginRush(){
            musicPaused=false;classic.Pause();rush.Play();
        }
        public void PauseRush(bool pause){
            if(pause==musicPaused)return;
            musicPaused=pause;
            if(pause)rush.Pause();else rush.UnPause();
        }
        public void EndRush(){
            rush.Stop();musicPaused=false;classic.UnPause();
            Play("buzzer",369.99f,.40f,.48f,Wave.Triangle,.22f);
        }
        public void Countdown(int second){
            Play("count"+second,870+(5-second)*109,.145f,.6f,Wave.Sine,.08f);
        }
        const string MusicKey="pig.volume.music",FxKey="pig.volume.fx";
        int savedMusic,savedFx;
        public int MusicLevel {get;private set;}
        public int FxLevel {get;private set;}
        public static int NextLevel(int level,int previous,int delta){
            if(delta==0)return level>0?0:Mathf.Clamp(previous,1,10);
            return Mathf.Clamp(level+delta,0,10);
        }
        public void Adjust(bool bgm,int delta){
            if(bgm){
                if(MusicLevel>0)savedMusic=MusicLevel;
                MusicLevel=NextLevel(MusicLevel,savedMusic,delta);
            }else{
                if(FxLevel>0)savedFx=FxLevel;
                FxLevel=NextLevel(FxLevel,savedFx,delta);
            }
            ApplyLevels();
            PlayerPrefs.SetInt(MusicKey,MusicLevel);PlayerPrefs.SetInt(FxKey,FxLevel);
            PlayerPrefs.SetInt(MusicKey+".restore",savedMusic);
            PlayerPrefs.SetInt(FxKey+".restore",savedFx);
            PlayerPrefs.Save();
        }
        void ApplyLevels(){
            source.volume=.69f*FxLevel/10f;
            classic.volume=.43f*MusicLevel/10f;
            rush.volume=.48f*MusicLevel/10f;
        }
        readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        readonly System.Random rng = new System.Random(19);

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0.35f;


            AudioSource Track(string name,string file,bool repeat){
                var track=new GameObject(name).AddComponent<AudioSource>();
                track.transform.SetParent(transform,false);
                track.playOnAwake=false;track.loop=repeat;track.spatialBlend=0;
                track.clip=Resources.Load<AudioClip>("Gifts/"+file);
                return track;
            }
            classic=Track("Classic music","ClassicSwing",true);
            rush=Track("Portal music","PortalRush",false);
            arrival=Resources.Load<AudioClip>("Gifts/DoorChime");
            MusicLevel=Mathf.Clamp(PlayerPrefs.GetInt(MusicKey,PlayerPrefs.GetInt("pig.hum.off")!=0?0:6),0,10);
            FxLevel=Mathf.Clamp(PlayerPrefs.GetInt(FxKey,PlayerPrefs.GetInt("pig.fx.off")!=0?0:8),0,10);
            savedMusic=Mathf.Clamp(PlayerPrefs.GetInt(MusicKey+".restore",6),1,10);
            savedFx=Mathf.Clamp(PlayerPrefs.GetInt(FxKey+".restore",8),1,10);
            ApplyLevels();
            classic.Play();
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
        static readonly float[] scaleTones={523.25f,659.25f,784f,987.77f,1046.5f};
        public void Bell(int i)=>Play("bell"+i,scaleTones[i],.38f,.32f,Wave.Sine,.14f);
        public void Cannon(bool impact){
            string key=impact?"pirate.impact":"pirate.shot";
            if(!cache.TryGetValue(key,out var clip)){
                const int hz=44100;
                var data=new float[hz/2];
                var noise=new System.Random(741);
                double phase=0,rumble=0;
                for(int i=0;i<data.Length;i++){
                    double t=(double)i/hz;
                    rumble=.81*rumble+.19*(noise.NextDouble()*2-1);
                    phase+=2*Math.PI*(55+(impact?400:170)*Math.Exp(-t*24))/hz;
                    data[i]=(float)((Math.Sin(phase)*.40+rumble*1.16)*Math.Exp(-t*(impact?12:9)));
                }
                clip=AudioClip.Create(key,data.Length,1,hz,false);
                clip.SetData(data,0);cache[key]=clip;
            }
            source.pitch=1;source.PlayOneShot(clip,.69f);
        }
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
