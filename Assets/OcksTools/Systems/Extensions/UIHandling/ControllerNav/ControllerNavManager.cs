using System.Collections.Generic;
using UnityEngine;
public class ControllerNavManager : SingleInstance<ControllerNavManager>
{
    public float StartInputDelay = 0.3f;
    public float FastInputDelay = 0.05f;
    public float RampInputDelayAmp = 0.08f;
    [HideInInspector]
    public List<ControllerNav> CurrentNavs = new();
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
    public float currentInputDelay;
    public float cur_time = -1;
    private const float InputDeadzone = 0.4f;
    private const float ReleaseLockoutTime = 0.04f;
    private const float FallingEpsilon = 0.002f;
    private const float DirectionChangeAngle = 60f;
    private const float ConeAngle = 130f;
    private const float SideWeight = 1.5f;

    private Vector2 lastInputVector;
    private NavDirection? lastDirection;
    private NavDirection? releaseDirection;
    private float releaseLockout;
    private float prevSqrMagnitude;

    private void Update()
    {
        if (!InputManager.IsControllerLastInput)
        {
            ControllerNav n = null;
            foreach (var c in CurrentNavs)
            {
                if (Hover.IsHovering(c.gameObject))
                {
                    n = c;
                    break;
                }
            }
            if (n != CurrentNav)
            {
                if (CurrentNav != null) CurrentNav.Deselect();
                CurrentNav = n;
                if (CurrentNav != null) CurrentNav.Select();
            }
        }
        var dir_x = InputManager.GetAxis(InputManager.InputAxis.ControllerRightLeft);
        var dir_y = InputManager.GetAxis(InputManager.InputAxis.ControllerUpDown);
        var p = new Vector2(dir_x, dir_y);
        float sqr = p.sqrMagnitude;
        bool falling = sqr < prevSqrMagnitude - FallingEpsilon;
        prevSqrMagnitude = sqr;

        if (releaseLockout > 0)
        {
            releaseLockout -= Time.unscaledDeltaTime;
        }

        if (sqr <= InputDeadzone)
        {
            if (lastDirection.HasValue)
            {
                releaseDirection = lastDirection;
                releaseLockout = ReleaseLockoutTime;
                lastDirection = null;
            }
            cur_time = -1;
            currentInputDelay = StartInputDelay;
            return;
        }

        if (cur_time > 0)
        {
            currentInputDelay = currentInputDelay.Lerp(FastInputDelay, RampInputDelayAmp.TimeStableLerp(Time.unscaledDeltaTime));
            cur_time -= Time.unscaledDeltaTime;
        }

        NavDirection dir;
        if (Mathf.Abs(dir_x) > Mathf.Abs(dir_y))
        {
            dir = dir_x > 0 ? NavDirection.Right : NavDirection.Left;
        }
        else
        {
            dir = dir_y > 0 ? NavDirection.Up : NavDirection.Down;
        }

        if (!lastDirection.HasValue && releaseLockout > 0 && releaseDirection.HasValue && dir == Reverse(releaseDirection.Value))
        {
            return;
        }

        bool changed = lastDirection.HasValue && lastDirection.Value != dir && Vector2.Angle(lastInputVector, p) >= DirectionChangeAngle;
        if (changed && falling)
        {
            return;
        }

        if (cur_time <= 0 || changed)
        {
            cur_time = currentInputDelay;
            lastDirection = dir;
            lastInputVector = p;
            var b = CurrentNav;
            SetNav(dir, p);
            if (CurrentNav != b)
            {
                if (b != null) b.Deselect();
                if (CurrentNav != null) CurrentNav.Select();
            }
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

    public void SetNav(NavDirection direction, Vector2 input)
    {
        if (CurrentNav == null)
        {
            CurrentNav = CurrentNavs[0]; return; // temp
        }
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
        Vector2 dir = input.normalized;

        ControllerNav best = null;
        float bestScore = float.MaxValue;

        foreach (var n in CurrentNavs)
        {
            if (n == CurrentNav) continue;

            Vector3 rel3 = r * (n.transform.position - p);
            Vector2 rel = new Vector2(rel3.x, rel3.y);

            float forward = Vector2.Dot(rel, dir);
            if (forward <= 0.0001f) continue;                            // behind or exactly beside, ignore

            float side = Mathf.Abs(rel.x * dir.y - rel.y * dir.x);       // distance off to the side
            float score = forward + side * SideWeight;
            if (Vector2.Angle(dir, rel) > ConeAngle * 0.5f) continue;

            if (score < bestScore) { bestScore = score; best = n; }
        }

        if (best != null) CurrentNav = best;
    }

}