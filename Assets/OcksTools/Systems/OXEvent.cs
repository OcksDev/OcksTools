using System;
using System.Collections.Generic;

public static class GlobalEvent
{
    private static Dictionary<string, OXEvent> Nerds = new Dictionary<string, OXEvent>();
    public static void Append(string even, string name, Action method)
    {
        if (!Nerds.ContainsKey(even)) Nerds.Add(even, new OXEvent());
        Nerds[even].Append(name, method);
    }
    public static void Append(string even, Action method)
    {
        if (!Nerds.ContainsKey(even)) Nerds.Add(even, new OXEvent());
        Nerds[even].Append(method);
    }

    public static void Remove(string even, string name)
    {
        if (!Nerds.ContainsKey(even)) return;
        Nerds[even].Remove(name);
    }
    public static void Invoke(string even)
    {
        if (Nerds.ContainsKey(even)) Nerds[even].Invoke();
    }
    public static bool Contains(string name)
    {
        return Nerds.ContainsKey(name);
    }
}

/// <summary>Non-generic markers so the inspector drawers can target every OXEvent / layered OXEvent.</summary>
[Serializable]
public abstract class OXEventMarker { }

[Serializable]
public abstract class OXEventLayeredMarker { }

[Serializable]
public abstract class _OXEventBase<T, T2> : OXEventMarker, UnityEngine.ISerializationCallbackReceiver
{
    // Key under which the inspector-assigned listeners are stored in StoredMethods.
    public const string InspectorKey = "__inspector";

    // Concrete events override this to put their inspector listeners into StoredMethods.
    protected virtual void RegisterInspector() { }
    public void RegisterInspectorListeners() => RegisterInspector();
    void UnityEngine.ISerializationCallbackReceiver.OnBeforeSerialize() { }
    void UnityEngine.ISerializationCallbackReceiver.OnAfterDeserialize() => RegisterInspector();

    public Dictionary<string, T2> StoredMethods = new Dictionary<string, T2>();
    protected List<string> killme = new List<string>();
    public void Append(string name, T2 method) => StoredMethods.AddOrUpdate(name, method);
    public void Append(T2 method)
    {
        var dd = Tags.GenerateID();
        StoredMethods.AddOrUpdate(dd, method);
    }
    [UnityEngine.HideInCallstack]
    public void Append(string name, T method) => Append(name, Convert(method));
    [UnityEngine.HideInCallstack]
    public void Append(T method) => Append(Convert(method));
    public void Remove(string name) => StoredMethods.Remove(name);

    public bool Contains(string name) => StoredMethods.ContainsKey(name);
    public void Clear() => StoredMethods.Clear();
    public abstract T2 Convert(T input);
    public _OXEventBase<T, T2> CopyFrom(_OXEventBase<T, T2> nerd)
    {
        StoredMethods = new(nerd.StoredMethods);
        return this;
    }
}

[Serializable]
public class OXEvent : _OXEventBase<Action, Func<bool>>
{
    [UnityEngine.SerializeField] private UnityEngine.Events.UnityEvent inspectorEvent = new UnityEngine.Events.UnityEvent();
    protected override void RegisterInspector() =>
        StoredMethods[InspectorKey] = () => { inspectorEvent.Invoke(); return false; };

    public void Invoke()
    {
        killme.Clear();
        foreach (var w in StoredMethods)
        {
            if (w.Value != null) w.Value();
            else killme.Add(w.Key);
        }
        foreach (var kill in killme)
        {
            StoredMethods.Remove(kill);
        }
    }
    public override Func<bool> Convert(Action input) => () => { input(); return false; };
    public bool InvokeWithHitCheck(bool CanEarlyExit = false)
    {
        killme.Clear();
        bool hit = false;
        foreach (var w in StoredMethods)
        {
            if (w.Value != null) hit |= w.Value();
            else killme.Add(w.Key);
            if (CanEarlyExit && hit) return true;
        }
        foreach (var kill in killme)
            StoredMethods.Remove(kill);
        return hit;
    }
}
[Serializable]
public class OXEvent<T> : _OXEventBase<Action<T>, Func<T, bool>>
{
    [UnityEngine.SerializeField] private UnityEngine.Events.UnityEvent<T> inspectorEvent = new UnityEngine.Events.UnityEvent<T>();
    protected override void RegisterInspector() =>
        StoredMethods[InspectorKey] = a => { inspectorEvent.Invoke(a); return false; };

