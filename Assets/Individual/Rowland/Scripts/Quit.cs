using UnityEngine;

namespace Rowland
{
    public class Quit : MonoBehaviour
    {
        public void QuitGame()
        {
            Debug.Log("Quitting game...");

            #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
            #else
                Application.Quit();
            #endif
        }
    }
}
