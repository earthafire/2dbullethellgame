using System.Collections.Generic;
using UnityEngine;

public class AbilityTickManager : MonoBehaviour
{
    public static AbilityTickManager Instance { get; private set; }

    private readonly List<AbilityObject> _abilities = new List<AbilityObject>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            return;
        }

        Destroy(this);
    }

    public static void CreateInstanceIfNeeded()
    {
        if (Instance != null)
            return;

        var managerObject = new GameObject("AbilityTickManager");
        Instance = managerObject.AddComponent<AbilityTickManager>();
        DontDestroyOnLoad(managerObject);
    }

    private void Update()
    {
        // Walk backwards: a Tick can despawn its own ability (which unregisters it
        // from this list mid-loop) or spawn a new one (appended at the end).
        for (int i = _abilities.Count - 1; i >= 0; i--)
        {
            if (i >= _abilities.Count)
                continue;

            AbilityObject ability = _abilities[i];
            if (ability == null)
            {
                _abilities.RemoveAt(i);
                continue;
            }
            ability.Tick();
        }
    }

    public void RegisterAbility(AbilityObject ability)
    {
        if (ability == null || _abilities.Contains(ability))
            return;

        _abilities.Add(ability);
    }

    public void UnregisterAbility(AbilityObject ability)
    {
        if (ability == null)
            return;

        _abilities.Remove(ability);
    }
}
