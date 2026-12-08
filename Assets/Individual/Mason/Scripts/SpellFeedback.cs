
using UnityEngine;
using UnityEngine.Audio;

namespace Mason
{
    public class SpellFeedback : MonoBehaviour
    {
        [Header("Audio")]
        [SerializeField] private AudioClip spawnSound;
        [SerializeField] private AudioClip throwSound;
        [SerializeField] private AudioClip impactSound;

        [Header("Audio Mixer")]
        [SerializeField] private AudioMixerGroup sfxMixerGroup;

        [Header("Settings")]
        [SerializeField, Range(0f, 1f)]
        private float volume = 0.8f;

        [SerializeField] private float minDistance = 1f;
        [SerializeField] private float maxDistance = 20f;

        public void OnSpawn()
        {
            PlaySound(spawnSound, transform.position);
        }

        public void OnThrow()
        {
            PlaySound(throwSound, transform.position);
        }

        public void OnImpact(Vector3 position)
        {
            PlaySound(impactSound, position);
        }

        private void PlaySound(AudioClip clip, Vector3 position)
        {
            if (clip == null)
                return;

            GameObject audioObject = new GameObject(
                "Spell Audio - " + clip.name);

            audioObject.transform.position = position;

            AudioSource source =
                audioObject.AddComponent<AudioSource>();

            // Route spell audio through the SFX mixer.
            source.outputAudioMixerGroup = sfxMixerGroup;

            source.playOnAwake = false;
            source.clip = clip;
            source.volume = volume;

            // 1 means fully 3D positional audio.
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = minDistance;
            source.maxDistance = maxDistance;

            source.Play();

            // Sound continues even if the spell is destroyed.
            Destroy(audioObject, clip.length + 0.2f);
        }
    }
}
