using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rowland
{
    public class SceneChanger : MonoBehaviour
    {
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        [SerializeField] private string sceneName;
        public void changeScene()
        {
            SceneManager.LoadScene(sceneName);
        }

        private void OnTriggerEnter(Collider other)
        {
            changeScene();
            PlayerStats.Instance.onSpawn();
        }
    }
}
