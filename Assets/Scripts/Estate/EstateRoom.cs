using IdleEras.Core;
using UnityEngine;

namespace IdleEras.Estate
{
    /// <summary>
    /// Marks the estate scene. Blacksmithing here uses the furnace bonus.
    /// </summary>
    public class EstateRoom : MonoBehaviour
    {
        void Start()
        {
            if (GameManager.Instance != null && GameManager.Instance.Data != null)
                GameManager.Instance.Data.stationMode = 1;
        }
    }
}
