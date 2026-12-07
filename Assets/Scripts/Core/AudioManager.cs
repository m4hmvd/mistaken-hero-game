using UnityEngine;

namespace EinabMan.Core
{
    // Plays all background music and sound effects. There is only one of these in the game at a time.
    [DisallowMultipleComponent]
    public sealed class AudioManager : MonoBehaviour
    {
        // Any script can reach the audio player through AudioManager.Instance.
        public static AudioManager Instance { get; private set; }

        // Two speakers: one for looping music, one for short sound effects.
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        // Runs first: keeps only one AudioManager and creates the speakers if they were not set in the Inspector.
        private void Awake()
        {
            if (Instance && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (!musicSource)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.playOnAwake = false;
                musicSource.loop = true;
                musicSource.volume = 0.55f;
            }

            if (!sfxSource)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                sfxSource.volume = 0.85f;
            }
        }

        // Starts a music track (does nothing if that same track is already playing).
        public void PlayMusic(AudioClip clip)
        {
            if (!musicSource || !clip) return;
            if (musicSource.clip == clip && musicSource.isPlaying) return;
            musicSource.clip = clip;
            musicSource.loop = true;
            musicSource.Play();
        }

        // Stops the music completely.
        public void StopMusic()
        {
            if (musicSource) musicSource.Stop();
        }

        // Pauses the music. Returns true only if music was actually playing (so it can be resumed later).
        public bool PauseMusic()
        {
            if (!musicSource || !musicSource.isPlaying) return false;
            musicSource.Pause();
            return true;
        }

        // Continues the music from where it was paused.
        public void ResumeMusic()
        {
            if (musicSource) musicSource.UnPause();
        }

        // Plays a short sound effect once.
        public void PlaySFX(AudioClip clip)
        {
            if (sfxSource && clip) sfxSource.PlayOneShot(clip);
        }

        // Plays one sound picked at random from the list (useful for footsteps and hits).
        public void PlayRandomSFX(params AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0) return;
            PlaySFX(clips[Random.Range(0, clips.Length)]);
        }
    }
}
