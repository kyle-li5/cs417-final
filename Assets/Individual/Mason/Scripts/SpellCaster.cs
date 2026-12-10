using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Rowland;

namespace Mason
{
    [Serializable]
    public class SpellDefinition
    {
        public string spellName;
        public GameObject prefab;
        public List<Vector3> points = new List<Vector3>();
    }

    // Owns spell configuration, dictionary unlocks, and orb instantiation.
    public class SpellCaster : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform controller;
        [SerializeField] private Transform spawnPoint;

        [Header("Spells")]
        [SerializeField] private List<SpellDefinition> spells = new List<SpellDefinition>();

        [Header("Keyboard Testing")]
        [SerializeField] private bool registerTestSpells = true;

        public IReadOnlyList<SpellDefinition> Spells => spells;

        private void Start()
        {
            if (registerTestSpells) RegisterTestSpells();
        }

        public void Cast(string name)
        {
            SpawnSpell(name);
        }

        private void SpawnSpell(string name)
        {
            if (SpellDictionary.Instance == null)
            {
                Debug.LogWarning("SpellDictionary not present in scene.");
                return;
            }
            if (!SpellDictionary.Instance.isUnlocked(name))
            {
                Debug.Log($"{name} is locked.");
                return;
            }
            
            SpellDefinition definition = spells.Find(s => s.spellName == name);
            if (definition == null || definition.prefab == null)
            {
                Debug.LogWarning($"Missing prefab for {name}.");
                return;
            }
            Transform at = spawnPoint != null ? spawnPoint : controller;
            if (at == null) return;
            if (PlayerStats.Instance.getMana() < 10) {
                Debug.LogWarning($"Not enough mana");
                return;
            }
            PlayerStats.Instance.changeMana(-10);
            GameObject spawned = Instantiate(definition.prefab, at.position, at.rotation);
            if (controller != null)
                spawned.SendMessage("AttachToHand", controller, SendMessageOptions.DontRequireReceiver);
            Debug.Log($"Spawned {name}");
        }

        private void RegisterTestSpells()
        {
            SpellDictionary dictionary = SpellDictionary.Instance;
            if (dictionary == null)
            {
                Debug.LogWarning("No SpellDictionary for test registration.");
                return;
            }

            // Temporary workaround until Rowland exposes a registration API.
            FieldInfo field = typeof(SpellDictionary).GetField("spells",
                BindingFlags.NonPublic | BindingFlags.Instance);
            var registered = field?.GetValue(dictionary)
                as Dictionary<string, (bool unlocked, bool persistant)>;
            if (registered == null)
            {
                Debug.LogWarning("SpellDictionary internals changed; test registration skipped.");
                return;
            }
            foreach (SpellDefinition spell in spells)
                if (spell != null && !string.IsNullOrWhiteSpace(spell.spellName))
                    registered[spell.spellName] = (true, false);
        }

        [ContextMenu("Populate Example Spells")]
        private void PopulateExampleSpells()
        {
            if (spells == null) spells = new List<SpellDefinition>();
            if (spells.Count > 0)
            {
                Debug.LogWarning("Spell list is not empty; examples not added.");
                return;
            }
            spells.Add(new SpellDefinition { spellName = "Fireball", points = new List<Vector3>
            {
                new Vector3(0,0,0), new Vector3(0,1,0), new Vector3(1,1,0)
            }});
            spells.Add(new SpellDefinition { spellName = "Teleport", points = new List<Vector3>
            {
                new Vector3(0,0,0), new Vector3(1,0,0), new Vector3(1,-1,0)
            }});
            spells.Add(new SpellDefinition { spellName = "Shockwave", points = new List<Vector3>
            {
                new Vector3(0,0,0), new Vector3(0,1,0), new Vector3(1,0,0)
            }});
            Debug.Log("Example spells added; assign their prefabs in the Inspector.");
        }
    }
}