    public static bool SuccessfulHit = false;
    public void Invoke(T t)
    {
        killme.Clear();
        foreach (var w in StoredMethods)
        {
            if (w.Value != null) w.Value(t);
            else killme.Add(w.Key);
        }
        foreach (var kill in killme)
        {
            StoredMethods.Remove(kill);
        }
    }
    public override Func<T, bool> Convert(Action<T> input) => (x) => { input(x); return false; };
    public bool InvokeWithHitCheck(T t, bool CanEarlyExit = false)
    {
        killme.Clear();
        bool hit = false;
        foreach (var w in StoredMethods)
        {
            if (w.Value != null) hit |= w.Value(t);
            else killme.Add(w.Key);
            if (CanEarlyExit && hit) return true;
        }
        foreach (var kill in killme)
            StoredMethods.Remove(kill);
        return hit;
    }
}
[Serializable]
public class OXEvent<T, T2> : _OXEventBase<Action<T, T2>, Func<T, T2, bool>>
{
    [UnityEngine.SerializeField] private UnityEngine.Events.UnityEvent<T, T2> inspectorEvent = new UnityEngine.Events.UnityEvent<T, T2>();
    protected override void RegisterInspector() =>
        StoredMethods[InspectorKey] = (a, b) => { inspectorEvent.Invoke(a, b); return false; };

    public static bool SuccessfulHit = false;
    public void Invoke(T t, T2 t2)
    {
        killme.Clear();
        foreach (var w in StoredMethods)
        {
            if (w.Value != null) w.Value(t, t2);
            else killme.Add(w.Key);
        }
        foreach (var kill in killme)
        {
            StoredMethods.Remove(kill);
        }
    }
    public override Func<T, T2, bool> Convert(Action<T, T2> input) => (x, y) => { input(x, y); return false; };
    public bool InvokeWithHitCheck(T t, T2 t2, bool CanEarlyExit = false)
    {
        killme.Clear();
        bool hit = false;
        foreach (var w in StoredMethods)
        {
            if (w.Value != null) hit |= w.Value(t, t2);
            else killme.Add(w.Key);
            if (CanEarlyExit && hit) return true;
        }
        foreach (var kill in killme)
            StoredMethods.Remove(kill);
        return hit;
    }
}
[Serializable]
public class OXEvent<T, T2, T3> : _OXEventBase<Action<T, T2, T3>, Func<T, T2, T3, bool>>
{
    [UnityEngine.SerializeField] private UnityEngine.Events.UnityEvent<T, T2, T3> inspectorEvent = new UnityEngine.Events.UnityEvent<T, T2, T3>();
    protected override void RegisterInspector() =>
        StoredMethods[InspectorKey] = (a, b, c) => { inspectorEvent.Invoke(a, b, c); return false; };

    public static bool SuccessfulHit = false;
    public void Invoke(T t, T2 t2, T3 t3)
    {
        killme.Clear();
        foreach (var w in StoredMethods)
        {
            if (w.Value != null) w.Value(t, t2, t3);
            else killme.Add(w.Key);
        }
        foreach (var kill in killme)
        {
            StoredMethods.Remove(kill);
        }
    }
    public override Func<T, T2, T3, bool> Convert(Action<T, T2, T3> input) => (x, y, z) => { input(x, y, z); return false; };
    public bool InvokeWithHitCheck(T t, T2 t2, T3 t3, bool CanEarlyExit = false)
    {
        killme.Clear();
        bool hit = false;
        foreach (var w in StoredMethods)
        {
            if (w.Value != null) hit |= w.Value(t, t2, t3);
            else killme.Add(w.Key);
            if (CanEarlyExit && hit) return true;
        }
        foreach (var kill in killme)
            StoredMethods.Remove(kill);
        return hit;
    }
}
[Serializable]
public class OXEvent<T, T2, T3, T4> : _OXEventBase<Action<T, T2, T3, T4>, Func<T, T2, T3, T4, bool>>
{
    [UnityEngine.SerializeField] private UnityEngine.Events.UnityEvent<T, T2, T3, T4> inspectorEvent = new UnityEngine.Events.UnityEvent<T, T2, T3, T4>();
    protected override void RegisterInspector() =>
        StoredMethods[InspectorKey] = (a, b, c, d) => { inspectorEvent.Invoke(a, b, c, d); return false; };

