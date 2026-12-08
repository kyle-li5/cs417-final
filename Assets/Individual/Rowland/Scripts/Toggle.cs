using UnityEngine;

namespace Rowland
{
    public class Toggle : MonoBehaviour
    {
        public void ToggleActive(GameObject target)
        {
            if (target != null)
            {
                target.SetActive(!target.activeSelf);
            }
        }
    }
}
