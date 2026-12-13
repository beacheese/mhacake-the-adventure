using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Marks solid ground that must never become Creampup's "safe ground" (where a pit, spikes or the
    /// chocolate river put him back): jelly pads, and later anything that moves or vanishes.
    /// </summary>
    [DisallowMultipleComponent]
    public class UnsafeGround : MonoBehaviour
    {
    }
}
