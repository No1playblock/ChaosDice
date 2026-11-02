using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice
{
    [RequireComponent(typeof(Image))]
    internal sealed class BaseHpLossTrail : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float holdSeconds = 0.25f;
        [SerializeField, Min(0.01f)] private float followSeconds = 0.35f;

        private Image trailImage;
        private int previousHp = -1;
        private int previousMaxHp = -1;
        private float startFill;
        private float targetFill;
        private float holdRemaining;
        private float followElapsed;
        private bool following;

        private void Awake()
        {
            trailImage = GetComponent<Image>();
        }

        internal void SetHealth(int hp, int maxHp)
        {
            if (trailImage == null)
            {
                trailImage = GetComponent<Image>();
            }

            var safeMaxHp = Mathf.Max(1, maxHp);
            var safeHp = Mathf.Clamp(hp, 0, safeMaxHp);
            var ratio = (float)safeHp / safeMaxHp;
            var reset = previousHp < 0 || previousMaxHp != safeMaxHp
                || safeHp >= previousHp || safeHp == 0 || SaveManager.LoadReducedMotion();

            previousHp = safeHp;
            previousMaxHp = safeMaxHp;
            targetFill = ratio;

            if (reset || followSeconds <= 0f)
            {
                trailImage.fillAmount = ratio;
                following = false;
                return;
            }

            startFill = Mathf.Max(trailImage.fillAmount, ratio);
            holdRemaining = holdSeconds;
            followElapsed = 0f;
            following = startFill > ratio;
        }

        private void Update()
        {
            if (!following)
            {
                return;
            }

            if (SaveManager.LoadReducedMotion())
            {
                trailImage.fillAmount = targetFill;
                following = false;
                return;
            }

            var deltaTime = Time.unscaledDeltaTime;
            if (holdRemaining > 0f)
            {
                holdRemaining -= deltaTime;
                if (holdRemaining > 0f)
                {
                    return;
                }

                deltaTime = -holdRemaining;
            }

            followElapsed += deltaTime;
            var progress = Mathf.Clamp01(followElapsed / followSeconds);
            trailImage.fillAmount = Mathf.Lerp(startFill, targetFill, Mathf.SmoothStep(0f, 1f, progress));
            if (progress >= 1f)
            {
                trailImage.fillAmount = targetFill;
                following = false;
            }
        }

        private void OnDisable()
        {
            if (trailImage != null)
            {
                trailImage.fillAmount = targetFill;
            }

            previousHp = -1;
            following = false;
        }
    }
}
