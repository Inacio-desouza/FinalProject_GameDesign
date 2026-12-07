using System.Collections;
using UnityEngine;

// Doors open, the bike rides out of the building, turns onto the street, then the run starts.
public class IntroSequence : MonoBehaviour
{
    public BikeController bike;
    public Transform leftDoorHinge;
    public Transform rightDoorHinge;
    public Transform doorPoint;        // empty in the doorway, blue arrow pointing at the street

    public float doorOpenAngle = 100f;
    public float doorOpenTime = 0.6f;
    public float rideOutDistance = 1.5f; // how far past the door before turning
    public float rideSpeed = 4f;
    public float turnTime = 0.9f;
    public float turnForward = 2f;       // how far up the road the turn ends

    bool played;
    float rideY;

    void Start()
    {
        // park the bike just inside the doors, facing out
        rideY = bike.transform.position.y;
        Vector3 inside = doorPoint.position - Flat(doorPoint.forward) * 1.2f;
        inside.y = rideY;
        bike.transform.position = inside;
        bike.transform.rotation = Quaternion.LookRotation(Flat(doorPoint.forward));
    }

    public void Play()
    {
        if (played) return;
        played = true;
        bike.introPlaying = true;
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        // doors swing open
        Quaternion leftStart = leftDoorHinge.localRotation;
        Quaternion rightStart = rightDoorHinge.localRotation;
        for (float t = 0f; t < doorOpenTime; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / doorOpenTime);
            leftDoorHinge.localRotation = leftStart * Quaternion.Euler(0, -doorOpenAngle * k, 0);
            rightDoorHinge.localRotation = rightStart * Quaternion.Euler(0, doorOpenAngle * k, 0);
            yield return null;
        }

        // ride straight out through the doorway
        Vector3 exit = doorPoint.position + Flat(doorPoint.forward) * rideOutDistance;
        exit.y = rideY;
        while (Vector3.Distance(bike.transform.position, exit) > 0.05f)
        {
            bike.transform.position = Vector3.MoveTowards(bike.transform.position, exit, rideSpeed * Time.deltaTime);
            yield return null;
        }

        // curve onto the street 
        Vector3 from = bike.transform.position;
        float laneX = bike.lanes[bike.lane];
        Vector3 corner = new Vector3(laneX, rideY, from.z);
        Vector3 to = new Vector3(laneX, rideY, from.z + turnForward);

        for (float t = 0f; t < turnTime; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / turnTime);

            // smooth curve from the doorway
            Vector3 a = Vector3.Lerp(from, corner, k);
            Vector3 b = Vector3.Lerp(corner, to, k);
            Vector3 pos = Vector3.Lerp(a, b, k);


            Vector3 dir = Flat(b - a);
            if (dir.sqrMagnitude > 0.0001f) bike.transform.rotation = Quaternion.LookRotation(dir);

            bike.transform.position = pos;
            yield return null;
        }


        bike.transform.position = to;
        bike.transform.rotation = Quaternion.identity;
        bike.introPlaying = false;
        bike.StartRun();
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v.normalized;
    }
}