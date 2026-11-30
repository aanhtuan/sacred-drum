using UnityEngine;

namespace SacredDrum.Gameplay
{
    public sealed class PlayerStealth : MonoBehaviour
    {
        public bool IsHidden { get; private set; }

        public void SetHidden(bool hidden)
        {
            IsHidden = hidden;
        }
    }
}
