using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;

namespace _Scripts.LevelDesignTools.Editor
{
    /// <summary>
    /// Draws a padlock on every Hierarchy row whose GameObject has a <see cref="SpriteDepthRandomizer"/>.
    /// Clicking it pins an Inspector to that object, so its children can be selected right away
    /// without reaching over to the Inspector's own lock button. Clicking it again unpins it.
    /// </summary>
    [InitializeOnLoad]
    internal static class SpriteDepthRandomizerHierarchyLock
    {
        private const float IconSize = 16f;
        private const float RightPadding = 2f;
        private const float IdleAlpha = 0.35f;

        private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        // The Inspector's lock has no public API: these internal members are what its own padlock uses.
        // If a Unity version renames them, everything falls back to ActiveEditorTracker.sharedTracker.
        private static readonly Type InspectorType =
            typeof(EditorWindow).Assembly.GetType("UnityEditor.InspectorWindow");
        private static readonly PropertyInfo IsLockedProperty = InspectorType?.GetProperty("isLocked", InstanceFlags);
        private static readonly PropertyInfo TrackerProperty = InspectorType?.GetProperty("tracker", InstanceFlags);

        private static readonly GUIContent LockContent = new GUIContent();
        private static GUIStyle _lockStyle;

        private readonly struct Inspector
        {
            public readonly EditorWindow Window; // null when using the shared-tracker fallback
            public readonly ActiveEditorTracker Tracker;

            public Inspector(EditorWindow window, ActiveEditorTracker tracker)
            {
                Window = window;
                Tracker = tracker;
            }
        }

        // Each Inspector keeps its lock in an internal EditorLockTracker that raises lockStateChanged
        // whenever the lock flips, whether from its padlock, its tab menu, a shortcut or this script.
        private static readonly FieldInfo LockTrackerField = FindField(InspectorType, "m_LockTracker");

        // Inspectors whose lock event we already listen to (listeners are dropped on domain reload,
        // and so is this set, so they get re-added afterwards).
        private static readonly HashSet<EditorWindow> HookedInspectors = new HashSet<EditorWindow>();

        static SpriteDepthRandomizerHierarchyLock()
        {
#if UNITY_6000_4_OR_NEWER
            EditorApplication.hierarchyWindowItemByEntityIdOnGUI += OnHierarchyItemGUI;
#else
            EditorApplication.hierarchyWindowItemOnGUI += OnHierarchyItemGUI;
#endif

            // Inspector windows may not exist yet while the editor is starting up.
            EditorApplication.delayCall += HookAllInspectors;
            // Catches Inspectors opened later (GetInspectors() also hooks any it comes across).
            Selection.selectionChanged += HookAllInspectors;
        }

        private static void HookAllInspectors()
        {
            HookedInspectors.RemoveWhere(window => !window);
            foreach (var _ in GetInspectors()) { } // enumerating hooks each Inspector
        }

        private static void Hook(EditorWindow window)
        {
            if (LockTrackerField == null || !window || !HookedInspectors.Add(window)) return;

            var lockTracker = LockTrackerField.GetValue(window);
            if (lockTracker == null) return;

            // An internal field declared on the base EditorLockTracker (a UnityEvent<bool>), raised by
            // its isLocked setter only when the value actually changes.
            object lockEvent = FindField(lockTracker.GetType(), "lockStateChanged")?.GetValue(lockTracker);

            if (lockEvent is UnityEvent<bool> unityEvent)
            {
                unityEvent.AddListener(OnInspectorLockStateChanged);
            }
        }

        private static void OnInspectorLockStateChanged(bool _)
        {
            EditorApplication.RepaintHierarchyWindow();
        }

        private static FieldInfo FindField(Type type, string name)
        {
            // Walk the base types too: the field may be private to a base class (PropertyEditor).
            for (; type != null; type = type.BaseType)
            {
                var field = type.GetField(name, InstanceFlags | BindingFlags.DeclaredOnly);
                if (field != null) return field;
            }

            return null;
        }

        // Unity 6 is moving from int instance IDs to EntityId: 6000.4 adds the EntityId hierarchy
        // callback and 6000.5 makes the int versions compile errors.
#if UNITY_6000_4_OR_NEWER
        private static void OnHierarchyItemGUI(EntityId entityId, Rect rowRect)
        {
            DrawLockToggle(EditorUtility.EntityIdToObject(entityId) as GameObject, rowRect);
        }
#else
        private static void OnHierarchyItemGUI(int instanceID, Rect rowRect)
        {
            // Obsolete (warning only) in 6000.3, which has no EntityId hierarchy callback yet.
#pragma warning disable CS0618
            DrawLockToggle(EditorUtility.InstanceIDToObject(instanceID) as GameObject, rowRect);
#pragma warning restore CS0618
        }
#endif

