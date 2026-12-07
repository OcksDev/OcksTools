using System.Collections.Generic;
using UnityEngine;

public class ControllerNavManager : SingleInstance<ControllerNavManager>
{
    public List<ControllerNav> CurrentNavs;
    public ControllerNav CurrentNav;
    public enum NavDirection
    {
        Up,
        Down,
        Left,
        Right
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
        float distance = float.MaxValue;
        Vector2 dir = direction switch
        {
            NavDirection.Up => Vector2.up,
            NavDirection.Down => Vector2.down,
            NavDirection.Left => Vector2.left,
            _ => Vector2.right,
        };

        const float SideWeight = 2f;

        ControllerNav best = null;      // inside the ~45 degree cone of the input
        float bestScore = float.MaxValue;
        ControllerNav fallback = null;  // anywhere in the half-plane, used if the cone is empty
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

        // Prefer something in the cone, then anything in that direction, otherwise stay put
        if (best != null) CurrentNav = best;
        else if (fallback != null) CurrentNav = fallback;
    }

}
