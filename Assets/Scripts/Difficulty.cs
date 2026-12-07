using UnityEngine;

// Ramps the game up as you ride: faster road, denser and faster traffic,
// and a tighter traffic planner that still always leaves a way through.
public class Difficulty : MonoBehaviour
{
    public BikeController bike;
    public Spawner spawner;

    public static float Level;           // 0 = start, 1 = hardest

    public float distanceToMax = 2000f;  // meters until max difficulty
    public AnimationCurve curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Road speed, keep the end below the bike's max speed")]
    public float startScroll = 7f;
    public float endScroll = 12f;

    [Header("Gap between cars")]
    public Vector2 startCarGap = new Vector2(10f, 25f);
    public Vector2 endCarGap = new Vector2(4f, 10f);

    [Header("Car speed")]
    public float startMaxCarSpeed = 4f;
    public float endMaxCarSpeed = 8f;
    public float startMovingChance = 0.3f;
    public float endMovingChance = 0.5f;

    [Header("Intersections")]
    public float startIntersectionChance = 0.1f;
    public float endIntersectionChance = 0.25f;
    public float startTurningChance = 0.5f;
    public float endTurningChance = 0.9f;

    [Header("Traffic planner room, bigger = more forgiving")]
    public float startMargin = 1.5f;
    public float endMargin = 0.2f;

    void Awake()
    {
        // start at the easiest settings, before the spawner fills the road
        Apply(0f);
    }

    void Update()
    {
        if (!bike.started || bike.dead) return;

        float progress = Mathf.Clamp01(bike.distance / distanceToMax);
        Apply(curve.Evaluate(progress));
    }

    void Apply(float level)
    {
        Level = level;

        bike.baseScrollSpeed = Mathf.Lerp(startScroll, endScroll, level);

        spawner.minDistance = Mathf.Lerp(startCarGap.x, endCarGap.x, level);
        spawner.maxDistance = Mathf.Lerp(startCarGap.y, endCarGap.y, level);
        spawner.maxCarSpeed = Mathf.Lerp(startMaxCarSpeed, endMaxCarSpeed, level);
        spawner.movingCarChance = Mathf.Lerp(startMovingChance, endMovingChance, level);
        spawner.intersectionChance = Mathf.Lerp(startIntersectionChance, endIntersectionChance, level);
        spawner.turningCarChance = Mathf.Lerp(startTurningChance, endTurningChance, level);

        TrafficPlanner.margin = Mathf.Lerp(startMargin, endMargin, level);
    }
}