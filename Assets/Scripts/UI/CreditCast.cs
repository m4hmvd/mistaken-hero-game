using UnityEngine;

namespace EinabMan.UI
{
    // Lives in Resources so the credits never depend on a scene edit surviving.
    [CreateAssetMenu(menuName = "Einab Man/Credit Cast")]
    public sealed class CreditCast : ScriptableObject
    {
        [System.Serializable]
        // One character in the credits: its idle frames, where its feet go, how tall it is, which way it faces, and whether it stands in the back row.
        public struct Character
        {
            public Sprite[] frames;
            [Tooltip("Bottom-centre of the sprite cell, in 1920-wide canvas units.")]
            public Vector2 feet;
            public float height;
            public bool faceLeft;
            [Tooltip("Back-row characters are drawn first and darkened.")]
            public bool behind;
        }

        // The list of characters (edit it in the Inspector on the CreditCast asset).
        [SerializeField] private Character[] characters;

        public Character[] Characters => characters;
    }
}
