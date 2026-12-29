using DG.Tweening;
using UnityEngine;

namespace PlushParade
{
    public sealed class Feedback : MonoBehaviour
    {
        public AudioClip button, seat, negative, clack;
        [Range(0,1)] public float clackVolume = .55f;
        public Material puff;
        [Tooltip("Looping tracks in level order. The menu uses the first track.")]
        public AudioClip[] music;
        [Tooltip("Base gain before the player's Music slider and crossfade.")]
        [Range(0,1)] public float musicVolume = .23f;
        [Header("Character calls in Species order")]
        [Tooltip("One clip per species, starting with Bunny. Empty slots are silent.")]
        public AudioClip[] calls = new AudioClip[7];
        [Range(0,1)] public float callVolume = .39f;
        [Range(0,.1f)] public float pitchVariation = .035f;

        readonly AudioSource[] voices = new AudioSource[3];
        readonly System.Collections.Generic.Queue<AudioClip> pending = new();
        float nextCall;
        bool paused;

        public void Call(Core.Species species)
        {
            int i=(int)species-1;
            if (i<0 || i>=calls.Length || !calls[i] || callVolume<=0) return;
            pending.Enqueue(calls[i]);
            PlayNext();
        }

        void Update()
        {
            if (pending.Count>0) PlayNext();
        }

        void PlayNext()
        {
            if (paused || Time.unscaledTime<nextCall) return;
            foreach (var voice in voices)
            {
                if (voice.isPlaying) continue;
                voice.clip=pending.Dequeue();
                voice.pitch=Random.Range(1-pitchVariation,1+pitchVariation);
                voice.volume=callVolume*voiceGain;
                voice.Play();
                nextCall=Time.unscaledTime+.14f;
                return;
            }
        }

        public void PauseCalls(bool pause)
        {
            if (paused==pause) return;
            paused=pause;
            foreach (var voice in voices)
            {
                if (!voice) continue;
                if (pause) voice.Pause();
                else voice.UnPause();
            }
        }
        AudioSource song, fading;

        AudioSource MusicChannel()
        {
            var channel = gameObject.AddComponent<AudioSource>();
            channel.playOnAwake = false;
            channel.loop = true;
            channel.volume = 0;
            return channel;
        }

        float musicGain=1, voiceGain=1, songLevel, fadingLevel;

        public void SetMix(float musicLevel, float effects, float speech)
        {
            musicGain=musicLevel;
            voiceGain=speech;
            source.volume=effects;
            foreach (var voice in voices) voice.volume=callVolume*voiceGain;
            if(song) song.volume=songLevel*musicGain;
            if(fading) fading.volume=fadingLevel*musicGain;
        }

        Tween Fade(AudioSource channel,float volume,float duration) =>
            DOTween.To(()=>channel==song?songLevel:fadingLevel,value=>{
                if(channel==song) songLevel=value;
                else fadingLevel=value;
                channel.volume=value*musicGain;
            },volume,duration)
                .SetTarget(channel).SetUpdate(true).SetLink(gameObject);

        public void PlayMusic(int stage)
        {
            if (music==null || stage>music.Length || !music[stage-1]) return;
            if (!song) { song = MusicChannel(); fading = MusicChannel(); }
            var clip = music[stage-1];
            if (song.clip==clip && song.isPlaying) return;
            (song,fading) = (fading,song);
            fadingLevel=songLevel;
            songLevel=0;
            song.DOKill();
            fading.DOKill();
            if (fading.isPlaying)
                Fade(fading,0,.45f).OnComplete(fading.Stop);
            song.clip = clip;
            song.volume = 0;
            song.Play();
            Fade(song,musicVolume,.55f);
        }
        AudioSource source;
        Camera view;
        ParticleSystem smoke;
        TapSplash splash;
        Tween shake;
        Vector3 origin;
        float nextImpact;

