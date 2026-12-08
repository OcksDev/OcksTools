using UnityEngine;
using UnityEngine.Events;

public class OXSelectable : MonoBehaviour
{
    public bool IsSelected;
    public UnityEvent OnSelect;
    public UnityEvent OnDeselect;
    public OXEvent OXSelect;
    public OXEventLayered OXSelect2;

    private void Start()
    {
        OXSelect.Invoke();
    }

    public void Select()
    {
        if (IsSelected) return;
        IsSelected = true;
        OnSelect?.Invoke();
    }
    public void Deselect()
    {
        if (!IsSelected) return;
        IsSelected = false;
        OnDeselect?.Invoke();
    }

    public void Test1()
    {
        "Test1".DLog();
    }
    public void Test2()
    {
        "Test2".DLog();
    }
}
