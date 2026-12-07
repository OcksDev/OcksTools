using NaughtyAttributes;
using System.Collections.Generic;
using UnityEngine;

public class ControllerNav : MonoBehaviour
{
    public bool Automatic = true;
    [HideIf("Automatic")]
    public CompileableDictionary<ControllerNavManager.NavDirection, ControllerNav> NavLinks;
    public List<ControllerNav> NoAutoFrom;
    private void Start()
    {
        if (Automatic) return;
        try
        {
            NavLinks.Compile();

        }
        catch
        {
            Debug.LogError($"ControllerNav {gameObject.name} can't have two or more links in the same direction");
        }
    }
    private void OnEnable()
    {
        ControllerNavManager.Instance.CurrentNavs.Add(this);
    }
    private void OnDisable()
    {
        ControllerNavManager.Instance.CurrentNavs.Remove(this);
    }
}
