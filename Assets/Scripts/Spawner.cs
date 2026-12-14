using System.Collections.Generic;
using UnityEngine;

public class Spawner : MonoBehaviour
{
    public BikeController bike;
    public GameObject dashPrefab;
    public GameObject obstaclePrefab;      // fallback car if Car Models is empty
    public GameObject buildingPrefab;      // fallback cube if Building Models is empty
    public GameObject intersectionPrefab;
    public GameObject roadSignPrefab;      // optional
    public GameObject[] pedestrianPrefabs; // one per character, picked at random
    public GameObject pigeonPrefab;

    // models from the city pack, raw models or prefabs both work
    public GameObject[] buildingModels;
    public GameObject[] carModels;
    public float buildingFacing = 0f;   // add 90 or 180 if buildings face the wrong way
    public float carFacing = 0f;        // add 90 or 180 if cars face the wrong way

    public float spawnZ = 40f;
    public float dashGap = 3f;          // gaps between lines
    public float buildingGap = 7f;      // building space

    // cars
    public float minDistance = 5f;      // smallest gap between cars
    public float maxDistance = 20f;     // biggest gap between cars
    public float movingCarChance = 0.4f;    // cars driving your way
    public float oncomingCarChance = 0.25f; // cars driving toward you, the rest are parked
    public float minCarSpeed = 2f;
    public float maxCarSpeed = 5f;      // keep below the road speed of 7

    // intersections
    public float intersectionChance = 0.15f; // chance a building spot becomes an intersection
    public float turningCarChance = 0.7f;    // chance a car pulls out of it
    public int minBlocksBetween = 4;         // building spots that must pass before another intersection

    // signs
    public float signChance = 0.3f;     // chance of a sign next to each block
    public float signX = 3.4f;          // how far from the center of the road

    // people
    public float pedestrianX = 4f;       // the sidewalks
    public float minPedestrianGap = 12f; // closest two people can be
    public float maxPedestrianGap = 35f; // farthest apart

    // pigeons
    public float pigeonChance = 0.3f;       // chance of a flock next to each block, once allowed
    public int minFlock = 1;
    public int maxFlock = 3;
    public float pigeonAreaX = 4.5f;        // flocks land anywhere from sidewalk to sidewalk
    public int maxPigeons = 8;              // never more than this many alive at once
    public int minBlocksBetweenFlocks = 5;  // blocks that must pass before another flock

    public float buildingInnerX = 5.2f; // where buildings start, just past the sidewalk
    public Transform homeBuilding;

    float obstacleGap;                  // gap until the next car, re-rolled every spawn
    float pedestrianGap;                // gap until the next person, re-rolled every spawn
    int blocksSinceIntersection = 4;    // counts up every building spot
    int blocksSinceFlock = 5;           // counts up every building spot

    // how far the road has moved since the last spawn of each thing
    float dashDistance;
    float obstacleDistance;
    float buildingDistance;
    float pedestrianDistance;

    void Start()
    {
        obstacleGap = Random.Range(minDistance, maxDistance);
        pedestrianGap = Random.Range(minPedestrianGap, maxPedestrianGap);

        // fill the road so the title screen has a city behind it
        for (float z = -10f; z < spawnZ; z += dashGap) SpawnDashes(z);
        for (float z = -10f; z < spawnZ; z += buildingGap) SpawnBuildings(z);
        for (float z = -5f; z < spawnZ; z += Random.Range(minPedestrianGap, maxPedestrianGap)) SpawnPedestrian(z);
    }

    void Update()
    {
        if (bike.dead || !bike.started) return;

        float moved = bike.scrollSpeed * Time.deltaTime;
        dashDistance += moved;
        obstacleDistance += moved;
        buildingDistance += moved;
        pedestrianDistance += moved;

        if (dashDistance >= dashGap)
        {
            dashDistance -= dashGap;
            SpawnDashes(spawnZ);
        }

        if (obstacleDistance >= obstacleGap)
        {
            obstacleDistance = 0f;
            SpawnObstacle();
            obstacleGap = Random.Range(minDistance, maxDistance); // new random gap for the next car
        }

        if (pedestrianDistance >= pedestrianGap)
        {
            pedestrianDistance = 0f;
            SpawnPedestrian(spawnZ);
            pedestrianGap = Random.Range(minPedestrianGap, maxPedestrianGap);
        }

        if (buildingDistance >= buildingGap)
        {
            buildingDistance -= buildingGap;
            blocksSinceIntersection++;

            // only allow an intersection if enough blocks have passed since the last one
            bool allowed = blocksSinceIntersection >= minBlocksBetween;

            if (allowed && Random.value < intersectionChance)
            {
                SpawnIntersection(spawnZ);
                blocksSinceIntersection = 0; // start counting again
            }
            else
            {
                SpawnBuildings(spawnZ);
            }
        }
    }

