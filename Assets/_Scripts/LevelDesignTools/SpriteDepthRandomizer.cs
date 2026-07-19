using System.Collections.Generic;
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
        [Tooltip("Randomize the child's SpriteRenderer sorting order."), SerializeField]
        private bool randomizeSortingOrder = true;

        [Tooltip("Randomize the child's local Z position (mapped from the sorting order)."), SerializeField]
        private bool randomizeZPosition = true;

        // Serialized as direct object references (not GlobalObjectId strings): a freshly
        // duplicated child's GlobalObjectId can collide with its source until the scene is
        // saved once, but its Transform reference is always distinct immediately.
        [SerializeField, HideInInspector] private List<Transform> knownChildren = new List<Transform>();
        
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
            // Grouping all changes into one Undo step
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Randomize Children");
            int group = Undo.GetCurrentGroup();

            var currentChildren = new List<Transform>();
            var newChildren = new List<Transform>();

            // Only randomize children not already known: duplicates are new Transform
            // instances the moment they're created, so reference identity reliably tells
            // a fresh duplicate apart from the original it was copied from.
            foreach (Transform child in transform)
            {
                currentChildren.Add(child);
                if (!knownChildren.Contains(child)) newChildren.Add(child);
            }

            knownChildren = currentChildren;

            if (newChildren.Count > 0)
            {
                // Deferred: Unity's own duplicate/paste handling re-applies the source's
                // localPosition to the new child right after this callback returns, so a
                // position write made here gets silently skipped. Waiting a tick lets
                // that finalization finish first.
                EditorApplication.delayCall += () =>
                {
                    foreach (var child in newChildren)
                    {
                        if (child) ApplyRandomization(child);
                    }
                };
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
            var currentChildren = new List<Transform>();
#endif

            foreach (Transform child in transform)
            {
#if UNITY_EDITOR
                currentChildren.Add(child);
#endif
                ApplyRandomization(child);
            }

#if UNITY_EDITOR
            knownChildren = currentChildren;
            Undo.CollapseUndoOperations(group);
#endif
        }
    }
}