        private static void DrawLockToggle(GameObject go, Rect rowRect)
        {
            if (!go || !go.TryGetComponent<SpriteDepthRandomizer>(out _)) return;

            // Same style as the padlock in the Inspector's tab, so it reads as the same control.
            _lockStyle ??= new GUIStyle("IN LockButton");

            var iconRect = new Rect(
                rowRect.xMax - IconSize - RightPadding,
                rowRect.y + (rowRect.height - IconSize) * 0.5f,
                IconSize,
                IconSize);

            // Keep clear of the prefab-override arrow drawn at the right edge of prefab instance roots.
            if (PrefabUtility.IsAnyPrefabInstanceRoot(go)) iconRect.x -= IconSize;

            bool isLocked = TryFindInspectorLockedOn(go, out var lockedInspector);

            LockContent.tooltip = isLocked
                ? "Unlock the Inspector"
                : "Lock the Inspector on this object, so its children can be selected without losing it";

            // Like the eye/hand toggles: faint until hovered, fully visible while active.
            var previousColor = GUI.color;
            if (!isLocked && !rowRect.Contains(Event.current.mousePosition))
            {
                GUI.color = new Color(previousColor.r, previousColor.g, previousColor.b, previousColor.a * IdleAlpha);
            }

            bool wantLocked = GUI.Toggle(iconRect, isLocked, LockContent, _lockStyle);
            GUI.color = previousColor;

            if (wantLocked == isLocked) return;

            if (wantLocked) LockOn(go);
            else SetLocked(lockedInspector, false);

            EditorApplication.RepaintHierarchyWindow();
        }

        private static IEnumerable<Inspector> GetInspectors()
        {
            if (InspectorType == null || TrackerProperty == null)
            {
                yield return new Inspector(null, ActiveEditorTracker.sharedTracker);
                yield break;
            }

            foreach (var obj in Resources.FindObjectsOfTypeAll(InspectorType))
            {
                var window = (EditorWindow)obj;
                Hook(window);

                if (TrackerProperty.GetValue(window) is ActiveEditorTracker tracker)
                {
                    yield return new Inspector(window, tracker);
                }
            }
        }

        private static bool TryFindInspectorLockedOn(GameObject go, out Inspector result)
        {
            foreach (var inspector in GetInspectors())
            {
                if (IsLocked(inspector) && Shows(inspector, go))
                {
                    result = inspector;
                    return true;
                }
            }

            result = default;
            return false;
        }

        private static void LockOn(GameObject go)
        {
            // Prefer an Inspector that is following the selection; if they are all pinned to
            // something else, re-pin the first one; if none is open, open one.
            Inspector? chosen = null;
            Inspector? firstLocked = null;
            foreach (var inspector in GetInspectors())
            {
                if (!IsLocked(inspector))
                {
                    chosen = inspector;
                    break;
                }

                firstLocked ??= inspector;
            }

            chosen ??= firstLocked ?? OpenInspector();
            if (chosen == null) return;

            var target = chosen.Value;
            if (IsLocked(target)) SetLocked(target, false);

            Selection.activeGameObject = go;

            // An unlocked tracker only picks up a new selection on its next rebuild. Rebuild now,
            // or the lock below would pin whatever was selected before.
            target.Tracker.ForceRebuild();
            SetLocked(target, true);
        }

        private static Inspector? OpenInspector()
        {
            if (InspectorType == null || TrackerProperty == null) return null;

            var window = EditorWindow.GetWindow(InspectorType);
            return TrackerProperty.GetValue(window) is ActiveEditorTracker tracker
                ? new Inspector(window, tracker)
                : (Inspector?)null;
        }

        private static bool Shows(Inspector inspector, GameObject go)
        {
            var editors = inspector.Tracker.activeEditors;
            // For a GameObject, the first editor is the GameObject header, whose targets are the inspected objects.
            return editors.Length > 0 && editors[0] && Array.IndexOf(editors[0].targets, go) >= 0;
        }

        private static bool IsLocked(Inspector inspector)
        {
            if (inspector.Window && IsLockedProperty != null)
            {
                return (bool)IsLockedProperty.GetValue(inspector.Window);
            }

            return inspector.Tracker.isLocked;
        }

        private static void SetLocked(Inspector inspector, bool locked)
        {
            // Going through the window's own property keeps its padlock icon in sync.
            if (inspector.Window && IsLockedProperty != null && IsLockedProperty.CanWrite)
            {
                IsLockedProperty.SetValue(inspector.Window, locked);
                inspector.Window.Repaint();
                return;
            }

            inspector.Tracker.isLocked = locked;
            inspector.Tracker.ForceRebuild();
        }
    }
}
