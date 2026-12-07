using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using Unity.XR.CoreUtils;

namespace Mason
{
    /// <summary>
    /// Accessibility controls for an XR scene: music volume, SFX volume,
    /// and a user-adjustable height correction applied to XR Origin itself.
    /// Attach to an active GameObject (not the hidden settings Canvas).
    /// </summary>
    public class PlaygroundSettings : MonoBehaviour
    {
        [Header("UI Sliders")]
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider soundEffectsSlider;
        [SerializeField] private Slider heightSlider;

        [Header("Audio Mixer")]
        [SerializeField] private AudioMixer audioMixer;
        [SerializeField] private string musicParameter = "MusicVolume";
        [SerializeField] private string soundEffectsParameter = "SFXVolume";

        [Header("XR Height Adjustment")]
        [Tooltip("Drag your existing XR Origin GameObject here. No extra offset object is needed.")]
        [SerializeField] private XROrigin xrOrigin;
        [SerializeField] private float minimumHeightOffset = -0.35f;
        [SerializeField] private float maximumHeightOffset = 0.35f;

        private const string MusicKey = "Mason.Settings.Music";
        private const string SfxKey = "Mason.Settings.SFX";
        private const string HeightKey = "Mason.Settings.HeightOffset";

        private float appliedHeightOffset;
        private bool initialized;

        private void Start()
        {
            if (xrOrigin == null)
                xrOrigin = FindAnyObjectByType<XROrigin>();

            if (xrOrigin == null)
                Debug.LogWarning("PlaygroundSettings: Assign XR Origin to enable height control.", this);

            float music = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 1f));
            float sfx = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxKey, 1f));
            float height = Mathf.Clamp(PlayerPrefs.GetFloat(HeightKey, 0f),
                minimumHeightOffset, maximumHeightOffset);

            if (musicSlider != null)
            {
                musicSlider.minValue = 0f;
                musicSlider.maxValue = 1f;
                musicSlider.SetValueWithoutNotify(music);
                musicSlider.onValueChanged.AddListener(SetMusicVolume);
            }
            if (soundEffectsSlider != null)
            {
                soundEffectsSlider.minValue = 0f;
                soundEffectsSlider.maxValue = 1f;
                soundEffectsSlider.SetValueWithoutNotify(sfx);
                soundEffectsSlider.onValueChanged.AddListener(SetSoundEffectsVolume);
            }
            if (heightSlider != null)
            {
                heightSlider.minValue = minimumHeightOffset;
                heightSlider.maxValue = maximumHeightOffset;
                heightSlider.SetValueWithoutNotify(height);
                heightSlider.onValueChanged.AddListener(SetHeightOffset);
            }

            initialized = true;
            ApplyVolume(musicParameter, music);
            ApplyVolume(soundEffectsParameter, sfx);
            ApplyHeight(height);
        }

        public void SetMusicVolume(float linearVolume)
        {
            linearVolume = Mathf.Clamp01(linearVolume);
            ApplyVolume(musicParameter, linearVolume);
            PlayerPrefs.SetFloat(MusicKey, linearVolume);
        }

        public void SetSoundEffectsVolume(float linearVolume)
        {
            linearVolume = Mathf.Clamp01(linearVolume);
            ApplyVolume(soundEffectsParameter, linearVolume);
            PlayerPrefs.SetFloat(SfxKey, linearVolume);
        }

        public void SetHeightOffset(float offsetMeters)
        {
            offsetMeters = Mathf.Clamp(offsetMeters, minimumHeightOffset, maximumHeightOffset);
            ApplyHeight(offsetMeters);
            PlayerPrefs.SetFloat(HeightKey, offsetMeters);
        }

        private void ApplyVolume(string exposedParameter, float linearVolume)
        {
            if (audioMixer == null || string.IsNullOrEmpty(exposedParameter))
                return;

            float decibels = linearVolume <= 0.0001f
                ? -80f
                : Mathf.Clamp(20f * Mathf.Log10(linearVolume), -80f, 0f);

            if (!audioMixer.SetFloat(exposedParameter, decibels))
                Debug.LogWarning($"PlaygroundSettings: Audio Mixer parameter '{exposedParameter}' was not found or exposed.", this);
        }

        private void ApplyHeight(float offsetMeters)
        {
            if (xrOrigin == null) return;

            // Move the entire XR rig, including the tracked camera and controllers.
            // Apply only the change from the previous setting: Unity tracking and
            // teleport movement can continue to update the rig independently.
            float change = offsetMeters - appliedHeightOffset;
            xrOrigin.transform.position += Vector3.up * change;
            appliedHeightOffset = offsetMeters;
        }

        private void OnDestroy()
        {
            if (!initialized) return;
            if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(SetMusicVolume);
            if (soundEffectsSlider != null) soundEffectsSlider.onValueChanged.RemoveListener(SetSoundEffectsVolume);
            if (heightSlider != null) heightSlider.onValueChanged.RemoveListener(SetHeightOffset);
            PlayerPrefs.Save();
        }
    }
}
