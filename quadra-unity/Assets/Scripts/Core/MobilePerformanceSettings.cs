using UnityEngine;

namespace Quadra
{
    /// <summary>Applies conservative frame pacing defaults on supported mobile platforms.</summary>
    public sealed class MobilePerformanceSettings : MonoBehaviour
    {
        [SerializeField, Range(30, 120)] private int mobileTargetFrameRate = 60;

        private void Awake()
        {
#if UNITY_IOS || UNITY_ANDROID
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Mathf.Clamp(mobileTargetFrameRate, 30, 120);
#endif
        }
    }
}
