using TMPro;
using UnityEngine;

namespace Rowland
{
    public class ScoreBoard : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI myText;
        void Update()
        {
            myText.text = "Points:" + PlayerStats.Instance.getPoints();
        }
    }
}
