using UnityEngine;
using System.Collections.Generic;
using System;
using static UnityEngine.Mathf;

namespace SCZ
{
    public sealed class Soundtrack : IDisposable
    {
        public enum Cue { Tap, Send, Hit, Pop, Chime, Whistle, Rumble, Win, Lose, Horn, News, Supply, Do, Mi, Sol, Snap }
        readonly AudioSource music,sound,voice,motor;
        readonly AudioClip[] radio;
        readonly Dictionary<Cue, AudioClip> clips=new();
        readonly Profile player;
        readonly System.Random rng=new(4011);
        const int rate=24000;
        float lastImpact=-1;

        public Soundtrack(GameObject host,AudioClip[] radio, Profile player)
        {
            this.radio=radio; this.player=player;
            music=host.AddComponent<AudioSource>();
            sound=host.AddComponent<AudioSource>();
            voice=Kit.Node(host.transform,"Radio del anillo").gameObject.AddComponent<AudioSource>();
            var filter=voice.gameObject.AddComponent<AudioHighPassFilter>();
            filter.cutoffFrequency=385;
            voice.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency=3880;
            music.playOnAwake=sound.playOnAwake=voice.playOnAwake=false;
            motor=host.AddComponent<AudioSource>();
            motor.loop=true;motor.playOnAwake=false;motor.volume=0;
            var idle=new float[rate];
            float wind=0;
            for(int i=0;i<rate;i++){
                float a=i*2*PI/rate;
                wind=.93f*wind+.07f*((float)rng.NextDouble()*2-1);
                idle[i]=.24f*Sin(57*a)+.13f*Sin(114*a+.29f*Sin(3*a))+.09f*Sin(171*a)+wind*.45f;
            }
            motor.clip=Clip("Motor de la línea 24",idle);
            music.loop=true;
            music.clip=Beat();
            music.volume=.175f;
            Build();
            Sync();
            music.Play();
        }
        public void Sync()
        {
            sound.mute=voice.mute=motor.mute=!player.sound;
            music.mute=!player.music;
        }
        public float News(int chapter)
        {
            Play(Cue.News);
            if(chapter>=radio.Length || !radio[chapter])return 9;
            voice.clip=radio[chapter];
            voice.PlayDelayed(.38f);
            return voice.clip.length+1;
        }
        public void Stop(){voice.Stop();}
        public void Engine(bool on,float speed)
        {
            if(!on){if(motor.isPlaying)motor.Stop();return;}
            if(!motor.isPlaying)motor.Play();
            float v=Clamp01(Abs(speed)/27f);
            motor.volume=.126f+.18f*v;
            motor.pitch=.84f+1.2f*v;
        }
        public void Volume(bool game,bool pause)
        {
            music.volume=MoveTowards(music.volume,pause?.045f:voice.isPlaying?.052f:game?.18f:.128f,Time.unscaledDeltaTime*.5f);
            music.pitch=MoveTowards(music.pitch,game?1.09f:1,Time.unscaledDeltaTime*.13f);
        }
        public void Play(Cue key,float volume=1)
        {
            if(!player.sound)return;
            if(key==Cue.Hit||key==Cue.Pop){
                if(Time.unscaledTime-lastImpact<.061f)return;
                lastImpact=Time.unscaledTime;
            }
            sound.PlayOneShot(clips[key],volume*.78f);
        }
        AudioClip Clip(string name,float[] arr)
        {
            var clip=AudioClip.Create(name,arr.Length,1,rate,false);
            for(int j=0;j<arr.Length;j++)arr[j]=Clamp(arr[j],-.97f,.97f);
            clip.SetData(arr,0);return clip;
        }
        void Tone(float[] arr,float at,float length,float hz,float end,float volume,float noise=0,bool brass=false)
        {
            int a=(int)(at*rate),n=(int)(length*rate);
            float phase=0,last=0;
            for(int i=0;i<n && a+i<arr.Length;i++)
            {
                float f=(float)i/n;
                phase+=2*PI*Lerp(hz,end,f)/rate;
                float env=Min(1,i/70f)*(brass?Min(1,(1-f)*7):(1-f)*(1-f));
                float s=Sin(phase)+.27f*Sin(phase*2+.15f)+.145f*Sin(phase*3);
                if(brass)s=Clamp(s*1.65f,-1,1);
                float r=(float)rng.NextDouble()*2-1;
                arr[i+a]+=volume*env*Lerp(s,r-last*.47f,noise);last=r;
            }
        }
        void Build()
        {
            void Fx(Cue id,float t,float a,float b,float vol,float noise=0){
                var v=new float[(int)(rate*t)];Tone(v,0,t,a,b,vol,noise);clips[id]=Clip(id.ToString(),v);}
            Fx(Cue.Do,.48f,392,398,.59f);
            Fx(Cue.Mi,.48f,494,499,.59f);
            Fx(Cue.Sol,.48f,587,593,.59f);
            Fx(Cue.Snap,.142f,224,72,.62f,.89f);
            Fx(Cue.Tap,.107f,760,1210,.35f);
            Fx(Cue.Hit,.18f,151,41,.63f,.26f);
            Fx(Cue.Pop,.125f,476,117,.27f,.34f);
            Fx(Cue.Rumble,.398f,126,40,.53f,.47f);
            Fx(Cue.Whistle,.309f,1241,712,.22f);
            Fx(Cue.News,.48f,847,1030,.18f,.87f);
            void Notes(Cue id,float gap, params float[] notes) {
                var v=new float[(int)(rate*(notes.Length*gap+.42f))];
                for(int j=0;j<notes.Length;j++)Tone(v,j*gap,.352f,notes[j],notes[j]*1.011f,.342f);
                clips[id]=Clip(id.ToString(),v);}
            Notes(Cue.Win,.116f,392,494,587,784,659,784,988,1175);
            Notes(Cue.Lose,.19f,392,330,294,220);
            Notes(Cue.Chime,.083f,523,659,784,1047);
            Notes(Cue.Supply,.067f,880,1175,1397);
            Notes(Cue.Send,.079f,392,659);
            var horn=new float[rate];
            foreach(float at in new[]{.07f,.303f})
                foreach(float hz in new[]{294,369})Tone(horn,at,at<.1f?.152f:.36f,hz,hz-5,.166f,.014f,true);
            clips[Cue.Horn]=Clip("¡Pii pii!",horn);
        }
        AudioClip Beat()
        {
            // Motivo original de ocho compases, bajo sincopado, caja, güiro y marimba.
            float tick=60f/104/4;
            float[] buf=new float[Mathf.RoundToInt(128*tick*rate)];
            int[] bass={45,41,48,43,45,41,43,40};
            int[] hook={76,72,69,72,74,76,79,76,72,69,67,69,72,71,69,64};
            float Hz(int n)=>440*Pow(2,(n-69)/12f);
            for(int j=0;j<128;j++){
                int k=j%16;float p=j*tick;
                if(k==0||k==6||k==8||k==14)Tone(buf,p,.282f,105,31,.465f);
                if(k==4||k==12){Tone(buf,p,.17f,188,143,.36f,.65f);Tone(buf,p+.013f,.16f,260,187,.23f,.55f);}
                if(j%2==0 || k==15)Tone(buf,p,.081f,866,448,.154f,.96f);
                if(k==0||k==5||k==10||k==14){
                    float hz=Hz(bass[j/16]+(k==10?7:0));
                    Tone(buf,p,.371f,hz,hz,.54f);
                }
                if(k==2||k==7||k==11){
                    float hz=Hz(bass[j/16]+24);
                    Tone(buf,p,.229f,hz,hz,.202f);Tone(buf,p,.217f,hz*1.5f,hz*1.5f,.134f);
                }
                if(k==0||k==3||k==6||k==10||k==13){
                    float hz=Hz(hook[(j/16*2+k/7)%hook.Length]-(k==3?-3:k==13?5:0));
                    Tone(buf,p,.301f,hz,hz,.217f);
                    Tone(buf,p+.286f,.24f,hz,hz,.06f);
                }
            }
            return Clip("Media vuelta · 104",buf);
        }
        public void Dispose(){
            foreach(var c in clips.Values)UnityEngine.Object.Destroy(c);
            UnityEngine.Object.Destroy(motor.clip);
            UnityEngine.Object.Destroy(music.clip);
        }
    }
}
