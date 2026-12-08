#if UNITY_EDITOR

using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Draws any OXEvent / OXEvent&lt;...&gt; (up to 4 type arguments) with the same collapsible,
/// one-row-per-listener inspector as CollapsibleUnityEventDrawer.
/// It simply forwards to the serialized "inspectorEvent" UnityEvent inside the OXEvent.
/// Place this file in any folder named "Editor", next to CollapsibleUnityEventDrawer.cs.
/// </summary>
[CustomPropertyDrawer(typeof(OXEventMarker), true)]
public class OXEventDrawer : PropertyDrawer
{
    private const string InnerFieldName = "inspectorEvent";

    private static readonly FieldInfo DrawerFieldInfoField =
        typeof(PropertyDrawer).GetField("m_FieldInfo", BindingFlags.NonPublic | BindingFlags.Instance);

    private CollapsibleUnityEventDrawer _inner;

    /// <summary>Replaces the header title (set before OnGUI). Receives the rect after the arrow and the listener count.</summary>
    public Action<Rect, int> HeaderContent;

    private CollapsibleUnityEventDrawer GetInner()
    {
        if (_inner != null) return _inner;

        _inner = new CollapsibleUnityEventDrawer();

        // Give it the FieldInfo of the inner UnityEvent so it can read the argument types.
        Type t = fieldInfo?.FieldType;
        if (t != null && (t.IsArray || t.IsGenericType && t.GetGenericTypeDefinition() == typeof(System.Collections.Generic.List<>)))
            t = t.IsArray ? t.GetElementType() : t.GetGenericArguments()[0];

        var inner = t?.GetField(InnerFieldName,
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        DrawerFieldInfoField?.SetValue(_inner, inner);
        return _inner;
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        var ev = property.FindPropertyRelative(InnerFieldName);
        if (ev == null) return EditorGUIUtility.singleLineHeight;
        return GetInner().GetPropertyHeight(ev, label);
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        var ev = property.FindPropertyRelative(InnerFieldName);
        if (ev == null)
        {
            EditorGUI.LabelField(position, label, new GUIContent("(not inspectable)"));
            return;
        }
        var inner = GetInner();
        inner.HeaderContent = HeaderContent;
        inner.OnGUI(position, ev, label);
    }
}
#endif
