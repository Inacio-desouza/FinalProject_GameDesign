using System.Collections.Generic;
using UnityEngine;

// Checks if the bike can still dodge everything on the road.
// Grid of lanes x future time steps, filled in with dynamic programming.
// Uses each vehicle's real length, so buses and small cars are handled correctly.
public static class TrafficPlanner
{
    public struct Car
    {
        public int lane;
        public float gap;        // how far ahead of the bike, center to center, in z
        public float speed;      // the car's ownSpeed
        public float halfLength; // half the car's length along the road
    }

    public static float timeStep = 0.1f;  // about how long a lane switch takes
    public static float horizon = 8f;     // how far into the future to check
    public static float margin = 0.4f;    // extra breathing room between bike and car

    // the box around an object: its collider if it has one, otherwise what it draws
    public static Bounds BoundsOf(GameObject o)
    {
        Collider c = o.GetComponent<Collider>();
        if (c && c.enabled && o.activeInHierarchy) return c.bounds;

        Renderer[] rs = o.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(o.transform.position, Vector3.one * 2f);
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // half its length; uses the longer side so sideways turning cars still count right
    public static float HalfLengthOf(GameObject o)
    {
        Bounds b = BoundsOf(o);
        return Mathf.Max(b.extents.x, b.extents.z);
    }

    static float BikeHalfLength(BikeController bike)
    {
        Collider c = bike.GetComponent<Collider>();
        return c ? c.bounds.extents.z : 0.8f;
    }

    // every car currently on the road, as lane, gap, speed and size
    public static List<Car> CurrentCars(BikeController bike)
    {
        List<Car> cars = new List<Car>();
        float bikeZ = bike.transform.position.z;

        foreach (GameObject o in GameObject.FindGameObjectsWithTag("Obstacle"))
        {
            Scroller scroller = o.GetComponent<Scroller>();
            if (!scroller) continue;
            if (o.GetComponent<Pedestrian>()) continue; // people are on the sidewalk

            // turning cars count as being in the lane they're heading for
            TurningCar turning = o.GetComponent<TurningCar>();
            float x = turning ? turning.targetX : o.transform.position.x;
            float speed = turning ? turning.roadSpeed : scroller.ownSpeed;

            int lane = LaneOf(bike, x);
            if (lane < 0) continue; // not in a lane, not in the way

            Bounds b = BoundsOf(o);
            cars.Add(new Car
            {
                lane = lane,
                gap = b.center.z - bikeZ,
                speed = speed,
                halfLength = Mathf.Max(b.extents.x, b.extents.z)
            });
        }
        return cars;
    }

    // true if there's at least one way to dodge everything for the next few seconds
    public static bool HasPath(BikeController bike, List<Car> cars)
    {
        int lanes = bike.lanes.Length;
        int steps = Mathf.CeilToInt(horizon / timeStep);
        float bikeHalf = BikeHalfLength(bike);

        bool[] reachable = new bool[lanes];
        reachable[bike.lane] = true;

        for (int step = 1; step <= steps; step++)
        {
            float t = step * timeStep;
            bool[] next = new bool[lanes];
            bool any = false;

            for (int l = 0; l < lanes; l++)
            {
                // could the bike get here from the last step: same lane or one over
                bool canArrive = reachable[l]
                    || (l > 0 && reachable[l - 1])
                    || (l < lanes - 1 && reachable[l + 1]);

                if (canArrive && !Blocked(l, t, cars, bike.speed, bikeHalf))
                {
                    next[l] = true;
                    any = true;
                }
            }

            if (!any) return false; // every lane is blocked at this moment
            reachable = next;
        }
        return true;
    }

    // is a car overlapping the bike in this lane at time t, using both of their real sizes
    static bool Blocked(int lane, float t, List<Car> cars, float bikeSpeed, float bikeHalf)
    {
        foreach (Car c in cars)
        {
            if (c.lane != lane) continue;
            float gapLater = c.gap + (c.speed - bikeSpeed) * t;
            if (Mathf.Abs(gapLater) < c.halfLength + bikeHalf + margin) return true;
        }
        return false;
    }

    static int LaneOf(BikeController bike, float x)
    {
        for (int i = 0; i < bike.lanes.Length; i++)
            if (Mathf.Abs(x - bike.lanes[i]) < 0.6f) return i;
        return -1;
    }
}