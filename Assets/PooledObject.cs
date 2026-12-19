using UnityEngine;

/// <summary>
/// Added at runtime by ObjectPoolManager to every object it instantiates, so the
/// object can find its pool without relying on its name, and so returning the
/// same object twice can't put it in the pool twice.
/// </summary>
[DisallowMultipleComponent]
public class PooledObject : MonoBehaviour
{
    public PooledObjectInfo pool;
    public bool isInPool;
}
