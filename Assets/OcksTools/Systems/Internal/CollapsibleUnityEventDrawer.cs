#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Events;
using Object = UnityEngine.Object;

/// <summary>
/// Makes every UnityEvent (and UnityEvent&lt;T&gt;, custom subclasses) collapsible in the inspector.
/// Collapsed by default. Place this file in any folder named "Editor".
///
/// Expanded, it is Unity's own list (header, background, add/remove/reorder), but:
///  - the header content is replaced with a foldout
///  - each listener is drawn on ONE row: [Runtime Mode] [Object] [Function (+ static argument)]
///  - adjacent events overlap their borders by 1px so the borders don't double up
/// </summary>
[CustomPropertyDrawer(typeof(UnityEventBase), true)]
public class CollapsibleUnityEventDrawer : PropertyDrawer
{
    private static readonly Type BuiltInDrawerType =
        typeof(Editor).Assembly.GetType("UnityEditorInternal.UnityEventDrawer");

    private static readonly FieldInfo DrawerFieldInfoField =
        typeof(PropertyDrawer).GetField("m_FieldInfo", BindingFlags.NonPublic | BindingFlags.Instance);

    private static readonly FieldInfo InnerListField =
        BuiltInDrawerType?.GetField("m_ReorderableList", BindingFlags.NonPublic | BindingFlags.Instance);

    private static readonly Dictionary<Type, Type[]> ArgTypeCache = new Dictionary<Type, Type[]>();

    // ReorderableList insets its header content by this much.
    private const float ListPadding = 6f;

    // Extra left padding so the foldout arrow doesn't rub against the header's left edge.
    // Increase if you want more space, decrease for less.
    private const float ArrowIndent = 12f;

    // Empty space added below every event so neighbouring events (and their borders) don't touch.
    private const float BottomSpacing = 4f;

    // Makes events start expanded the first time they're seen (per property, per editor session).
    private static void EnsureInitialized(SerializedProperty property)
    {
        string key = "CollapsibleUnityEventDrawer:" + property.serializedObject.targetObject.GetInstanceID() +
                     ":" + property.propertyPath;
        if (SessionState.GetBool(key, false)) return;

        SessionState.SetBool(key, true);
        property.isExpanded = true;
    }

    // Layout of the single listener row.
    private const float ElementPadding = 2f;
    private const float ColumnGap = 4f;
    private const float StateWidthFraction = 0.24f;
    private const float ObjectWidthFraction = 0.28f;

    // Same style Unity's ReorderableList uses for its header bar.
    private static GUIStyle HeaderStyle => GUI.skin.FindStyle("RL Header") ?? EditorStyles.helpBox;

    // One built-in drawer per property, since it keeps per-property list state.
    private readonly Dictionary<string, PropertyDrawer> _inner = new Dictionary<string, PropertyDrawer>();

    #region Inner drawer / list plumbing

    private PropertyDrawer GetInner(SerializedProperty property)
    {
        string key = property.serializedObject.targetObject.GetInstanceID() + ":" + property.propertyPath;

        if (!_inner.TryGetValue(key, out var drawer) || drawer == null)
        {
            drawer = (PropertyDrawer)Activator.CreateInstance(BuiltInDrawerType);
            DrawerFieldInfoField?.SetValue(drawer, fieldInfo);
            _inner[key] = drawer;
        }
        return drawer;
    }

    private static ReorderableList GetInnerList(PropertyDrawer inner)
    {
        return InnerListField?.GetValue(inner) as ReorderableList;
    }

    private void ConfigureList(PropertyDrawer inner, SerializedProperty property, GUIContent label)
    {
        var list = GetInnerList(inner);
        if (list == null) return;

        // Foldout in the header, one-row elements.
        list.drawHeaderCallback = rect => DrawHeaderContent(rect, property, label);
        list.elementHeight = EditorGUIUtility.singleLineHeight + ElementPadding * 2f;
        list.elementHeightCallback = null;
        list.drawElementCallback = (rect, index, active, focused) => DrawElement(rect, index, property);
    }

    private static int GetListenerCount(SerializedProperty property)
    {
        var calls = property.FindPropertyRelative("m_PersistentCalls.m_Calls");
        return calls != null ? calls.arraySize : 0;
    }

    #endregion

    #region Event signature

