using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

[RequireComponent(typeof(Slider))]
public class ZT_VolumeSlider : MonoBehaviour
{
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private string parameterName;
    private Slider slider;
    void Awake()
    {
        slider = GetComponent<Slider>();
        slider.minValue = 0.0001f;
        slider.maxValue = 2f;
        slider.onValueChanged.AddListener(SetVolumn);
    }

    void Start()
    {
        SetVolumn(slider.value);
    }

    void SetVolumn(float value)
    {
        mixer.SetFloat(parameterName, Mathf.Log10(value) * 20f);
    }
}

