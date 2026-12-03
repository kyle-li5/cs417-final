using UnityEngine;
using UnityEngine.Events;

public class ZT_SpellFeedback : MonoBehaviour
{
    [System.Serializable]
    public class Entry
    {
        public string spellType;
        public UnityEvent reactions;
    }

    [SerializeField] private Entry[] entries;

    void OnEnable()
    {
        var env = ZT_EnvironmentManager.Instance;
        if (env != null) env.SpellCast += OnSpell;
    }

    void OnDisable()
    {
        var env = ZT_EnvironmentManager.Instance;
        if (env != null) env.SpellCast -= OnSpell;
    }

    void OnSpell(string spellType, Vector3 position)
    {
        foreach (Entry e in entries)
        {
            if (e.spellType == spellType) e.reactions.Invoke();
        }
    }
}
