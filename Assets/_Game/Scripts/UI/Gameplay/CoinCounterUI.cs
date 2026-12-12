using HillRacing.UI.Animation;
using TMPro;
using UnityEngine;

namespace HillRacing.UI.Gameplay
{
    public sealed class CoinCounterUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text coinText;
        [SerializeField] private UIAnimatorUtility punchAnimator;

        private long lastDisplayedValue = -1L;

        public long DisplayedValue => lastDisplayedValue;

        public void SetCoins(long totalCoins, bool animatePunch = true)
        {
            long safe = totalCoins < 0L ? 0L : totalCoins;
            if (safe == lastDisplayedValue)
            {
                return;
            }

            bool increased = lastDisplayedValue >= 0L && safe > lastDisplayedValue;
            lastDisplayedValue = safe;

            if (coinText != null)
            {
                coinText.text = safe.ToString("N0");
            }

            if (animatePunch && increased)
            {
                punchAnimator?.PlayPunch(1.18f, 0.18f);
            }
        }
    }
}
