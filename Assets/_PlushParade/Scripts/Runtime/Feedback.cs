using DG.Tweening;
using UnityEngine;

namespace PlushParade
{
    /// <summary>
    /// Owns all audio, crossfading background music, queued animal voice calls, particle cotton puffs,
    /// camera impact shakes, tap sparkles, and mobile haptic feedback.
    /// </summary>
    public sealed class Feedback : MonoBehaviour
    {
        /// <summary>Short UI click / victory sound clip.</summary>
        [Tooltip("Sound played for UI button clicks and victory celebrations.")]
        public AudioClip button;

        /// <summary>Soft wooden click played when a toy seats inside a box.</summary>
        [Tooltip("Sound played when a toy lands inside a destination box.")]
        public AudioClip seat;

        /// <summary>Sound played on rejected taps and invalid tool selections.</summary>
        [Tooltip("Sound played when a tap or tool selection is rejected.")]
        public AudioClip negative;

        /// <summary>Wooden clack triggered at the peak of the nutcracker guard salute.</summary>
        [Tooltip("Sound played when the decorative nutcracker guard salutes.")]
        public AudioClip clack;

        /// <summary>Volume multiplier for the nutcracker guard clack sound.</summary>
        [Tooltip("Relative volume for the nutcracker guard salute clack.")]
        [Range(0,1)] public float clackVolume = .55f;

        /// <summary>Particle material used for cotton puff bursts on toy landings.</summary>
        [Tooltip("Material used by the cotton puff particle system when toys land.")]
        public Material puff;

        /// <summary>Looping music clips indexed by stage number minus one.</summary>
        [Tooltip("Looping tracks in level order. The menu uses the first track.")]
        public AudioClip[] music;

        /// <summary>Base playback volume for music before applying the player's Music slider.</summary>
        [Tooltip("Base gain before the player's Music slider and crossfade.")]
        [Range(0,1)] public float musicVolume = .23f;

        [Header("Character calls in Species order")]
        /// <summary>Optional ToyCatalog used to resolve departure voice clips by numeric ID.</summary>
        [Tooltip("Optional ToyCatalog asset resolving departure call clips by numeric ID.")]
        public ToyCatalog toyCatalog;

        /// <summary>Fallback animal departure call clips in Species enum order (Bunny first).</summary>
        [Tooltip("Fallback clip array per species when ToyCatalog is unset. Empty slots are silent.")]
        public AudioClip[] calls = new AudioClip[7];

        /// <summary>Base gain for character voice calls before the Voice slider.</summary>
        [Tooltip("Relative volume for character voice calls before the Voice slider.")]
        [Range(0,1)] public float callVolume = .39f;

        /// <summary>Random pitch jitter (+/-) applied to character calls for natural variety.</summary>
        [Tooltip("Random pitch variation (+/-) applied to each toy departure call.")]
        [Range(0,.1f)] public float pitchVariation = .035f;

        /// <summary>Three overlapping AudioSources reserved for short animal voice calls.</summary>
        readonly AudioSource[] voices = new AudioSource[3];

        /// <summary>FIFO queue of voice clips waiting for a free voice channel or cooldown window.</summary>
        readonly System.Collections.Generic.Queue<AudioClip> pending = new();

        /// <summary>Earliest unscaled time the next queued animal call may start.</summary>
        float nextCall;

        /// <summary>Tracks whether voice channels are currently paused (menus, tool freezes, dialogs).</summary>
        bool paused;

        /// <summary>Queues the voice clip for <paramref name="species"/> and attempts immediate playback.</summary>
        public void Call(Core.Species species)
        {
            if (callVolume <= 0) return;
            AudioClip clip = toyCatalog ? toyCatalog.CallClip(species) : null;
            if (!clip && !toyCatalog)
            {
                int i = (int)species - 1;
                if (i >= 0 && calls != null && i < calls.Length) clip = calls[i];
            }
            if (!clip) return;
            pending.Enqueue(clip);
            PlayNext();
        }

        /// <summary>Drains queued animal calls whenever cooldown elapses and a voice channel opens.</summary>
        void Update()
        {
            if (pending.Count>0) PlayNext();
        }

        /// <summary>Starts the next queued voice clip on the first idle voice source after the 0.14s spacing delay.</summary>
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

        /// <summary>Pauses or resumes all active character voice channels.</summary>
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

        /// <summary>Dual looping music sources swapped during crossfades.</summary>
        AudioSource song, fading;

        /// <summary>Creates a silent looping AudioSource used as one half of the music crossfader.</summary>
        AudioSource MusicChannel()
        {
            var channel = gameObject.AddComponent<AudioSource>();
            channel.playOnAwake = false;
            channel.loop = true;
            channel.volume = 0;
            return channel;
        }

        /// <summary>Player slider gains (musicGain, voiceGain) and current pre-slider crossfade levels.</summary>
        float musicGain=1, voiceGain=1, songLevel, fadingLevel;

        /// <summary>Applies the three player-configured volume sliders immediately across all active channels.</summary>
        public void SetMix(float musicLevel, float effects, float speech)
        {
            musicGain=musicLevel;
            voiceGain=speech;
            source.volume=effects;
            foreach (var voice in voices) voice.volume=callVolume*voiceGain;
            if(song) song.volume=songLevel*musicGain;
            if(fading) fading.volume=fadingLevel*musicGain;
        }