    public static bool SuccessfulHit = false;
    public void Invoke(T t, T2 t2, T3 t3, T4 t4)
    {
        killme.Clear();
        foreach (var w in StoredMethods)
        {
            if (w.Value != null) w.Value(t, t2, t3, t4);
            else killme.Add(w.Key);
        }
        foreach (var kill in killme)
        {
            StoredMethods.Remove(kill);
        }
    }
    public override Func<T, T2, T3, T4, bool> Convert(Action<T, T2, T3, T4> input) => (x, y, z, w) => { input(x, y, z, w); return false; };

    public bool InvokeWithHitCheck(T t, T2 t2, T3 t3, T4 t4, bool CanEarlyExit = false)
    {
        killme.Clear();
        bool hit = false;
        foreach (var w in StoredMethods)
        {
            if (w.Value != null) hit |= w.Value(t, t2, t3, t4);
            else killme.Add(w.Key);
            if (CanEarlyExit && hit) return true;
        }
        foreach (var kill in killme)
            StoredMethods.Remove(kill);
        return hit;
    }
}
public class OXEvent<T, T2, T3, T4, T5> : _OXEventBase<Action<T, T2, T3, T4, T5>, Func<T, T2, T3, T4, T5, bool>>
{
    public static bool SuccessfulHit = false;
    public void Invoke(T t, T2 t2, T3 t3, T4 t4, T5 t5)
    {
        killme.Clear();
        foreach (var w in StoredMethods)
        {
            if (w.Value != null) w.Value(t, t2, t3, t4, t5);
            else killme.Add(w.Key);
        }
        foreach (var kill in killme)
        {
            StoredMethods.Remove(kill);
        }
    }
    public override Func<T, T2, T3, T4, T5, bool> Convert(Action<T, T2, T3, T4, T5> input) => (x, y, z, w, v) => { input(x, y, z, w, v); return true; };
    public bool InvokeWithHitCheck(T t, T2 t2, T3 t3, T4 t4, T5 t5, bool CanEarlyExit = false)
    {
        killme.Clear();
        bool hit = false;
        foreach (var w in StoredMethods)
        {
            if (w.Value != null) hit |= w.Value(t, t2, t3, t4, t5);
            else killme.Add(w.Key);
            if (CanEarlyExit && hit) return true;
        }
        foreach (var kill in killme)
            StoredMethods.Remove(kill);
        return hit;
    }
}



public class AddToEvent : Attribute
{
    public string dingle;
    public AddToEvent(string a)
    {
        dingle = a;
    }
}

