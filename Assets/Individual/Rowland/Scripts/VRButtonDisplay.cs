using TMPro;
using UnityEngine;

namespace Rowland
{
    /// <summary>
    /// Put this on a World Space Canvas (or any object) next to a VRButton.
    /// Shows: what the button upgrades, current -> new value, and the cost.
    /// </summary>
    public class VRButtonDisplay : MonoBehaviour
    {
        [SerializeField] private VRButton button;
        [SerializeField] private TMP_Text label;

        [Header("Colors")]
        [SerializeField] private Color affordableColor = Color.green;
        [SerializeField] private Color unaffordableColor = Color.red;

        [Header("Optional")]
        [SerializeField] private bool faceCamera = false;

        // Cached values so we only rebuild the string when something changes (avoids GC every frame)
        private double lastCurrent = double.NaN;
        private int lastCost = -1;
        private int lastPoints = -1;
        private int lastPresses = -1;

        private void Reset()
        {
            button = GetComponentInParent<VRButton>();
            label = GetComponentInChildren<TMP_Text>();
        }

        private void Update()
        {
            if (PlayerStats.Instance == null || button == null || label == null) return;

            double current = GetCurrent();
            int points = PlayerStats.Instance.getPoints();

            if (current != lastCurrent || button.Cost != lastCost ||
                points != lastPoints || button.Presses != lastPresses)
            {
                lastCurrent = current;
                lastCost = button.Cost;
                lastPoints = points;
                lastPresses = button.Presses;
                Refresh(current, points);
            }
        }

        private void LateUpdate()
        {
            if (!faceCamera || Camera.main == null) return;
            // Turn the menu toward the player's head
            Vector3 dir = transform.position - Camera.main.transform.position;
            dir.y = 0;
            if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(dir);
        }

        private void Refresh(double current, int points)
        {
            if (button.IsMaxed)
            {
                label.text = $"{GetTitle()}\n<color=#FFD700>MAXED</color>";
                return;
            }

            bool canAfford = points >= button.Cost;
            Color c = canAfford ? affordableColor : unaffordableColor;
            string costHex = ColorUtility.ToHtmlStringRGB(c);

            string body;
            switch (button.buttonType)
            {
                case VRButton.type.Spell:
                    body = "Unlock spell";
                    break;
                case VRButton.type.Point:
                    body = $"{points} -> {points + (int)button.Value}";
                    break;
                case VRButton.type.Reset:
                case VRButton.type.None:
                    body = "";
                    break;
                default:
                    body = $"{Format(current)} -> {Format(current + button.Value)}  ({Signed(button.Value)})";
                    break;
            }

            string uses = button.MaxPresses == -1 ? "" : $"\n{button.Presses}/{button.MaxPresses} bought";

            label.text = $"{GetTitle()}\n{body}\n<color=#{costHex}>Cost: {button.Cost}</color>{uses}";
        }

        private string GetTitle()
        {
            switch (button.buttonType)
            {
                case VRButton.type.Health: return "Max Health";
                case VRButton.type.Mana: return "Max Mana";
                case VRButton.type.Regen: return "Mana Regen";
                case VRButton.type.Cool: return "Cooldown Time";
                case VRButton.type.Point: return "Points";
                case VRButton.type.Spell: return button.SpellName;
                case VRButton.type.Reset: return "Reset";
                default: return "";
            }
        }

        private double GetCurrent()
        {
            var s = PlayerStats.Instance;
            switch (button.buttonType)
            {
                case VRButton.type.Health: return s.getMaxHealth();
                case VRButton.type.Mana: return s.getMaxMana();
                case VRButton.type.Regen: return s.getRegen();
                case VRButton.type.Cool: return s.getCooldownTime();
                case VRButton.type.Point: return s.getPoints();
                default: return 0;
            }
        }

        private static string Format(double v) => v.ToString("0.##");
        private static string Signed(float v) => (v >= 0 ? "+" : "") + v.ToString("0.##");
    }
}