    private Type[] GetEventArgTypes()
    {
        Type t = fieldInfo?.FieldType;
        if (t == null) return Type.EmptyTypes;

        if (t.IsArray)
            t = t.GetElementType();
        else if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>))
            t = t.GetGenericArguments()[0];

        if (ArgTypeCache.TryGetValue(t, out var cached))
            return cached;

        Type[] result = Type.EmptyTypes;
        for (var cur = t; cur != null; cur = cur.BaseType)
        {
            if (cur.IsGenericType && cur.Name.StartsWith("UnityEvent`"))
            {
                result = cur.GetGenericArguments();
                break;
            }
        }

        ArgTypeCache[t] = result;
        return result;
    }

    private string GetSignature()
    {
        return string.Join(", ", GetEventArgTypes().Select(a => a.Name));
    }

    #endregion

    #region Header

    /// <summary>Draws the foldout + "Name (Params)  [count]" inside a header rect.</summary>
    private void DrawHeaderContent(Rect rect, SerializedProperty property, GUIContent label)
    {
        rect.xMin += ArrowIndent;
        int count = GetListenerCount(property);

        // Custom header (used by the layered OXEvent drawer): just an arrow, then whatever the caller draws.
        if (HeaderContent != null)
        {
            var arrow = new Rect(rect.x, rect.y, 14f, rect.height);
            EditorGUI.BeginProperty(arrow, label, property);
            property.isExpanded = EditorGUI.Foldout(arrow, property.isExpanded, GUIContent.none, true);
            EditorGUI.EndProperty();

            rect.xMin += 16f;
            HeaderContent(rect, count);
            return;
        }

        var headerLabel = new GUIContent($"{label.text} ({GetSignature()})  [{count}]", label.tooltip);

        EditorGUI.BeginProperty(rect, label, property);
        property.isExpanded = EditorGUI.Foldout(rect, property.isExpanded, headerLabel, true);
        EditorGUI.EndProperty();
    }

    /// <summary>Replaces the header title. Receives the rect after the arrow and the listener count. Set before OnGUI.</summary>
    public Action<Rect, int> HeaderContent;

    #endregion

    #region Single-row listener element

    private void DrawElement(Rect rect, int index, SerializedProperty property)
    {
        var calls = property.FindPropertyRelative("m_PersistentCalls.m_Calls");
        if (calls == null || index < 0 || index >= calls.arraySize) return;

        var call = calls.GetArrayElementAtIndex(index);
        var stateProp = call.FindPropertyRelative("m_CallState");
        var targetProp = call.FindPropertyRelative("m_Target");
        var targetTypeProp = call.FindPropertyRelative("m_TargetAssemblyTypeName");
        var methodProp = call.FindPropertyRelative("m_MethodName");
        var modeProp = call.FindPropertyRelative("m_Mode");
        var argsProp = call.FindPropertyRelative("m_Arguments");

        rect.y += ElementPadding;
        rect.height = EditorGUIUtility.singleLineHeight;

        var mode = (PersistentListenerMode)modeProp.intValue;
        bool hasArg = mode == PersistentListenerMode.Object || mode == PersistentListenerMode.Int ||
                      mode == PersistentListenerMode.Float || mode == PersistentListenerMode.String ||
                      mode == PersistentListenerMode.Bool;

        float usable = rect.width - ColumnGap * 2f;
        float stateW = usable * StateWidthFraction;
        float objectW = usable * ObjectWidthFraction;
        float rest = usable - stateW - objectW;
        float funcW = hasArg ? rest * 0.6f : rest;
        float argW = hasArg ? rest - funcW - ColumnGap : 0f;
        if (hasArg) funcW = rest - argW - ColumnGap;

        var stateRect = new Rect(rect.x, rect.y, stateW, rect.height);
        var objectRect = new Rect(stateRect.xMax + ColumnGap, rect.y, objectW, rect.height);
        var funcRect = new Rect(objectRect.xMax + ColumnGap, rect.y, funcW, rect.height);
        var argRect = new Rect(funcRect.xMax + ColumnGap, rect.y, argW, rect.height);

        int oldIndent = EditorGUI.indentLevel;
        EditorGUI.indentLevel = 0;

        // 1. Runtime mode (Off / Editor And Runtime / Runtime Only)
        EditorGUI.PropertyField(stateRect, stateProp, GUIContent.none);

        // 2. Object
        Object target = targetProp.objectReferenceValue;
        Object shown = target is Component comp ? comp.gameObject : target;

        EditorGUI.BeginChangeCheck();
        Object picked = EditorGUI.ObjectField(objectRect, GUIContent.none, shown, typeof(Object), true);
        if (EditorGUI.EndChangeCheck())
        {
            if (picked is Component pc) picked = pc.gameObject;
            targetProp.objectReferenceValue = picked;
            targetTypeProp.stringValue = TidyTypeName(picked != null ? picked.GetType() : typeof(Object));
            methodProp.stringValue = "";
            modeProp.intValue = (int)PersistentListenerMode.Void;
            ClearArguments(argsProp);
            target = picked;
        }

        // 3. Function (+ static argument when the function takes one)
        using (new EditorGUI.DisabledScope(target == null))
        {
            string text = GetFunctionLabel(target, methodProp.stringValue);
            if (EditorGUI.DropdownButton(funcRect, new GUIContent(text, text), FocusType.Passive, EditorStyles.popup))
                ShowFunctionMenu(call.Copy(), target);
        }

        if (hasArg)
            DrawArgument(argRect, mode, argsProp);

        EditorGUI.indentLevel = oldIndent;
    }

    private static void DrawArgument(Rect rect, PersistentListenerMode mode, SerializedProperty args)
    {
        switch (mode)
        {
            case PersistentListenerMode.Int:
                EditorGUI.PropertyField(rect, args.FindPropertyRelative("m_IntArgument"), GUIContent.none);
                break;
            case PersistentListenerMode.Float:
                EditorGUI.PropertyField(rect, args.FindPropertyRelative("m_FloatArgument"), GUIContent.none);
                break;
            case PersistentListenerMode.String:
                EditorGUI.PropertyField(rect, args.FindPropertyRelative("m_StringArgument"), GUIContent.none);
                break;
            case PersistentListenerMode.Bool:
                EditorGUI.PropertyField(rect, args.FindPropertyRelative("m_BoolArgument"), GUIContent.none);
                break;
            case PersistentListenerMode.Object:
                var objArg = args.FindPropertyRelative("m_ObjectArgument");
                var typeName = args.FindPropertyRelative("m_ObjectArgumentAssemblyTypeName").stringValue;
                Type objType = string.IsNullOrEmpty(typeName) ? null : Type.GetType(typeName, false);
                if (objType == null || !typeof(Object).IsAssignableFrom(objType)) objType = typeof(Object);

                EditorGUI.BeginChangeCheck();
                var newObj = EditorGUI.ObjectField(rect, GUIContent.none, objArg.objectReferenceValue, objType, true);
                if (EditorGUI.EndChangeCheck())
                    objArg.objectReferenceValue = newObj;
                break;
        }
    }

    private static void ClearArguments(SerializedProperty args)
    {
        args.FindPropertyRelative("m_ObjectArgument").objectReferenceValue = null;
        args.FindPropertyRelative("m_ObjectArgumentAssemblyTypeName").stringValue = typeof(Object).AssemblyQualifiedName;
        args.FindPropertyRelative("m_IntArgument").intValue = 0;
        args.FindPropertyRelative("m_FloatArgument").floatValue = 0f;
        args.FindPropertyRelative("m_StringArgument").stringValue = "";
        args.FindPropertyRelative("m_BoolArgument").boolValue = false;
    }

    private static string GetFunctionLabel(Object target, string method)
    {
        if (target == null || string.IsNullOrEmpty(method))
            return "No Function";
        return target.GetType().Name + "." + PrettyMethodName(method);
    }

    private static string PrettyMethodName(string method)
    {
        return method.StartsWith("set_") ? method.Substring(4) : method;
    }

    private static string TidyTypeName(Type type)
    {
        return Regex.Replace(type.AssemblyQualifiedName ?? type.FullName,
            @", Version=[\d\.]+, Culture=[\w-]+, PublicKeyToken=\w+", "");
    }

    #endregion

    #region Function menu

    private static bool IsStaticArgType(Type t)
    {
        return t == typeof(bool) || t == typeof(int) || t == typeof(float) || t == typeof(string) ||
               typeof(Object).IsAssignableFrom(t);
    }

    private static PersistentListenerMode StaticMode(Type t)
    {
        if (t == typeof(bool)) return PersistentListenerMode.Bool;
        if (t == typeof(int)) return PersistentListenerMode.Int;
        if (t == typeof(float)) return PersistentListenerMode.Float;
        if (t == typeof(string)) return PersistentListenerMode.String;
        return PersistentListenerMode.Object;
    }

    private static string TypeAlias(Type t)
    {
        if (t == typeof(bool)) return "bool";
        if (t == typeof(int)) return "int";
        if (t == typeof(float)) return "float";
        if (t == typeof(string)) return "string";
        return t.Name;
    }

    private void ShowFunctionMenu(SerializedProperty call, Object target)
    {
        var menu = new GenericMenu();
        string currentMethod = call.FindPropertyRelative("m_MethodName").stringValue;
        Object currentTarget = call.FindPropertyRelative("m_Target").objectReferenceValue;

        menu.AddItem(new GUIContent("No Function"), string.IsNullOrEmpty(currentMethod),
            () => ApplyFunction(call, currentTarget, "", PersistentListenerMode.Void, null));

        if (target != null)
        {
            var argTypes = GetEventArgTypes();

            var sources = new List<Object>();
            GameObject go = target is Component c ? c.gameObject : target as GameObject;
            if (go != null)
            {
                sources.Add(go);
                foreach (var comp in go.GetComponents<Component>())
                    if (comp != null) sources.Add(comp);
            }
            else
            {
                sources.Add(target);
            }

            var usedPaths = new HashSet<string>();

            foreach (var source in sources)
            {
                string typeName = source.GetType().Name;
                var methods = source.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance);

                foreach (var m in methods)
                {
                    if (m.IsGenericMethod || m.ReturnType != typeof(void)) continue;
                    if (m.IsSpecialName && !m.Name.StartsWith("set_")) continue;

                    var ps = m.GetParameters();
                    if (ps.Any(p => p.ParameterType.IsByRef)) continue;

                    string pretty = PrettyMethodName(m.Name);
                    var src = source;
                    var method = m;

                    // Dynamic: parameters exactly match the event's arguments.
                    if (argTypes.Length > 0 && ps.Length == argTypes.Length &&
                        ps.Select(p => p.ParameterType).SequenceEqual(argTypes))
                    {
                        string path = $"{typeName}/{pretty} ({string.Join(", ", argTypes.Select(TypeAlias))})";
                        AddMenuEntry(menu, usedPaths, path, src, method, PersistentListenerMode.EventDefined, null,
                            currentTarget, currentMethod, call);
                    }

                    // Static: no parameters, or a single bool/int/float/string/Object parameter.
                    string prefix = argTypes.Length > 0 ? "Static Parameters/" : "";
                    if (ps.Length == 0)
                    {
                        AddMenuEntry(menu, usedPaths, $"{prefix}{typeName}/{pretty} ()", src, method,
                            PersistentListenerMode.Void, null, currentTarget, currentMethod, call);
                    }
                    else if (ps.Length == 1 && IsStaticArgType(ps[0].ParameterType))
                    {
                        var pType = ps[0].ParameterType;
                        AddMenuEntry(menu, usedPaths, $"{prefix}{typeName}/{pretty} ({TypeAlias(pType)})", src, method,
                            StaticMode(pType), pType, currentTarget, currentMethod, call);
                    }
                }
            }
        }

        menu.ShowAsContext();
    }

    private void AddMenuEntry(GenericMenu menu, HashSet<string> used, string path, Object source, MethodInfo method,
        PersistentListenerMode mode, Type paramType, Object currentTarget, string currentMethod, SerializedProperty call)
    {
        if (!used.Add(path)) return;

        bool on = currentTarget == source && currentMethod == method.Name &&
                  (PersistentListenerMode)call.FindPropertyRelative("m_Mode").intValue == mode;

        menu.AddItem(new GUIContent(path), on, () => ApplyFunction(call, source, method.Name, mode, paramType));
    }

    private static void ApplyFunction(SerializedProperty call, Object source, string method,
        PersistentListenerMode mode, Type paramType)
    {
        var so = call.serializedObject;
        so.Update();

        call.FindPropertyRelative("m_Target").objectReferenceValue = source;
        call.FindPropertyRelative("m_TargetAssemblyTypeName").stringValue =
            TidyTypeName(source != null ? source.GetType() : typeof(Object));
        call.FindPropertyRelative("m_MethodName").stringValue = method;
        call.FindPropertyRelative("m_Mode").intValue = (int)mode;

        var args = call.FindPropertyRelative("m_Arguments");
        args.FindPropertyRelative("m_ObjectArgument").objectReferenceValue = null;
        args.FindPropertyRelative("m_ObjectArgumentAssemblyTypeName").stringValue =
            paramType != null && typeof(Object).IsAssignableFrom(paramType)
                ? TidyTypeName(paramType)
                : typeof(Object).AssemblyQualifiedName;

        so.ApplyModifiedProperties();
    }

    #endregion

    #region PropertyDrawer overrides

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        EnsureInitialized(property);

        if (!property.isExpanded)
            return EditorGUIUtility.singleLineHeight + BottomSpacing;

        // First call makes sure the built-in list exists, then we customise it.
        var inner = GetInner(property);
        inner.GetPropertyHeight(property, label);
        ConfigureList(inner, property, label);

        return inner.GetPropertyHeight(property, label) + BottomSpacing;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EnsureInitialized(property);

        if (!property.isExpanded)
        {
            var barRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);

            if (Event.current.type == EventType.Repaint)
                HeaderStyle.Draw(barRect, false, false, false, false);

            var contentRect = new Rect(barRect.x + ListPadding, barRect.y, barRect.width - ListPadding * 2f, barRect.height);
            DrawHeaderContent(contentRect, property, label);
            return;
        }

        var inner = GetInner(property);
        ConfigureList(inner, property, label);

        // Leave the bottom spacing empty; the list only draws in the rest.
        position.height -= BottomSpacing;
        inner.OnGUI(position, property, label);
    }

    #endregion
}
#endif
