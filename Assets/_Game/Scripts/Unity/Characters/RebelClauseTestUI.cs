using UnityEngine;
using UnityEngine.UI;

namespace RPGWaifuPluzze.Unity
{
    public class RebelClauseTestUI : MonoBehaviour
    {
        private const string TriggerIdle = "PlayIdle";
        private const string TriggerAttack1 = "PlayAttack1";
        private const string TriggerSkill1 = "PlaySkill1";
        private const string TriggerDead = "PlayDead";

        [SerializeField] private Animator targetAnimator;
        [SerializeField] private Button idleButton;
        [SerializeField] private Button attack1Button;
        [SerializeField] private Button skill1Button;
        [SerializeField] private Button deadButton;

        private void Awake()
        {
            if (idleButton != null)
            {
                idleButton.onClick.AddListener(PlayIdle);
            }

            if (attack1Button != null)
            {
                attack1Button.onClick.AddListener(PlayAttack1);
            }

            if (skill1Button != null)
            {
                skill1Button.onClick.AddListener(PlaySkill1);
            }

            if (deadButton != null)
            {
                deadButton.onClick.AddListener(PlayDead);
            }
        }

        private void OnDestroy()
        {
            if (idleButton != null)
            {
                idleButton.onClick.RemoveListener(PlayIdle);
            }

            if (attack1Button != null)
            {
                attack1Button.onClick.RemoveListener(PlayAttack1);
            }

            if (skill1Button != null)
            {
                skill1Button.onClick.RemoveListener(PlaySkill1);
            }

            if (deadButton != null)
            {
                deadButton.onClick.RemoveListener(PlayDead);
            }
        }

        public void PlayIdle() => Trigger(TriggerIdle);
        public void PlayAttack1() => Trigger(TriggerAttack1);
        public void PlaySkill1() => Trigger(TriggerSkill1);
        public void PlayDead() => Trigger(TriggerDead);

        private void Trigger(string triggerName)
        {
            if (targetAnimator == null)
            {
                Debug.LogError($"[RebelClauseTestUI] targetAnimator is not assigned when triggering '{triggerName}'.", this);
                return;
            }

            targetAnimator.SetTrigger(triggerName);
        }
    }
}
