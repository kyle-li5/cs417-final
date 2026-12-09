using UnityEngine;
using Rowland;

namespace Kyle {
    public class KillPlane : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
            {
                if (other.CompareTag("Player"))
                {
                    PlayerStats.Instance.setHealth(0);
                }
            }
    }
}