[Serializable]
public class _OXEventLayeredBase<T, T2, T3> : OXEventLayeredMarker, UnityEngine.ISerializationCallbackReceiver
    where T : _OXEventBase<T2, T3>, new()
{
    [NonSerialized] public List<MRef<int, T>> StoredEvents = new List<MRef<int, T>>();

    // ---- Inspector support: layers (with their listeners) assigned in the inspector ----
    [Serializable]
    public class InspectorLayer
    {
        public int layer;
        public T events = new T();
    }

    [UnityEngine.SerializeField] private List<InspectorLayer> inspectorLayers = new List<InspectorLayer>();

    void UnityEngine.ISerializationCallbackReceiver.OnBeforeSerialize() { }
    void UnityEngine.ISerializationCallbackReceiver.OnAfterDeserialize()
    {
        // Remove previously registered inspector listeners (code-added ones are untouched)...
        var stale = new List<string>();
        foreach (var e in StoredEvents)
        {
            stale.Clear();
            foreach (var k in e.b.StoredMethods.Keys)
                if (k.StartsWith(_OXEventBase<T2, T3>.InspectorKey)) stale.Add(k);
            foreach (var k in stale) e.b.StoredMethods.Remove(k);
        }

        // ...then add the inspector ones into the matching layer's dictionary.
        for (int i = 0; i < inspectorLayers.Count; i++)
        {
            var il = inspectorLayers[i];
            if (il == null || il.events == null) continue;
            il.events.RegisterInspectorListeners();
            if (il.events.StoredMethods.TryGetValue(_OXEventBase<T2, T3>.InspectorKey, out var method))
                GetOrCreateLayer(il.layer).StoredMethods[_OXEventBase<T2, T3>.InspectorKey + "_L" + i] = method;
        }
    }

    // Finds the event bucket for a given layer, creating and inserting it
    // in sorted order if it doesn't exist yet.
    private T GetOrCreateLayer(int layer)
    {
        for (int i = 0; i < StoredEvents.Count; i++)
        {
            var w = StoredEvents[i];
            if (w.a == layer) return w.b;
            if (w.a > layer)
            {
                var x = new T();
                StoredEvents.Insert(i, new MRef<int, T>(layer, x));
                return x;
            }
        }
        var x2 = new T();
        StoredEvents.Add(new MRef<int, T>(layer, x2));
        return x2;
    }

    // --- Raw type (T3) overloads ---
    public void Append(int layer, string name, T3 method) => GetOrCreateLayer(layer).Append(name, method);
    public void Append(int layer, T3 method) => Append(layer, Tags.GenerateID(), method);
    public void Append(string name, T3 method) => Append(0, name, method);
    public void Append(T3 method) => Append(0, method);

    // --- Friendly type (T2) overloads, converted via the event's Convert() ---
    public void Append(int layer, string name, T2 method)
    {
        var ev = GetOrCreateLayer(layer);
        ev.Append(name, ev.Convert(method));
    }
    public void Append(int layer, T2 method) => Append(layer, Tags.GenerateID(), method);
    public void Append(string name, T2 method) => Append(0, name, method);
    public void Append(T2 method) => Append(0, method);

    public void Clear() => StoredEvents.Clear();
    public _OXEventLayeredBase<T, T2, T3> CopyFrom(_OXEventLayeredBase<T, T2, T3> nerd)
    {
        StoredEvents.Clear();
        foreach (var a in nerd.StoredEvents)
        {
            var q = new MRef<int, T>(a.a, (T)(new T().CopyFrom(a.b)));
        }
        return this;
    }
}

[Serializable]
public class OXEventLayered : _OXEventLayeredBase<OXEvent, Action, Func<bool>>
{
    public void Invoke()
    {
        foreach (var aa in StoredEvents)
        {
            aa.b.Invoke();
        }
    }
}

[Serializable]
public class OXEventLayered<T> : _OXEventLayeredBase<OXEvent<T>, Action<T>, Func<T, bool>>
{
    public void Invoke(T t)
    {
        foreach (var aa in StoredEvents)
        {
            aa.b.Invoke(t);
        }
    }
}

[Serializable]
public class OXEventLayered<T, T2> : _OXEventLayeredBase<OXEvent<T, T2>, Action<T, T2>, Func<T, T2, bool>>
{
    public void Invoke(T t, T2 t2)
    {
        foreach (var aa in StoredEvents)
        {
            aa.b.Invoke(t, t2);
        }
    }
}

[Serializable]
public class OXEventLayered<T, T2, T3> : _OXEventLayeredBase<OXEvent<T, T2, T3>, Action<T, T2, T3>, Func<T, T2, T3, bool>>
{
    public void Invoke(T t, T2 t2, T3 t3)
    {
        foreach (var aa in StoredEvents)
        {
            aa.b.Invoke(t, t2, t3);
        }
    }
}

[Serializable]
public class OXEventLayered<T, T2, T3, T4> : _OXEventLayeredBase<OXEvent<T, T2, T3, T4>, Action<T, T2, T3, T4>, Func<T, T2, T3, T4, bool>>
{
    public void Invoke(T t, T2 t2, T3 t3, T4 t4)
    {
        foreach (var aa in StoredEvents)
        {
            aa.b.Invoke(t, t2, t3, t4);
        }
    }
}

public class OXEventLayered<T, T2, T3, T4, T5> : _OXEventLayeredBase<OXEvent<T, T2, T3, T4, T5>, Action<T, T2, T3, T4, T5>, Func<T, T2, T3, T4, T5, bool>>
{
    public void Invoke(T t, T2 t2, T3 t3, T4 t4, T5 t5)
    {
        foreach (var aa in StoredEvents)
        {
            aa.b.Invoke(t, t2, t3, t4, t5);
        }
    }
}
