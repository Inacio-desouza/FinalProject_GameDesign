using UnityEngine;

// Sits on the ground, flies away when something gets close or randomly on its own.
// The flock nearby takes off with it.
public class Pigeon : MonoBehaviour
{
    public GameObject groundedPose;
    public GameObject flyingPose;

    public float flapTime = 0.08f;       // seconds per wing frame
    public float flySpeed = 6f;          // how fast it flies sideways
    public float climbSpeed = 3f;        // how fast it rises
    public float flyTime = 3f;           // goes back to the pool after flying this long
    public Vector2 randomFlyWait = new Vector2(5f, 25f); // sometimes leaves on its own
    public Vector2 lookAroundWait = new Vector2(1f, 3f); // turns around now and then while on the ground
    public float flockRadius = 2.5f;     // pigeons this close take off together

    BikeController bike;
    bool flying;
    Vector3 velocity;
    float flapTimer;
    bool wingsUp;
    float flyTimer;
    float randomFlyTimer;
    float lookTimer;
    float targetYaw;
    float startleDelay;
    Vector3 startleDir;

    // runs every time this pigeon is spawned or reused from the pool
    void OnEnable()
    {
        bike = FindFirstObjectByType<BikeController>();

        flying = false;
        velocity = Vector3.zero;
        flapTimer = 0f;
        flyTimer = 0f;
        wingsUp = false;
        startleDelay = -1f;
        randomFlyTimer = Random.Range(randomFlyWait.x, randomFlyWait.y);
        lookTimer = Random.Range(lookAroundWait.x, lookAroundWait.y);
        targetYaw = transform.eulerAngles.y;

        groundedPose.SetActive(true);
        flyingPose.SetActive(false);
    }

    void Update()
    {
        if (!bike || bike.dead || !bike.started) return;
        float dt = Time.deltaTime;

        if (!flying)
        {
            // a nearby pigeon took off, follow it after a tiny delay
            if (startleDelay >= 0f)
            {
                startleDelay -= dt;
                if (startleDelay < 0f) FlyAway(startleDir);
                return;
            }

            // look around now and then
            lookTimer -= dt;
            if (lookTimer <= 0f)
            {
                targetYaw = Random.Range(0f, 360f);
                lookTimer = Random.Range(lookAroundWait.x, lookAroundWait.y);
            }
            Quaternion look = Quaternion.Euler(0, targetYaw, 0);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, 360f * dt);

            // sometimes just leaves on its own
            randomFlyTimer -= dt;
            if (randomFlyTimer <= 0f) FlyAway(Vector3.zero);
            return;
        }

        // flap: swap between the two frames
        flapTimer += dt;
        if (flapTimer >= flapTime)
        {
            flapTimer = 0f;
            wingsUp = !wingsUp;
            groundedPose.SetActive(!wingsUp);
            flyingPose.SetActive(wingsUp);
        }

        // fly off and up, facing where it's going
        transform.position += velocity * dt;
        Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
        if (flat.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), 720f * dt);

        // done flying, back to the pool
        flyTimer += dt;
        if (flyTimer >= flyTime) ObjectPool.Release(gameObject);
    }

    // something is close: a car, a person, or the bike
    void OnTriggerStay(Collider other)
    {
        if (flying || !bike || !bike.started) return;

        bool threat = other.CompareTag("Obstacle") || other.GetComponentInParent<BikeController>();
        if (!threat) return;

        FlyAway(transform.position - other.transform.position); // away from whatever is coming
    }

    // direction = which way to flee, or zero for a random direction
    public void FlyAway(Vector3 direction)
    {
        if (flying) return;
        flying = true;

        direction.y = 0f;
        if (direction.sqrMagnitude < 0.01f)
        {
            Vector2 r = Random.insideUnitCircle.normalized;
            direction = new Vector3(r.x, 0f, r.y);
        }

        // a little random spread so the flock scatters
        direction = Quaternion.Euler(0, Random.Range(-40f, 40f), 0) * direction.normalized;
        velocity = direction * flySpeed + Vector3.up * climbSpeed;

        flyingPose.SetActive(true);
        groundedPose.SetActive(false);
        wingsUp = true;

        // nearby pigeons take off too
        foreach (Collider c in Physics.OverlapSphere(transform.position, flockRadius + 3f))
        {
            Pigeon p = c.GetComponent<Pigeon>();
            if (p && p != this && Vector3.Distance(p.transform.position, transform.position) < flockRadius)
                p.Startle(direction);
        }
    }

    public void Startle(Vector3 direction)
    {
        if (flying || startleDelay >= 0f) return;
        startleDelay = Random.Range(0.05f, 0.3f);
        startleDir = direction;
    }
}