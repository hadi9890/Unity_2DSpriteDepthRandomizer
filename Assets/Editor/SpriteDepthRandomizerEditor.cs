using UnityEditor;
using UnityEngine;

namespace _Scripts.LevelDesignTools.Editor
{
    [CustomEditor(typeof(SpriteDepthRandomizer))]
    public class SpriteDepthRandomizerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            var randomZ = (SpriteDepthRandomizer)target;

            if (GUILayout.Button("Randomize All Children"))
            {
                randomZ.RandomizeAllChildren();
            }

            if (GUILayout.Button("Randomize Selected Children"))
            {
                randomZ.RandomizeSelectedChildren();
            }
        }
    }
}