        public void Setup(Camera camera,HudView hud)
        {
            view = camera;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            for (int i=0;i<voices.Length;i++)
            {
                voices[i]=gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake=false;
            }
            if (!camera.TryGetComponent<AudioListener>(out _)) camera.gameObject.AddComponent<AudioListener>();
            splash = new GameObject("Tap splash",typeof(RectTransform),typeof(CanvasRenderer)).AddComponent<TapSplash>();
            splash.transform.SetParent(hud.transform,false);
            splash.rectTransform.anchorMin = Vector2.zero;
            splash.rectTransform.anchorMax = Vector2.one;
            splash.rectTransform.sizeDelta = Vector2.zero;
            splash.raycastTarget = false;
            var bits = hud.confetti;
            if (bits.Length>0 && bits.Length<72)
            {
                hud.confetti = new RectTransform[72];
                for (int i=0;i<72;i++)
                {
                    var bit = i<bits.Length ? bits[i] : Instantiate(bits[i%bits.Length],bits[0].parent);
                    bit.SetSiblingIndex(hud.card.GetSiblingIndex());
                    bit.sizeDelta = i%3==0 ? new Vector2(19,19) : new Vector2(13+i%5,28+i%13);
                    hud.confetti[i] = bit;
                }
            }

            smoke = new GameObject("Cotton puffs").AddComponent<ParticleSystem>();
            smoke.transform.SetParent(transform,false);
            smoke.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = smoke.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.24f,.38f);
            main.startSize = new ParticleSystem.MinMaxCurve(.35f,.64f);
            main.startColor = new Color(1,.94f,.85f,.78f);
            main.maxParticles = 160;
            var emission = smoke.emission;
            emission.enabled = false;
            var shape = smoke.shape;
            shape.enabled = false;
            var fade = smoke.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});
            fade.color = gradient;
            smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial = puff;
            smoke.Play();
        }

        public void Tap(Vector2 point) => splash.Burst(point);
        public void GuardClack()
        {
            if (clack) source.PlayOneShot(clack,clackVolume);
        }

        public void Click() => source.PlayOneShot(button,.56f);
        public static bool VibrationOn => PlayerPrefs.GetInt("Parade.Vibration",1)!=0;
        public void ToolCue(AudioClip clip)
        {
            if(clip) source.PlayOneShot(clip,.52f);
            else Click();
            Impact();
        }
        public void Reject() => source.PlayOneShot(negative,.36f);
        public void Celebrate() => source.PlayOneShot(button,.68f);

        public void Land(Vector3 target)
        {
            for (int i=0;i<7;i++)
            {
                var outward = Quaternion.Euler(0,i*360f/7,0)*Vector3.forward;
                smoke.Emit(new ParticleSystem.EmitParams {
                    position = target + outward*.32f + Vector3.up*.28f,
                    velocity = outward*1.23f + Vector3.up*.95f
                },1);
            }
            if (Time.unscaledTime<nextImpact) return;
            nextImpact = Time.unscaledTime+.09f;
            source.PlayOneShot(seat,.24f);
            StopShake();
            origin = view.transform.position;
            shake = view.transform.DOShakePosition(.105f,new Vector3(.024f,.042f,.014f),5,40,false,true);
            Impact();
        }

        public void Impact()
        {
            if(!VibrationOn) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            activity.Call("runOnUiThread", new AndroidJavaRunnable(() => {
                using var current = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var host = current.GetStatic<AndroidJavaObject>("currentActivity");
                using var window = host.Call<AndroidJavaObject>("getWindow");
                using var decor = window.Call<AndroidJavaObject>("getDecorView");
                decor.Call<bool>("performHapticFeedback",3);
            }));
#elif UNITY_IOS && !UNITY_EDITOR
            PlushLightImpact();
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void PlushLightImpact();
#endif
        public void StopShake()
        {
            if (shake == null) return;
            shake.Kill();
            if (view) view.transform.position = origin;
            shake = null;
        }

        public void ResetBoard()
        {
            StopShake();
            smoke.Clear();
            pending.Clear();
            paused=false;
            nextCall=0;
            foreach (var voice in voices) voice.Stop();
        }

        void OnDisable() => StopShake();
    }
}
