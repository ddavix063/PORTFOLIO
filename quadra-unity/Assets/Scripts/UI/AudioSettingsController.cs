using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Quadra
{
    /// <summary>Applies the menu's master-volume slider to Unity's global audio listener.</summary>
    public sealed class AudioSettingsController : MonoBehaviour
    {
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private TMP_Text masterVolumeLabel;

        private void Awake()
        {
            if (!masterVolumeSlider)
            {
                Debug.LogWarning("QUADRA: controle de volume não foi atribuído.", this);
                return;
            }

            masterVolumeSlider.SetValueWithoutNotify(Mathf.Clamp01(AudioListener.volume));
            masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
            RefreshLabel(masterVolumeSlider.value);
        }

        private void OnDestroy()
        {
            if (masterVolumeSlider)
                masterVolumeSlider.onValueChanged.RemoveListener(SetMasterVolume);
        }

        private void SetMasterVolume(float value)
        {
            AudioListener.volume = Mathf.Clamp01(value);
            RefreshLabel(AudioListener.volume);
        }

        private void RefreshLabel(float value)
        {
            if (masterVolumeLabel)
                masterVolumeLabel.text = "VOLUME  " + Mathf.RoundToInt(value * 100f) + "%";
        }
    }
}
