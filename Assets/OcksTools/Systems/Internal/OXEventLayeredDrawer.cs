#if UNITY_EDITOR

using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Draws OXEventLayered / OXEventLayered&lt;...&gt; in the same style as the other events:
/// a dark title bar ("Name (layered) [layers]" + "+ Layer") over a background box that holds one
/// collapsible event per layer. Each layer's header is: arrow, Layer number input, [listener count], remove.
/// Place in an "Editor" folder together with the other drawers.
/// </summary>
[CustomPropertyDrawer(typeof(OXEventLayeredMarker), true)]
public class OXEventLayeredDrawer : PropertyDrawer
{
    private const string ListName = "inspectorLayers";

    // ---- Easy tweaks ----
    // Font size of the "Add Layer" / "Remove Layer" button text.
    private const int ButtonFontSize = 11;
    // Height of those buttons in pixels (they are centered vertically in the header bar).
    private const float ButtonHeight = 16f;
    // Button widths in pixels.
    private const float AddButtonWidth = 76f;
    private const float RemoveButtonWidth = 92f;

    // Match CollapsibleUnityEventDrawer.
    private const float ListPadding = 6f;
    private const float ArrowIndent = 12f;
    private const float BottomSpacing = 4f;

    // Space between the body box edge and the layer boxes.
    private const float BodyPadX = 4f;
    private const float BodyPadTop = 3f;

    private static readonly GUIContent EventLabel = new GUIContent("Layer");

    private static readonly FieldInfo DrawerFieldInfoField =
        typeof(PropertyDrawer).GetField("m_FieldInfo", BindingFlags.NonPublic | BindingFlags.Instance);

    private const BindingFlags AnyField =
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    private static GUIStyle HeaderStyle => GUI.skin.FindStyle("RL Header") ?? EditorStyles.helpBox;
    private const float EmptyHeight = 26f;
    private static GUIStyle BodyStyle => GUI.skin.FindStyle("RL Background") ?? EditorStyles.helpBox;

    // miniButton has a fixed height that ignores the rect we give it (which made it sit low and clip
    // the bar's bottom edge). This copy honours the rect, so buttons can be centered in the bar.
    private static GUIStyle _buttonStyle;
    private static GUIStyle ButtonStyle
    {
        get
        {
            if (_buttonStyle == null)
            {
                _buttonStyle = new GUIStyle(EditorStyles.miniButton)
                {
                    fixedHeight = 0f,
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = ButtonFontSize,
                    padding = new RectOffset(4, 4, 0, 0)
                };
            }
            return _buttonStyle;
        }
    }

    // A button of the given width, right-aligned and vertically centered inside a header rect.
    private static Rect HeaderButtonRect(Rect r, float width)
    {
        float h = Mathf.Min(ButtonHeight, r.height);
        return new Rect(r.xMax - width - 2f, r.y + (r.height - h) * 0.5f, width, h);
    }

    private OXEventDrawer _eventDrawer;

    private static float Line => EditorGUIUtility.singleLineHeight;

    private static void EnsureInitialized(SerializedProperty property)
    {
        string key = "OXEventLayeredDrawer:" + property.serializedObject.targetObject.GetInstanceID() +
                     ":" + property.propertyPath;
        if (SessionState.GetBool(key, false)) return;
        SessionState.SetBool(key, true);
        property.isExpanded = true;
    }

    private OXEventDrawer GetEventDrawer()
    {
        if (_eventDrawer != null) return _eventDrawer;
        _eventDrawer = new OXEventDrawer();

        // FieldInfo of InspectorLayer.events, so the OXEvent drawer can find its inner UnityEvent.
        FieldInfo events = null;
        for (var t = fieldInfo?.FieldType; t != null && events == null; t = t.BaseType)
        {
            var list = t.GetField(ListName, AnyField);
            if (list == null) continue;
            var layerType = list.FieldType.GetGenericArguments()[0];
            events = layerType.GetField("events", BindingFlags.Instance | BindingFlags.Public);
        }
        DrawerFieldInfoField?.SetValue(_eventDrawer, events);
        return _eventDrawer;
    }