        /// <summary>Tweens a music channel's pre-slider level so live slider drags stay responsive mid-crossfade.</summary>
        Tween Fade(AudioSource channel,float volume,float duration) =>
            DOTween.To(()=>channel==song?songLevel:fadingLevel,value=>{
                if(channel==song) songLevel=value;
                else fadingLevel=value;
                channel.volume=value*musicGain;
            },volume,duration)
                .SetTarget(channel).SetUpdate(true).SetLink(gameObject);

        /// <summary>Crossfades to the looping music track assigned to <paramref name="stage"/> (1-based).</summary>
        public void PlayMusic(int stage, AudioClip overrideClip = null)
        {
            AudioClip clip = overrideClip;
            if (!clip && music != null && music.Length > 0)
            {
                int index = Mathf.Abs(Mathf.Max(1, stage) - 1) % music.Length;
                clip = music[index];
            }
            if (!clip) return;
            if (!song) { song = MusicChannel(); fading = MusicChannel(); }
            if (song.clip==clip && song.isPlaying) return;

            // Swap channels so the currently playing song fades out while the new track fades in.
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

        /// <summary>Shared one-shot sound effects AudioSource.</summary>
        AudioSource source;

        /// <summary>Main scene camera targeted by landing impact shakes.</summary>
        Camera view;

        /// <summary>Manually emitted particle system for cotton landing puffs.</summary>
        ParticleSystem smoke;

        /// <summary>UI overlay drawing radial tap sparkle bursts.</summary>
        TapSplash splash;

        /// <summary>Active camera shake tween, if any.</summary>
        Tween shake;

        /// <summary>Camera position captured before shaking so it can be restored cleanly.</summary>
        Vector3 origin;

        /// <summary>Earliest unscaled time another seat sound/shake/haptic may fire.</summary>
        float nextImpact;

        /// <summary>Creates AudioSources, listener fallback, tap splash overlay, expanded confetti pool, and puff particles.</summary>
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

            // Build full-screen non-blocking tap sparkle overlay.
            splash = new GameObject("Tap splash",typeof(RectTransform),typeof(CanvasRenderer)).AddComponent<TapSplash>();
            splash.transform.SetParent(hud.transform,false);
            splash.rectTransform.anchorMin = Vector2.zero;
            splash.rectTransform.anchorMax = Vector2.one;
            splash.rectTransform.sizeDelta = Vector2.zero;
            splash.raycastTarget = false;

            // Expand the HUD's confetti template pool up to 72 varied pieces for victory celebrations.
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

            // Configure a manually emitted world-space particle system for landing puffs.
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

        /// <summary>Spawns a radial sparkle burst at screen position <paramref name="point"/>.</summary>
        public void Tap(Vector2 point) => splash.Burst(point);

        /// <summary>Plays the nutcracker guard's wooden clack sound if assigned.</summary>
        public void GuardClack()
        {
            if (clack) source.PlayOneShot(clack,clackVolume);
        }

        /// <summary>Plays the standard button click sound.</summary>
        public void Click() => source.PlayOneShot(button,.56f);

        /// <summary>Returns whether player haptics/vibration are enabled in PlayerPrefs.</summary>
        public static bool VibrationOn => PlayerPrefs.GetInt("Parade.Vibration",1)!=0;

        /// <summary>Plays a power-up cue (or standard click fallback) alongside a light haptic tap.</summary>
        public void ToolCue(AudioClip clip)
        {
            if(clip) source.PlayOneShot(clip,.52f);
            else Click();
            Impact();
        }

        /// <summary>Plays the rejection sound effect.</summary>
        public void Reject() => source.PlayOneShot(negative,.36f);

        /// <summary>Plays the victory celebration chime.</summary>
        public void Celebrate() => source.PlayOneShot(button,.68f);

        /// <summary>Emits a ring of seven cotton puffs at <paramref name="target"/> and plays a rate-limited seat thud, shake, and haptic.</summary>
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
            // Throttle sound, shake, and haptics so simultaneous landings do not clip.
            if (Time.unscaledTime<nextImpact) return;
            nextImpact = Time.unscaledTime+.09f;
            source.PlayOneShot(seat,.24f);
            StopShake();
            origin = view.transform.position;
            shake = view.transform.DOShakePosition(.105f,new Vector3(.024f,.042f,.014f),5,40,false,true);
            Impact();
        }

        /// <summary>Triggers a subtle native light-impact haptic on Android or iOS when vibration is enabled.</summary>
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
        /// <summary>Native iOS bridge implemented in Assets/Plugins/iOS/PlushImpact.mm.</summary>
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void PlushLightImpact();
#endif
        /// <summary>Cancels any active camera shake tween and restores the camera's pre-shake position.</summary>
        public void StopShake()
        {
            if (shake == null) return;
            shake.Kill();
            if (view) view.transform.position = origin;
            shake = null;
        }

        /// <summary>Clears camera shake, cotton puffs, queued calls, and running voice channels between levels.</summary>
        public void ResetBoard()
        {
            StopShake();
            smoke.Clear();
            pending.Clear();
            paused=false;
            nextCall=0;
            foreach (var voice in voices) voice.Stop();
        }

        /// <summary>Ensures camera shake stops cleanly if the component is disabled.</summary>
        void OnDisable() => StopShake();
    }
}
