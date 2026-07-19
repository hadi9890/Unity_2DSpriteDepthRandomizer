using UnityEngine;
using Random = UnityEngine.Random;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace _Scripts.LevelDesignTools
{
    [ExecuteAlways]
    [SelectionBase]
    public class SpriteDepthRandomizer : MonoBehaviour
    {
        [Header("Sorting Settings")]
        [Range(0, 50), SerializeField] private int min;
        [Range(5, 50), SerializeField] private int max = 18;

        [Header("Options")]
        [Tooltip("If true, only objects with Z = 0 will be randomized automatically."), SerializeField]
        private bool onlyRandomizeNew = true;

        [Tooltip("Randomize the child's SpriteRenderer sorting order."), SerializeField]
        private bool randomizeSortingOrder = true;

        [Tooltip("Randomize the child's local Z position (mapped from the sorting order)."), SerializeField]
        private bool randomizeZPosition = true;
        
        private void OnTransformChildrenChanged()
        {
            if (Application.isPlaying) return;
            SyncChildren();
        }

        private void OnValidate()
        {
            if (min > max) min = max - 1;
        }

        private void SyncChildren()
        {
#if UNITY_EDITOR
            // Group all changes into one Undo step
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Randomize Children");
            int group = Undo.GetCurrentGroup();
            
            // Detect and process newly added children
            foreach (Transform child in transform)
            {
                // If "onlyRandomizeNew" is true, skip objects already moved off the zero-plane
                if (onlyRandomizeNew && Mathf.Abs(child.localPosition.z) > 0.001f) continue;
                ApplyRandomization(child);
            }

            Undo.CollapseUndoOperations(group);
#endif
        }

        private void ApplyRandomization(Transform child)
        {
            if (!randomizeSortingOrder && !randomizeZPosition) return;

            var sr = child.GetComponent<SpriteRenderer>();

#if UNITY_EDITOR
            if (randomizeZPosition) Undo.RecordObject(child, "Randomize Transform");
            if (randomizeSortingOrder && sr) Undo.RecordObject(sr, "Randomize Sprite");
#endif

            int order = Random.Range(min, max + 1);

            if (randomizeSortingOrder && sr) sr.sortingOrder = order;

            if (randomizeZPosition)
            {
                var pos = child.localPosition;
                var zRatio = (float)order / max;
                pos.z = -zRatio;
                child.localPosition = pos;
            }

#if UNITY_EDITOR
            if (randomizeZPosition) EditorUtility.SetDirty(child);
            if (randomizeSortingOrder && sr) EditorUtility.SetDirty(sr);
#endif
        }
        
        [ContextMenu("Randomize All Children Z")]
        public void RandomizeAllChildren()
        {
#if UNITY_EDITOR
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Randomize Children");
            int group = Undo.GetCurrentGroup();
#endif

            foreach (Transform child in transform)
            {
                ApplyRandomization(child);
            }

#if UNITY_EDITOR
            Undo.CollapseUndoOperations(group);
#endif
        }
    }
}