using System.Collections.Generic;
using UnityEngine;

public class ObjectPoolManager : MonoBehaviour
{
    static readonly Dictionary<string, PooledObjectInfo> ObjectPools = new();
    static Transform _poolsRoot;

    public static GameObject SpawnObject(GameObject spawnObj, Vector3 spawnPosition, Quaternion spawnRotation)
    {
        PooledObjectInfo pool = GetOrCreatePool(spawnObj.name);

        GameObject spawnableObj = TakeInactive(pool);
        if (spawnableObj != null)
        {
            spawnableObj.transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            spawnableObj.SetActive(true);
        }
        else
        {
            // Parented under a container shared by every instance of this prefab type
            // (see GetOrCreatePool) purely for Hierarchy organization - active and
            // pooled instances of the same type stay grouped together instead of
            // scattered loose at the scene root.
            spawnableObj = Instantiate(spawnObj, spawnPosition, spawnRotation, pool.parent);
            MarkAsPooled(spawnableObj, pool);
        }

        return spawnableObj;
    }
    public static GameObject SpawnObject(GameObject spawnObj, Transform parentTransform)
    {
        PooledObjectInfo pool = GetOrCreatePool(spawnObj.name);

        GameObject spawnableObj = TakeInactive(pool);
        if (spawnableObj != null)
        {
            spawnableObj.SetActive(true);
        }
        else
        {
            spawnableObj = Instantiate(spawnObj, parentTransform);
            MarkAsPooled(spawnableObj, pool);
        }

        return spawnableObj;
    }

    /// <summary>
    /// Returns an object to its pool. Logs a warning if the object did not come
    /// from the pool (use TryReturnObjectToPool to fall back to Destroy instead).
    /// </summary>
    public static void ReturnObjectToPool(GameObject obj)
    {
        if (!TryReturnObjectToPool(obj))
        {
            Debug.LogWarning("Trying to release an object that has not been pooled: " + obj.name);
        }
    }

    /// <summary>
    /// Returns an object to its pool if it was spawned by this manager.
    /// Safe to call more than once on the same object (later calls are ignored).
    /// </summary>
    /// <returns>false if the object was not spawned through the pool.</returns>
    public static bool TryReturnObjectToPool(GameObject obj)
    {
        if (obj == null || !obj.TryGetComponent(out PooledObject marker) || marker.pool == null)
        {
            return false;
        }

        if (marker.isInPool)
        {
            return true;
        }

        marker.isInPool = true;
        obj.SetActive(false);

        PooledObjectInfo pool = marker.pool;
        if (pool.parent != null && obj.transform.parent != pool.parent)
        {
            // Objects can be reparented while active (e.g. enemy projectiles start
            // as a child of the boss's fire point); bring them back so they aren't
            // disabled or destroyed along with their old parent.
            obj.transform.SetParent(pool.parent, true);
        }
        pool.inactiveObjects.Add(obj);
        return true;
    }

    static GameObject TakeInactive(PooledObjectInfo pool)
    {
        while (pool.inactiveObjects.Count > 0)
        {
            int lastIndex = pool.inactiveObjects.Count - 1;
            GameObject obj = pool.inactiveObjects[lastIndex];
            pool.inactiveObjects.RemoveAt(lastIndex);

            if (obj == null)
            {
                continue; // destroyed by something else while pooled
            }

            if (obj.TryGetComponent(out PooledObject marker))
            {
                marker.isInPool = false;
            }
            return obj;
        }
        return null;
    }

    static void MarkAsPooled(GameObject obj, PooledObjectInfo pool)
    {
        if (!obj.TryGetComponent(out PooledObject marker))
        {
            marker = obj.AddComponent<PooledObject>();
        }
        marker.pool = pool;
        marker.isInPool = false;
    }

    static PooledObjectInfo GetOrCreatePool(string lookupString)
    {
        if (_poolsRoot == null)
        {
            // The root lives in the scene, so it is gone after a scene reload
            // (e.g. restarting a run). Every pooled object went with it, so drop
            // the stale pools rather than hand out destroyed objects.
            ObjectPools.Clear();
            _poolsRoot = new GameObject("Object Pools").transform;
        }

        if (!ObjectPools.TryGetValue(lookupString, out PooledObjectInfo pool))
        {
            var poolParent = new GameObject(lookupString).transform;
            poolParent.SetParent(_poolsRoot);

            pool = new PooledObjectInfo { lookupString = lookupString, parent = poolParent };
            ObjectPools[lookupString] = pool;
        }
        return pool;
    }
}
public class PooledObjectInfo
{
    public string lookupString;
    public Transform parent;
    public List<GameObject> inactiveObjects = new List<GameObject>();
}