    // helpers for raw models 

    // the box around everything the model draws, in world space
    Bounds GetBounds(GameObject o)
    {
        Renderer[] rs = o.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(o.transform.position, Vector3.one);
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // spawns a car model centered on pos, wheels on the ground, with a fitted hitbox
    GameObject SpawnCarModel(GameObject model, Vector3 pos, Quaternion rot)
    {
        // build it unrotated at the origin first, so measuring is easy
        GameObject car = ObjectPool.Get(model, Vector3.zero, Quaternion.identity);
        Bounds b = GetBounds(car);

        if (!car.GetComponent<Scroller>()) car.AddComponent<Scroller>();
        car.tag = "Obstacle";
        if (!car.GetComponent<Collider>())
        {
            BoxCollider box = car.AddComponent<BoxCollider>();
            box.isTrigger = true;
            Vector3 s = car.transform.lossyScale;
            box.center = car.transform.InverseTransformPoint(b.center);
            box.size = new Vector3(b.size.x / s.x, b.size.y / s.y, b.size.z / s.z);
        }


        // move it so its center sits on pos and its bottom sits on the ground
        Vector3 offset = new Vector3(-b.center.x, -b.min.y, -b.center.z);
        car.transform.rotation = rot;
        car.transform.position = pos + rot * offset;
        return car;
    }

    GameObject RandomCar(Vector3 pos, Quaternion rot)
    {
        if (carModels != null && carModels.Length > 0)
        {
            GameObject model = carModels[Random.Range(0, carModels.Length)];
            return SpawnCarModel(model, pos, rot * Quaternion.Euler(0, carFacing, 0));
        }
        return ObjectPool.Get(obstaclePrefab, pos, rot); // fallback taxi
    }

    // road 

    void SpawnDashes(float z)
    {
        ObjectPool.Get(dashPrefab, new Vector3(-1f, 0.01f, z), Quaternion.identity);
        ObjectPool.Get(dashPrefab, new Vector3(1f, 0.01f, z), Quaternion.identity);
    }

    // measures this car, then tries the lanes in random order
    // returns a lane that keeps the road winnable, or -1 if there isn't one
    int PickSafeLane(GameObject car, float z, float carSpeed)
    {
        float halfLength = TrafficPlanner.HalfLengthOf(car);

        // hide the new car so the planner doesn't count it as already on the road
        car.SetActive(false);
        List<TrafficPlanner.Car> cars = TrafficPlanner.CurrentCars(bike);
        car.SetActive(true);

        float gap = z - bike.transform.position.z;
        int n = bike.lanes.Length;
        int start = Random.Range(0, n);

        for (int i = 0; i < n; i++)
        {
            int lane = (start + i) % n;


            cars.Add(new TrafficPlanner.Car { lane = lane, gap = gap, speed = carSpeed, halfLength = halfLength });
            bool ok = TrafficPlanner.HasPath(bike, cars);
            cars.RemoveAt(cars.Count - 1);

            if (ok) return lane;
        }
        return -1;
    }


    void SpawnObstacle()
    {
        // decide how this car moves first
        float carSpeed = 0f;   // parked
        bool oncoming = false;
        float roll = Random.value;
        if (roll < oncomingCarChance)
        {
            carSpeed = -Random.Range(minCarSpeed, maxCarSpeed);
            oncoming = true;
        }
        else if (roll < oncomingCarChance + movingCarChance)
        {
            carSpeed = Random.Range(minCarSpeed, maxCarSpeed);
        }

        // make the car in the middle
        Quaternion facing = oncoming ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;
        GameObject car = RandomCar(new Vector3(0f, 0f, spawnZ), facing);

        int lane = PickSafeLane(car, spawnZ, carSpeed);
        if (lane < 0)
        {
            ObjectPool.Release(car);
            return;
        }

        car.transform.position += Vector3.right * bike.lanes[lane];
        car.GetComponent<Scroller>().ownSpeed = carSpeed;
    }

    void SpawnIntersection(float z)
    {
        // cross street laid over the road and sidewalks
        ObjectPool.Get(intersectionPrefab, new Vector3(0f, 0.1f, z), Quaternion.identity);

        if (Random.value < turningCarChance) SpawnTurningCar(z);
    }

    void SpawnTurningCar(float z)
    {
        // decide speed and direction first
        float speed = Random.Range(minCarSpeed, maxCarSpeed);
        float roadSpeed = Random.value < 0.5f ? speed : -speed;

        // start off to the left or right side, facing the road
        int side = Random.value < 0.5f ? -1 : 1;
        Quaternion facingRoad = Quaternion.Euler(0, side == -1 ? 90 : -90, 0);
        GameObject car = RandomCar(new Vector3(side * 12f, 0f, z), facingRoad);

        // find a lane that keeps the road winnable for this size of car
        int lane = PickSafeLane(car, z, roadSpeed);
        if (lane < 0)
        {
            ObjectPool.Release(car); // nowhere safe, no car this time
            return;
        }

        TurningCar turning = car.AddComponent<TurningCar>();
        turning.targetX = bike.lanes[lane];
        turning.roadSpeed = roadSpeed;
    }

    // sidewalks

    void SpawnPedestrian(float z)
    {
        if (pedestrianPrefabs == null || pedestrianPrefabs.Length == 0) return;

        // random character, random side; the Pedestrian script picks the walking direction
        GameObject prefab = pedestrianPrefabs[Random.Range(0, pedestrianPrefabs.Length)];
        int side = Random.value < 0.5f ? -1 : 1;
        ObjectPool.Get(prefab, new Vector3(side * pedestrianX, 0f, z), Quaternion.identity);
    }

    void SpawnFlock(float z)
    {
        int count = Random.Range(minFlock, maxFlock + 1);
        Vector3 center = new Vector3(Random.Range(-pigeonAreaX, pigeonAreaX), 0f, z + Random.Range(-3f, 3f));

        for (int i = 0; i < count; i++)
        {
            Vector2 offset = Random.insideUnitCircle * 1.2f; // bunched up like a real flock
            Vector3 pos = center + new Vector3(offset.x, 0f, offset.y);
            ObjectPool.Get(pigeonPrefab, pos, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
        }
    }

    //  buildings

    void SpawnBuildings(float z)
    {

        SpawnBuilding(-1, z); // left
        SpawnBuilding(1, z);  // right

        // sometimes a sign on the sidewalk
        if (roadSignPrefab && Random.value < signChance)
        {
            int side = Random.value < 0.5f ? -1 : 1;
            ObjectPool.Get(roadSignPrefab, new Vector3(side * signX, 0f, z + Random.Range(-2f, 2f)), Quaternion.identity);
        }

        // sometimes a flock of pigeons, spaced out and capped
        blocksSinceFlock++;
        bool roomForMore = FindObjectsByType<Pigeon>(FindObjectsSortMode.None).Length < maxPigeons;
        if (pigeonPrefab && roomForMore && blocksSinceFlock >= minBlocksBetweenFlocks && Random.value < pigeonChance)
        {
            SpawnFlock(z);
            blocksSinceFlock = 0;
        }
    }

    void SpawnBuilding(int side, float z)
    {
        if (side < 0 && homeBuilding && Mathf.Abs(z - homeBuilding.position.z) < buildingGap) return;
        if (buildingModels != null && buildingModels.Length > 0)
        {
            // face the road
            float yaw = (side < 0 ? 90f : -90f) + buildingFacing;
            GameObject model = buildingModels[Random.Range(0, buildingModels.Length)];
            GameObject b = ObjectPool.Get(model, new Vector3(0f, 0f, z), Quaternion.Euler(0, yaw, 0));

            // slide it so its inner edge touches the sidewalk and its bottom sits on the ground
            Bounds bounds = GetBounds(b);
            float innerEdge = side < 0 ? bounds.max.x : bounds.min.x;
            Vector3 shift = new Vector3(side * buildingInnerX - innerEdge, -bounds.min.y, z - bounds.center.z);
            b.transform.position += shift;

            if (!b.GetComponent<Scroller>()) b.AddComponent<Scroller>();
            return;
        }

        // fallback: colored cube
        float width = Random.Range(2.5f, 4f);
        float height = Random.Range(2f, 7f);
        float length = Random.Range(4f, 6.5f);

        float x = side * (buildingInnerX + width / 2f);
        GameObject cube = ObjectPool.Get(buildingPrefab, new Vector3(x, height / 2f, z), Quaternion.identity);
        cube.transform.localScale = new Vector3(width, height, length);
        cube.GetComponent<Renderer>().material.color = Random.ColorHSV(0f, 1f, 0.1f, 0.3f, 0.5f, 0.8f);
    }
}