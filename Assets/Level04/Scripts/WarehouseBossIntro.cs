using System.Collections;
using EinabMan.Player;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace EinabMan.Level04
{
    // A single-use full-screen video overlay; all objects are local to Level04.
    public sealed class WarehouseBossIntro : MonoBehaviour
    {
        private const float GameFadeDuration = .35f;
        private const float VideoFadeDuration = .35f;
        private GameObject overlay;
        private GameObject videoLayer;
        private Image fade;
        private VideoPlayer video;
        private RenderTexture target;
        private PlayerController movement;
        private PlayerAbilities abilities;
        private bool movementWasEnabled, abilitiesWereEnabled, locked;
        private float previousTimeScale;
        private bool ended, failed;

        public IEnumerator Play(PlayerHealth player)
        {
            var clip = Resources.Load<VideoClip>("Level04/BossIntro");
            if (!clip)
            {
                Debug.LogWarning("Level04 boss intro video is missing; continuing to boss.");
                yield break;
            }

            movement = player.GetComponent<PlayerController>();
            abilities = player.GetComponent<PlayerAbilities>();
            movementWasEnabled = movement && movement.enabled;
            abilitiesWereEnabled = abilities && abilities.enabled;
            if (abilities)
            {
                abilities.CancelPendingActions();
                abilities.enabled = false;
            }
            if (movement) movement.enabled = false;
            var body = player.GetComponent<Rigidbody2D>();
            if (body) body.velocity = Vector2.zero;
            previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            locked = true;
            Time.timeScale = 0f;

            CreateOverlay(clip);
            // The video layer is initially hidden, so gameplay remains visible during this fade.
            yield return FadeTo(1f, GameFadeDuration);
            videoLayer.SetActive(true);
            video.Prepare();
            float deadline = Time.realtimeSinceStartup + 12f;
            while (!video.isPrepared && !failed && Time.realtimeSinceStartup < deadline)
                yield return null;

            if (video.isPrepared && !failed)
            {
                video.Play();
                float frameDeadline = Time.realtimeSinceStartup + 3f;
                while (!failed && !ended && video.frame < 0 && Time.realtimeSinceStartup < frameDeadline)
                    yield return null;

                if (!failed && !ended && video.frame >= 0)
                {
                    yield return FadeTo(0f, VideoFadeDuration);
                    deadline = Time.realtimeSinceStartup + (float)clip.length + 10f;
                    // Fade over the final frames instead of waiting until the decoder stops.
                    while (!ended && !failed && Time.realtimeSinceStartup < deadline)
                    {
                        float remaining = (float)(clip.length - video.time);
                        SetFade(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - remaining / VideoFadeDuration)));
                        yield return null;
                    }
                    if (!ended && !failed)
                        Debug.LogWarning("Level04 boss intro playback timed out; continuing to boss.");
                }
                else if (!failed && !ended)
                    Debug.LogWarning("Level04 boss intro first frame timed out; continuing to boss.");
            }
            else if (!failed)
                Debug.LogWarning("Level04 boss intro preparation timed out; continuing to boss.");

            // Keep the frame covered while switching back to gameplay, even on video error.
            SetFade(1f);
            video.Stop();
            videoLayer.SetActive(false);
            yield return null;
            // Keep gameplay frozen and controls locked until the return fade is complete.
            yield return FadeTo(0f, GameFadeDuration);
            Cleanup();
        }

        private void CreateOverlay(VideoClip clip)
        {
            overlay = new GameObject("Level04 Boss Intro", typeof(RectTransform), typeof(Canvas));
            overlay.transform.SetParent(transform, false);
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32760;

            videoLayer = new GameObject("Video Layer", typeof(RectTransform), typeof(Image));
            videoLayer.transform.SetParent(overlay.transform, false);
            Stretch(videoLayer.GetComponent<RectTransform>());
            videoLayer.GetComponent<Image>().color = Color.black;
            var screen = new GameObject("Video Screen", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            screen.transform.SetParent(videoLayer.transform, false);
            Stretch(screen.GetComponent<RectTransform>());
            var image = screen.GetComponent<RawImage>();
            image.color = Color.white;
            image.raycastTarget = false;
            var fit = screen.GetComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = (float)clip.width / Mathf.Max(1f, clip.height);
            target = new RenderTexture((int)clip.width, (int)clip.height, 0, RenderTextureFormat.ARGB32);
            target.Create();
            image.texture = target;
            var old = RenderTexture.active;
            RenderTexture.active = target;
            GL.Clear(true, true, Color.black);
            RenderTexture.active = old;
            videoLayer.SetActive(false);

            // The fade must be drawn above BOTH the game and the video, not behind the video.
            var curtain = new GameObject("Fade Curtain", typeof(RectTransform), typeof(Image));
            curtain.transform.SetParent(overlay.transform, false);
            Stretch(curtain.GetComponent<RectTransform>());
            fade = curtain.GetComponent<Image>();
            fade.raycastTarget = false;
            SetFade(0f);

            video = overlay.AddComponent<VideoPlayer>();
            video.playOnAwake = false;
            video.source = VideoSource.VideoClip;
            video.clip = clip;
            video.renderMode = VideoRenderMode.RenderTexture;
            video.targetTexture = target;
            video.aspectRatio = VideoAspectRatio.Stretch;
            video.timeReference = VideoTimeReference.Freerun;
            video.isLooping = false;
            video.waitForFirstFrame = true;
            video.skipOnDrop = true;
            video.audioOutputMode = VideoAudioOutputMode.Direct;
            if (clip.audioTrackCount > 0)
            {
                video.controlledAudioTrackCount = 1;
                video.EnableAudioTrack(0, true);
                video.SetDirectAudioVolume(0, 1f);
            }
            video.loopPointReached += OnEnded;
            video.errorReceived += OnError;
        }

        private void SetFade(float alpha)
        {
            if (fade) fade.color = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
        }

        private IEnumerator FadeTo(float alpha, float duration)
        {
            float start = fade.color.a;
            float began = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - began < duration)
            {
                float t = (Time.realtimeSinceStartup - began) / duration;
                SetFade(Mathf.SmoothStep(start, alpha, t));
                yield return null;
            }
            SetFade(alpha);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private void OnEnded(VideoPlayer source) { ended = true; }
        private void OnError(VideoPlayer source, string message)
        {
            failed = true;
            Debug.LogWarning("Level04 boss intro video: " + message);
        }

        private void Cleanup()
        {
            if (video)
            {
                video.loopPointReached -= OnEnded;
                video.errorReceived -= OnError;
                video.Stop();
                video.targetTexture = null;
                video = null;
            }
            if (overlay)
            {
                overlay.SetActive(false);
                Destroy(overlay);
                overlay = null;
            }
            if (target)
            {
                target.Release();
                Destroy(target);
                target = null;
            }
            if (!locked) return;
            locked = false;
            Time.timeScale = previousTimeScale;
            if (movement) movement.enabled = movementWasEnabled;
            if (abilities) abilities.enabled = abilitiesWereEnabled;
        }

        private void OnDestroy() { Cleanup(); }
    }
}
