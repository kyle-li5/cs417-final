using System;
using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

namespace Rowland
{
    public class PlayerStats : MonoBehaviour
    {
        public static PlayerStats Instance { get; private set; }

        [Header("Stats")]
        [SerializeField] private double health = 100;
        [SerializeField] private double mana = 0;
        [SerializeField] private int points = 0;
        private int pointsBanked = 0;
        [SerializeField] private double startMaxHealth = 100;
        private double maxHealth;
        [SerializeField] private double startMaxMana  = 100;
        private double maxMana;
        [SerializeField] private double startManaRegen = 0.5;
        private double manaRegen;
        [SerializeField] private double cooldown = 0;
        [SerializeField] private double startCooldownTime = 1;
        private double cooldownTime;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            maxHealth = startMaxHealth;
            maxMana = startMaxMana;
            manaRegen = startManaRegen;
            cooldownTime = startCooldownTime;
            onSpawn();
        }

        void Update()
        {
            if(mana < maxMana) mana += manaRegen * Time.deltaTime;
            if (cooldown > 0) cooldown -= Time.deltaTime;
        }
        public void onSpawn()
        {
            health = maxHealth;
            mana = maxMana;
            points = 0;
            cooldown = 0;
        }

        void onDeath()
        {
            ZT_EnvironmentManager.Instance.TriggerPlayerDied();
            StartCoroutine(delayDeath());
        }

        IEnumerator delayDeath() {
            yield return new WaitForSeconds(2f);
            pointsBanked = points;
            resetStats();
        }

        public void resetStats()
        {
            SceneManager.LoadScene("DeathRoom");
            maxHealth = startMaxHealth;
            maxMana = startMaxMana;
            manaRegen = startManaRegen;
            cooldownTime = startCooldownTime;
            SpellDictionary.Instance.setAll(false);
            points = pointsBanked;
            health = maxHealth;
            mana = maxMana;
            cooldown = 0;
        }

        public bool isReady() {return !(cooldown > 0);}

        public void resetCooldown() {cooldown = cooldownTime;}

        public void setHealth(float _health)
        {
            health = _health;
            if (health > maxHealth) health = maxHealth;
            if (health < maxHealth*0.25) ZT_EnvironmentManager.Instance.SetPlayerLowHealth(true);
            else ZT_EnvironmentManager.Instance.SetPlayerLowHealth(false);
            if (health <= 0) onDeath();
        }

        public void changeHealth(float _health)
        {
            health += _health;
            if (health > maxHealth) health = maxHealth;
            if (health < maxHealth*0.25) ZT_EnvironmentManager.Instance.SetPlayerLowHealth(true);
            else ZT_EnvironmentManager.Instance.SetPlayerLowHealth(false);
            if (health <= 0) onDeath();
        }

        public void setMaxHealth(float _maxHealth)
        {
            if(_maxHealth > 0) maxHealth = _maxHealth;
        }

        public void changeMaxHealth(float _maxHealth)
        {
            if (maxHealth +_maxHealth > 0) { maxHealth += _maxHealth; }
        }

        public void setMana(float _mana)
        {
            mana = _mana;
            if (mana > maxMana) mana = maxMana;
            if (mana < 0) mana = 0;
        }

        public void changeMana(float _mana)
        {
            mana += _mana;
            if (mana > maxMana) mana = maxMana;
            if (mana < 0) mana = 0;
        }

        public void setMaxMana(float _maxMana)
        {
            if (_maxMana > 0) maxMana = _maxMana;
        }

        public void changeMaxMana(float _maxMana)
        {
            if (maxMana + _maxMana > 0) { maxMana += _maxMana; }
        }

        public void setPoints(int _points) {points = _points;}

        public void changePoints(int _points) {points += _points;}

        public void setRegen(float regen) {manaRegen = regen;}

        public void changeRegen(float regen) {manaRegen += regen;}

        public void setCooldownTime(float _cooldownTime) {cooldownTime = _cooldownTime;}

        public void changeCooldownTime(float _cooldownTime) {cooldownTime += _cooldownTime;}

        public double getHealth() { return health; }

        public double getMana() { return mana; }

        public int getPoints() { return points; }
        public double getMaxHealth() { return maxHealth; }
        public double getMaxMana() { return maxMana; }
        public double getRegen() { return manaRegen; }
        public double getCooldownTime() { return cooldownTime; }
    }
}
