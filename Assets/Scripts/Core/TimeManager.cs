using UnityEngine;

namespace IdleEras.Core
{
    /// <summary>
    /// Applies offline time when the save is loaded. Action simulation consumes pendingOfflineSeconds later.
    /// </summary>
    public class TimeManager : MonoBehaviour
    {
        [Tooltip("Fraction of full speed used after the first 24 hours offline. Working default is 25% because the design did not specify the percentage.")]
        [Range(0f, 1f)]
        public float reducedRate = 0.25f;

        public OfflineWindow LastWindow { get; private set; }

        public OfflineWindow Apply(PlayerData data)
        {
            LastWindow = OfflineProgress.ApplyTo(data, System.DateTime.UtcNow, reducedRate);
            return LastWindow;
        }
    }
}
