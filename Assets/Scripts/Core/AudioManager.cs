using UnityEngine;

namespace EinabMan.Core
{
    [DisallowMultipleComponent]
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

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

        public void PlayMusic(AudioClip clip)
        {
            if (!musicSource || !clip) return;
            if (musicSource.clip == clip && musicSource.isPlaying) return;
            musicSource.clip = clip;
            musicSource.loop = true;
            musicSource.Play();
        }

        public void StopMusic()
        {
            if (musicSource) musicSource.Stop();
        }

        public bool PauseMusic()
        {
            if (!musicSource || !musicSource.isPlaying) return false;
            musicSource.Pause();
            return true;
        }

        public void ResumeMusic()
        {
            if (musicSource) musicSource.UnPause();
        }

        public void PlaySFX(AudioClip clip)
        {
            if (sfxSource && clip) sfxSource.PlayOneShot(clip);
        }

        public void PlayRandomSFX(params AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0) return;
            PlaySFX(clips[Random.Range(0, clips.Length)]);
        }
    }
}