    private float BodyHeight(SerializedProperty list)
    {
        var drawer = GetEventDrawer();
        if (list.arraySize == 0) return EmptyHeight;

        float h = BodyPadTop;
        for (int i = 0; i < list.arraySize; i++)
        {
            var ev = list.GetArrayElementAtIndex(i).FindPropertyRelative("events");
            h += drawer.GetPropertyHeight(ev, EventLabel); // includes its own bottom spacing
        }
        return h;
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        EnsureInitialized(property);

        var list = property.FindPropertyRelative(ListName);
        float h = Line;
        if (list != null && property.isExpanded) h += BodyHeight(list);
        return h + BottomSpacing;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EnsureInitialized(property);

        var list = property.FindPropertyRelative(ListName);
        if (list == null)
        {
            EditorGUI.LabelField(position, label, new GUIContent("(not inspectable)"));
            return;
        }

        // ---- Title bar (same bar as the other events) ----
        var bar = new Rect(position.x, position.y, position.width, Line);
        if (Event.current.type == EventType.Repaint)
            HeaderStyle.Draw(bar, false, false, false, false);

        var inner = new Rect(bar.x + ListPadding, bar.y, bar.width - ListPadding * 2f, bar.height);
        var addRect = HeaderButtonRect(inner, AddButtonWidth);
        var foldRect = new Rect(inner.x + ArrowIndent, inner.y, inner.width - ArrowIndent - AddButtonWidth - 4f, inner.height);

        property.isExpanded = EditorGUI.Foldout(foldRect, property.isExpanded,
            new GUIContent($"{label.text} (layered)  [{list.arraySize}]", label.tooltip), true);

        if (GUI.Button(addRect, "Add Layer", ButtonStyle))
        {
            int next = 0;
            for (int i = 0; i < list.arraySize; i++)
                next = Mathf.Max(next, list.GetArrayElementAtIndex(i).FindPropertyRelative("layer").intValue + 1);

            list.arraySize++;
            var el = list.GetArrayElementAtIndex(list.arraySize - 1);
            el.FindPropertyRelative("layer").intValue = next;

            // New elements copy the previous one; start with an empty listener list.
            var calls = el.FindPropertyRelative("events.inspectorEvent.m_PersistentCalls.m_Calls");
            if (calls != null) calls.arraySize = 0;
            property.isExpanded = true;
        }

        if (!property.isExpanded) return;

        // ---- Body box ----
        float bodyH = BodyHeight(list);
        var body = new Rect(position.x, position.y + Line, position.width, bodyH);
        if (Event.current.type == EventType.Repaint)
            BodyStyle.Draw(body, false, false, false, false);

        var drawer = GetEventDrawer();
        float y = body.y + BodyPadTop;
        float x = body.x + BodyPadX;
        float w = body.width - BodyPadX * 2f;
        int remove = -1;

        if (list.arraySize == 0)
        {
            // Plain left-aligned label, padded like the empty list of a normal event.
            EditorGUI.LabelField(new Rect(body.x + 8f, body.y + 3f, body.width - 16f, Line), "List is Empty");
            return;
        }

        for (int i = 0; i < list.arraySize; i++)
        {
            var el = list.GetArrayElementAtIndex(i);
            var layerProp = el.FindPropertyRelative("layer");
            var evProp = el.FindPropertyRelative("events");
            int index = i;

            // Header of each layer: [arrow] [Layer input] [count]  ...  [-]
            drawer.HeaderContent = (r, count) =>
            {
                var removeRect = HeaderButtonRect(r, RemoveButtonWidth);
                var layerRect = new Rect(r.x, r.y, 96f, r.height);
                var countRect = new Rect(layerRect.xMax + 6f, r.y, 60f, r.height);

                float oldLabel = EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth = 38f;
                EditorGUI.PropertyField(layerRect, layerProp, EventLabel);
                EditorGUIUtility.labelWidth = oldLabel;

                EditorGUI.LabelField(countRect, $"[{count}]");

                if (GUI.Button(removeRect, "Remove Layer", ButtonStyle)) remove = index;
            };

            float eh = drawer.GetPropertyHeight(evProp, EventLabel);
            drawer.OnGUI(new Rect(x, y, w, eh), evProp, EventLabel);
            y += eh;
        }

        drawer.HeaderContent = null;

        if (remove >= 0)
        {
            list.DeleteArrayElementAtIndex(remove);
            GUI.changed = true;
        }
    }
}
#endif
