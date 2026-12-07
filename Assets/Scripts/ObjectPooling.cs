using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Reuses objects instead of creating and destroying them.
// Get() hands back a parked copy if there is one, Release() turns it off and parks it.
public static class ObjectPool
{
    static Dictionary<GameObject, Queue<GameObject>> pools = new Dictionary<GameObject, Queue<GameObject>>();
    static Dictionary<GameObject, GameObject> sourceOf = new Dictionary<GameObject, GameObject>();

    // empty the pool whenever a scene loads, like on restart
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Setup()
    {
        pools.Clear();
        sourceOf.Clear();
        SceneManager.sceneLoaded += (scene, mode) =>
        {
            pools.Clear();
            sourceOf.Clear();
        };
    }

    public static GameObject Get(GameObject prefab, Vector3 pos, Quaternion rot)
    {
        // reuse a parked one if there is one
        if (pools.TryGetValue(prefab, out Queue<GameObject> queue))
        {
            while (queue.Count > 0)
            {
                GameObject obj = queue.Dequeue();
                if (!obj) continue; // was destroyed some other way, skip it

                obj.transform.SetPositionAndRotation(pos, rot);
                obj.SetActive(true);
                return obj;
            }
        }

        // none parked, make a new one and remember where it came from
        GameObject made = Object.Instantiate(prefab, pos, rot);
        sourceOf[made] = prefab;
        return made;
    }

    public static void Release(GameObject obj)
    {
        if (!obj) return;

        // not from the pool, just destroy it
        if (!sourceOf.TryGetValue(obj, out GameObject prefab))
        {
            Object.Destroy(obj);
            return;
        }

        if (!obj.activeSelf) return; // already parked

        // reset anything that gets changed while it's in use
        TurningCar turning = obj.GetComponent<TurningCar>();
        if (turning) Object.Destroy(turning);
        Scroller scroller = obj.GetComponent<Scroller>();
        if (scroller) scroller.ownSpeed = 0f;

        obj.SetActive(false);

        if (!pools.TryGetValue(prefab, out Queue<GameObject> queue))
        {
            queue = new Queue<GameObject>();
            pools[prefab] = queue;
        }
        queue.Enqueue(obj);
    }
}