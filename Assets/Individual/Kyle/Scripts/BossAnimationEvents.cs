using UnityEngine;

namespace Kyle {
    public class BossAnimationEvents : MonoBehaviour
    {
        private BossController boss;

        private void Awake() => boss = GetComponentInParent<BossController>();

        public void OnGrabRock() => boss?.OnGrabRock();
        public void OnReleaseRock() => boss?.OnReleaseRock();
        public void OnCastOrbs() => boss?.OnCastOrbs();
        public void OnJumpSlamImpact() => boss?.OnJumpSlamImpact();
    }
}