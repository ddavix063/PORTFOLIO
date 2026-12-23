using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Quadra
{
    /// <summary>Cycles through the quality profiles configured in the Unity project.</summary>
    public sealed class QualitySettingsController : MonoBehaviour
    {
        private const string QualityPreferenceKey = "QUADRA_QUALITY_LEVEL";

        [SerializeField] private Button cycleQualityButton;
        [SerializeField] private TMP_Text qualityLabel;

        private int currentQualityLevel;

        private void Awake()
        {
            string[] qualityNames = QualitySettings.names;
            if (qualityNames == null || qualityNames.Length == 0)
            {
                RefreshLabel();
                if (cycleQualityButton) cycleQualityButton.interactable = false;
                return;
            }

            int savedLevel = PlayerPrefs.GetInt(QualityPreferenceKey, QualitySettings.GetQualityLevel());
            currentQualityLevel = Mathf.Clamp(savedLevel, 0, qualityNames.Length - 1);
            ApplyQuality(currentQualityLevel);

            if (cycleQualityButton)
                cycleQualityButton.onClick.AddListener(CycleQuality);
            RefreshLabel();
            if (cycleQualityButton)
                cycleQualityButton.interactable = qualityNames.Length > 1;
        }

        private void OnDestroy()
        {
            if (cycleQualityButton)
                cycleQualityButton.onClick.RemoveListener(CycleQuality);
        }

        public void CycleQuality()
        {
            int count = QualitySettings.names.Length;
            if (count <= 1) return;

            currentQualityLevel = (currentQualityLevel + 1) % count;
            ApplyQuality(currentQualityLevel);
            RefreshLabel();
        }

        private void ApplyQuality(int level)
        {
            QualitySettings.SetQualityLevel(level, true);
            PlayerPrefs.SetInt(QualityPreferenceKey, level);
            PlayerPrefs.Save();
        }

        private void RefreshLabel()
        {
            if (!qualityLabel) return;

            string[] names = QualitySettings.names;
            if (names == null || names.Length == 0)
            {
                qualityLabel.text = "QUALIDADE: PADRÃO";
                return;
            }

            int safeLevel = Mathf.Clamp(currentQualityLevel, 0, names.Length - 1);
            qualityLabel.text = "QUALIDADE: " + names[safeLevel].ToUpperInvariant();
        }
    }
}
