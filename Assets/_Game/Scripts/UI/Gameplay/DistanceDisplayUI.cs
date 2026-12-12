using HillRacing.UI.Animation;
using TMPro;
using UnityEngine;

namespace HillRacing.UI.Gameplay
{
    public sealed class DistanceDisplayUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text currentDistanceText;
        [SerializeField] private TMP_Text bestDistanceText;
        [SerializeField] private GameObject newRecordBadge;
        [SerializeField] private UIAnimatorUtility badgeAnimator;

        private int lastDistance = -1;
        private int lastBest = -1;
        private bool showingNewRecord;

        public int DisplayedDistance => lastDistance;

        public void ResetDisplay(int previousBestMeters)
        {
            lastDistance = -1;
            lastBest = -1;
            showingNewRecord = false;
            if (newRecordBadge != null)
            {
                newRecordBadge.SetActive(false);
            }

            UpdateDistance(0, previousBestMeters, false);
        }

        public void UpdateDistance(int currentMeters, int stageBestMeters, bool isNewRecord)
        {
            int safeCurrent = Mathf.Max(0, currentMeters);
            int safeBest = Mathf.Max(safeCurrent, stageBestMeters);

            if (safeCurrent != lastDistance)
            {
                lastDistance = safeCurrent;
                if (currentDistanceText != null)
                {
                    currentDistanceText.text = $"{safeCurrent} m";
                }
            }

            if (safeBest != lastBest)
            {
                lastBest = safeBest;
                if (bestDistanceText != null)
                {
                    bestDistanceText.text = $"BEST {safeBest} m";
                }
            }

            if (isNewRecord && !showingNewRecord)
            {
                showingNewRecord = true;
                if (newRecordBadge != null)
                {
                    newRecordBadge.SetActive(true);
                    badgeAnimator?.PlayPunch(1.22f, 0.28f);
                }
            }
        }
    }
}
