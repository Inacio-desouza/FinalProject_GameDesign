using UnityEngine;
using UnityEngine.InputSystem;

public class BikeInput : MonoBehaviour
{
    public BikeController bike;
    public IntroSequence intro;
    // mobile
    public float swipeFraction = 0.08f; // swipe distance as a fraction of screen width
    public float holdDelay = 0.15f;     // seconds a still finger counts as a hold

    bool waitForRelease;   // stops the start press from also triggering a skid

    Vector2 touchStart;
    float touchTime;
    bool swiped;

    // reads the finger from the new input system, or the old one (needed for Unity Remote)
    void ReadTouch(out bool tapped, out bool fingerDown, out Vector2 fingerPos)
    {
        tapped = false;
        fingerDown = false;
        fingerPos = Vector2.zero;

        Touchscreen ts = Touchscreen.current;
        if (ts != null && ts.primaryTouch.press.isPressed)
        {
            fingerDown = true;
            tapped = ts.primaryTouch.press.wasPressedThisFrame;
            fingerPos = ts.primaryTouch.position.ReadValue();
            return;
        }

        if (UnityEngine.Input.touchCount > 0)
        {
            UnityEngine.Touch t = UnityEngine.Input.GetTouch(0);
            fingerDown = t.phase != UnityEngine.TouchPhase.Ended && t.phase != UnityEngine.TouchPhase.Canceled;
            tapped = t.phase == UnityEngine.TouchPhase.Began;
            fingerPos = t.position;
        }
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;

        ReadTouch(out bool tapped, out bool fingerDown, out Vector2 fingerPos);
        bool spacePressed = kb != null && kb.spaceKey.wasPressedThisFrame;

        // title screen: space or tap to start
        if (!bike.started)
        {
            if (bike.introPlaying) return; // ignore input during the intro
            if (spacePressed || tapped)
            {
                if (intro) intro.Play();
                else bike.StartRun();
                waitForRelease = true;
            }
            return;
        }

        // after dying, space or tap restarts
        if (bike.dead)
        {
            if (spacePressed || tapped) bike.Restart();
            return;
        }

        // ignore space or the finger until it's let go after starting
        if (waitForRelease)
        {
            if ((kb != null && kb.spaceKey.isPressed) || fingerDown) return;
            waitForRelease = false;
        }

        bool skid = false;

        // keyboard
        if (kb != null)
        {
            if (kb.leftArrowKey.wasPressedThisFrame && !bike.skidding) bike.MoveLane(-1);
            if (kb.rightArrowKey.wasPressedThisFrame && !bike.skidding) bike.MoveLane(1);
            if (kb.upArrowKey.wasPressedThisFrame) bike.Pedal();

            // hold down to skid
            if (kb.downArrowKey.isPressed) skid = true;
        }

        // mobile: swipe left/right for lanes, swipe up to pedal, hold still to skid
        if (tapped)
        {
            touchStart = fingerPos;
            touchTime = 0f;
            swiped = false;
        }

        if (fingerDown)
        {
            touchTime += Time.deltaTime;
            Vector2 moved = fingerPos - touchStart;

            if (!swiped && moved.magnitude > Screen.width * swipeFraction)
            {
                swiped = true;
                if (Mathf.Abs(moved.x) > Mathf.Abs(moved.y))
                {
                    if (!bike.skidding) bike.MoveLane(moved.x > 0 ? 1 : -1);
                }
                else if (moved.y > 0)
                {
                    bike.Pedal();
                }
            }

            // finger held still = skid
            if (!swiped && touchTime > holdDelay) skid = true;
        }

        bike.skidding = skid;
    }
}