using System.Collections.Generic;
using UnityEngine;
public class ControllerNavManager : SingleInstance<ControllerNavManager>
{
    public float StartInputDelay = 0.5f;
    public float FastInputDelay = 0.05f;
    public float RampInputDelayAmp = 0.05f;
    [HideInInspector]
    public List<ControllerNav> CurrentNavs;
    public ControllerNav CurrentNav;
    public enum NavDirection
    {
        Up,
        Down,
        Left,
        Right
    }
    private void Start()
    {
        currentInputDelay = StartInputDelay;
    }
    private float currentInputDelay;
    private float cur_time = -1;
    private void Update()
    {
        var dir_x = InputManager.GetAxis(InputManager.InputAxis.ControllerRightLeft);
        var dir_y = InputManager.GetAxis(InputManager.InputAxis.ControllerUpDown);
        var p = new Vector2(dir_x, dir_y);
        if (cur_time > 0)
        {
            currentInputDelay = currentInputDelay.Lerp(FastInputDelay, RampInputDelayAmp.TimeStableLerp(Time.unscaledDeltaTime));
            cur_time -= Time.unscaledDeltaTime;
        }
        if (p.sqrMagnitude > 0.1f && cur_time <= 0)
        {
            cur_time = currentInputDelay / p.magnitude;
            var b = CurrentNav;
            if (Mathf.Abs(dir_x) > Mathf.Abs(dir_y))
            {
                SetNav(dir_x > 0 ? NavDirection.Right : NavDirection.Left);
            }
            else
            {
                SetNav(dir_y > 0 ? NavDirection.Up : NavDirection.Down);
            }
            if (CurrentNav != b)
            {
                if (b != null) b.Deselect();
                if (CurrentNav != null) CurrentNav.Select();
            }
        }
        else if (p.sqrMagnitude <= 0.1f)
        {
            cur_time = -1;
            currentInputDelay = StartInputDelay;
        }
    }


    public NavDirection Reverse(NavDirection d)
    {
        switch (d)
        {
            case NavDirection.Up:
                return NavDirection.Down;
            case NavDirection.Down:
                return NavDirection.Up;
            case NavDirection.Left:
                return NavDirection.Right;
            default:
                return NavDirection.Left;
        }
    }

    public void SetNav(NavDirection direction)
    {
        if (CurrentNav != null && !CurrentNav.Automatic && CurrentNav.NavLinks.ContainsKey(direction))
        {
            CurrentNav = CurrentNav.NavLinks[direction];
            return;
        }
        if (CurrentNavs.Count == 0) { CurrentNav = null; return; }
        if (CurrentNavs.Count == 1) { CurrentNav = CurrentNavs[0]; return; }
        var rd = Reverse(direction);
        foreach (var n in CurrentNavs)
        {
            if (n.Automatic) continue;
            if (n.NavLinks.ContainsKey(rd) && n.NavLinks[rd] == CurrentNav)
            {
                CurrentNav = n;
                return;
            }
        }
        var p = CurrentNav.transform.position;
        var r = Quaternion.Inverse(CurrentNav.transform.rotation);
        Vector2 dir = direction switch
        {
            NavDirection.Up => Vector2.up,
            NavDirection.Down => Vector2.down,
            NavDirection.Left => Vector2.left,
            _ => Vector2.right,
        };

        const float SideWeight = 2f;

        ControllerNav best = null;
        float bestScore = float.MaxValue;
        ControllerNav fallback = null;
        float fallbackScore = float.MaxValue;

        foreach (var n in CurrentNavs)
        {
            if (n == CurrentNav) continue;

            Vector3 rel3 = r * (n.transform.position - p);
            Vector2 rel = new Vector2(rel3.x, rel3.y);

            float forward = Vector2.Dot(rel, dir);
            if (forward <= 0.0001f) continue;                            // behind or exactly beside, ignore

            float side = Mathf.Abs(rel.x * dir.y - rel.y * dir.x);       // distance off to the side
            float score = forward + side * SideWeight;

            if (side <= forward)                                         // within the cone
            {
                if (score < bestScore) { bestScore = score; best = n; }
            }
            else if (score < fallbackScore)
            {
                fallbackScore = score;
                fallback = n;
            }
        }

        if (best != null) CurrentNav = best;
        else if (fallback != null) CurrentNav = fallback;
    }

}
