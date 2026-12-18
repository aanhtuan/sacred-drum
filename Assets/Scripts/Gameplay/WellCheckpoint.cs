using UnityEngine;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class WellCheckpoint : MonoBehaviour
    {
        [SerializeField] private string checkpointName;
        [SerializeField] private SpriteRenderer lantern;
        [SerializeField] private Sprite litSprite;

        internal readonly CheckpointRest Rest = new();
        public string CheckpointName => checkpointName;

        internal void Save()
        {
            if (litSprite) lantern.sprite = litSprite;
            lantern.color = Color.white;
        }
    }
}
