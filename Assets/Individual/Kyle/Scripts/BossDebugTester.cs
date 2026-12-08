using UnityEngine;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Kyle
{
    public class BossDebugTester : MonoBehaviour
    {
        [Header("References")]
        public BossController boss;
        [Tooltip("Optional: assign Right Controller Transform to aim with your hand. Falls back to Main Camera.")]
        public Transform aimOrigin;

        [Header("Test Settings")]
        public float testDamage = 50f;
        public float rayDistance = 50f;

        private UnityEngine.XR.InputDevice rightHand;
        private UnityEngine.XR.InputDevice leftHand;

        // Previous-frame button states for rising-edge detection (one cast per press)
        private bool prevRightTrigger;
        private bool prevRightGrip;
        private bool prevRightPrimary;
        private bool prevRightSecondary;
        private bool prevLeftTrigger;
        private bool prevLeftPrimary;

        //private void Update()
        //{
        //    RefreshControllers();

        //    // Read VR button edges
        //    bool rTrigger = WasVRButtonPressed(rightHand, UnityEngine.XR.CommonUsages.triggerButton, ref prevRightTrigger);
        //    bool rGrip = WasVRButtonPressed(rightHand, UnityEngine.XR.CommonUsages.gripButton, ref prevRightGrip);
        //    bool rPrimary = WasVRButtonPressed(rightHand, UnityEngine.XR.CommonUsages.primaryButton, ref prevRightPrimary);
        //    bool rSecondary = WasVRButtonPressed(rightHand, UnityEngine.XR.CommonUsages.secondaryButton, ref prevRightSecondary);
        //    bool lTrigger = WasVRButtonPressed(leftHand, UnityEngine.XR.CommonUsages.triggerButton, ref prevLeftTrigger);
        //    bool lPrimary = WasVRButtonPressed(leftHand, UnityEngine.XR.CommonUsages.primaryButton, ref prevLeftPrimary);

        //    // Fire dummy spells (Keyboard OR Right Controller)
        //    if (WasKeyPressed(KeyCode.Alpha1) || rTrigger) FireDummySpell(ElementType.Fire, testDamage);
        //    if (WasKeyPressed(KeyCode.Alpha2) || rGrip) FireDummySpell(ElementType.Ice, testDamage);
        //    if (WasKeyPressed(KeyCode.Alpha3) || rPrimary) FireDummySpell(ElementType.Lightning, testDamage);
        //    if (WasKeyPressed(KeyCode.Alpha4) || rSecondary) FireDummySpell(ElementType.Earth, testDamage * 2f);

        //    // Toggle Affordance-tracking Flag (G OR Left Trigger)
        //    if ((WasKeyPressed(KeyCode.G) || lTrigger) && boss != null)
        //    {
        //        boss.SetPlayerDrawingSpell(!boss.playerIsDrawingSpell);
        //        Debug.Log($"Player Drawing Spell: {boss.playerIsDrawingSpell}");
        //    }

        //    // Quick-jump to Phase 2 (P OR Left X Button)
        //    if ((WasKeyPressed(KeyCode.P) || lPrimary) && boss != null)
        //    {
        //        boss.TakeSpellDamage(boss.maxHealth * 0.5f, ElementType.Earth, boss.transform.position + Vector3.up * 1.5f);
        //        Debug.Log("Triggered Phase 2 damage threshold.");
        //    }
        //}

        private void FireDummySpell(ElementType element, float damage)
        {
            Ray ray;
            if (aimOrigin != null)
                ray = new Ray(aimOrigin.position, aimOrigin.forward);
            else if (Camera.main != null)
                ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            else
                ray = new Ray(transform.position, transform.forward);

            // Hit projectiles or boss along aim ray
            if (Physics.Raycast(ray, out RaycastHit hit, rayDistance, ~0, QueryTriggerInteraction.Collide))
            {
                ISpellTarget target = hit.collider.GetComponentInParent<ISpellTarget>();
                if (target != null)
                {
                    target.TakeSpellDamage(damage, element, hit.point);
                    Debug.Log($"Hit {hit.collider.name} with {element} for {damage}");
                    return;
                }
            }

            // Fallback: hit boss directly so you can test reactions without aiming
            if (boss != null)
            {
                boss.TakeSpellDamage(damage, element, boss.transform.position + Vector3.up * 1.5f);
                Debug.Log($"Direct {element} hit on Boss for {damage}");
            }
        }

        private void RefreshControllers()
        {
            if (!rightHand.isValid)
                rightHand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

            if (!leftHand.isValid)
                leftHand = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        }

        private bool WasVRButtonPressed(UnityEngine.XR.InputDevice device, InputFeatureUsage<bool> button, ref bool prevState)
        {
            bool current = device.isValid && device.TryGetFeatureValue(button, out bool pressed) && pressed;
            bool justPressed = current && !prevState;
            prevState = current;
            return justPressed;
        }

        private bool WasKeyPressed(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current == null) return false;
            return key switch
            {
                KeyCode.Alpha1 => Keyboard.current.digit1Key.wasPressedThisFrame,
                KeyCode.Alpha2 => Keyboard.current.digit2Key.wasPressedThisFrame,
                KeyCode.Alpha3 => Keyboard.current.digit3Key.wasPressedThisFrame,
                KeyCode.Alpha4 => Keyboard.current.digit4Key.wasPressedThisFrame,
                KeyCode.G => Keyboard.current.gKey.wasPressedThisFrame,
                KeyCode.P => Keyboard.current.pKey.wasPressedThisFrame,
                _ => false
            };
#else
        return Input.GetKeyDown(key);
#endif
        }
    }
}