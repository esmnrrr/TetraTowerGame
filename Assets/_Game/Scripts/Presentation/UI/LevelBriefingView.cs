using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game.Domain.Progression;

namespace Game.Presentation.UI
{
    /// Level başında hedefi, süreyi ve uyarıları gösteren kart. START'a basılana kadar oyun durur.
    public class LevelBriefingView : MonoBehaviour
    {
        private const string TutorialSeenKey = "Tutorial.Seen";

        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private Button startButton;

        [Header("Sadece ilk oyunda gösterilir")]
        [SerializeField, TextArea(2, 4)] private string firstTimeControls;

        private bool showing;

        private void Awake()
        {
            startButton.onClick.AddListener(Hide);
            root.SetActive(false);
        }

        public void Show(LevelDefinition def, string mapRule)
        {
            titleText.text = def.displayName;
            bodyText.text = BuildBody(def, mapRule);

            root.SetActive(true);
            showing = true;
            Time.timeScale = 0f;
        }

        private string BuildBody(LevelDefinition def, string mapRule)
        {
            var sb = new StringBuilder();

            sb.AppendLine(def.goalType == LevelGoalType.ReachHeight
                ? "Goal: build a tower that reaches the line"
                : $"Goal: place {def.targetPieceCount} pieces");

            if (def.isTimed)
                sb.AppendLine($"Time: {Mathf.FloorToInt(def.timeLimitSeconds / 60)}:{Mathf.FloorToInt(def.timeLimitSeconds % 60):00}");

            if (def.maxAllowedDropsForStar3 == 0)
                sb.AppendLine("3 stars: don't drop any piece");

            if (!string.IsNullOrWhiteSpace(def.hint)) sb.AppendLine(def.hint);
            if (!string.IsNullOrWhiteSpace(mapRule)) sb.AppendLine(mapRule);

            if (PlayerPrefs.GetInt(TutorialSeenKey, 0) == 0 && !string.IsNullOrWhiteSpace(firstTimeControls))
                sb.AppendLine().AppendLine(firstTimeControls);

            return sb.ToString();
        }

        private void Hide()
        {
            PlayerPrefs.SetInt(TutorialSeenKey, 1);
            Close();
        }

        private void Close()
        {
            root.SetActive(false);
            if (showing) Time.timeScale = 1f;
            showing = false;
        }

        private void OnDestroy()
        {
            if (showing) Time.timeScale = 1f;   // sahne değişirse oyun donuk kalmasın
        }
    }
}