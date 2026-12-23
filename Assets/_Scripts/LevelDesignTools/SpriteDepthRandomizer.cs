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

        [Tooltip("World-space Z distance between two consecutive sorting orders. Increase if sprites " +
                 "still swap/clip when the camera moves."), Min(0.001f), SerializeField]
        private float zSpacing = 0.1f;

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
                // Jitter within the first half of the order's slot so children that rolled the
                // same order don't share an identical Z (which makes their draw order flip as
                // the camera moves), while still never overlapping the next order's slot.
                float worldDepth = (order + Random.Range(0f, 0.5f)) * zSpacing;

                // Convert to local units so a scaled parent doesn't shrink the separation.
                float parentScaleZ = transform.lossyScale.z;
                if (Mathf.Abs(parentScaleZ) < 1e-5f) parentScaleZ = 1f;

                var pos = child.localPosition;
                pos.z = -worldDepth / parentScaleZ;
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
            Undo.SetCurrentGroupName("Randomize All Children");
            var group = Undo.GetCurrentGroup();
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

        [ContextMenu("Randomize Selected Children Z")]
        public void RandomizeSelectedChildren()
        {
#if UNITY_EDITOR
            // Selection.gameObjects rather than Selection.transforms: the latter drops any
            // object whose parent is also selected, which would discard the children
            // whenever this parent is part of the selection.
            var selectedChildren = new List<Transform>();
            foreach (var go in Selection.gameObjects)
            {
                var t = go.transform;
                if (t.parent == transform && !selectedChildren.Contains(t)) selectedChildren.Add(t);
            }

            if (selectedChildren.Count == 0)
            {
                Debug.LogWarning($"[{nameof(SpriteDepthRandomizer)}] No direct children of '{name}' are selected.", this);
                return;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Randomize Selected Children");
            var group = Undo.GetCurrentGroup();

            foreach (var child in selectedChildren)
            {
                ApplyRandomization(child);
            }

            Undo.CollapseUndoOperations(group);
#endif
        }
    }
}