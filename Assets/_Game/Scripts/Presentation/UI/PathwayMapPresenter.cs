using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Game.Infrastructure.Save;
using Game.Domain.Progression;

namespace Game.Presentation.UI
{
    public class PathwayMapPresenter : MonoBehaviour
    {
        [Header("Worlds")]
        public WorldCatalog worldCatalog;

        [Header("Level Nodes in Map (1 to 10)")]
        [Tooltip("Sahnede elle dizdiğin LevelNode objeleri")]
        public LevelNodeUI[] levelNodes;

        [Header("Header Elements")]
        public TMP_Text totalStarsText;

        [Header("Footer Worlds (katalog sırasıyla: 0=Kitchen, 1=Bathroom, 2=Living, 3=Bedroom)")]
        public Button kitchenButton;
        public Button bathroomButton;
        public Button livingRoomButton;
        public Button bedroomButton;
        [Tooltip("Footer butonlarıyla aynı sırada: Kitchen, Bathroom, Living, Bedroom")]
        public WorldTabView[] worldTabs;

        [Header("Header")]
        public TMP_Text worldTitleText;

        [Header("Save Repository")]
        public ProgressRepository progressRepository;

        private WorldDefinition currentWorld;

        private void Start()
        {
            string savedID = PlayerPrefs.GetString("SelectedWorldID", "");
            int index = worldCatalog != null ? worldCatalog.IndexOf(savedID) : 0;
            SelectWorld(Mathf.Max(0, index), true);
            SetupFooterButtons();
        }

        private void SelectWorld(int index, bool instant = false)
        {
            if (worldCatalog == null || worldCatalog.Count == 0) return;

            currentWorld = worldCatalog.Get(index);
            PlayerPrefs.SetString("SelectedWorldID", currentWorld.worldID);
            PlayerPrefs.Save();
            UpdateWorldHeader(index, instant);
            RefreshMapUI();
        }

        private void UpdateWorldHeader(int index, bool instant)
        {
            if (worldTitleText != null)
                worldTitleText.text = $"WORLD {index + 1} - {currentWorld.displayName.ToUpper()}";

            if (worldTabs == null) return;
            for (int i = 0; i < worldTabs.Length; i++)
                if (worldTabs[i] != null) worldTabs[i].SetSelected(i == index, instant);
        }

        public void RefreshMapUI()
        {
            if (currentWorld == null) return;

            PlayerProgress progress = LoadProgress();
            int accumulatedStars = 0;

            for (int i = 0; i < levelNodes.Length; i++)
            {
                if (levelNodes[i] == null) continue;

                int levelIndex = i + 1;
                LevelDefinition def = currentWorld.GetLevel(levelIndex);

                // Bu dünyada bu numarada level yoksa düğümü gizle
                levelNodes[i].gameObject.SetActive(def != null);
                if (def == null) continue;

                var result = progress.levelResults.Find(r => r.levelID == def.levelID);

                // Her dünyanın 1. leveli açık başlar, sonrakiler kayıtlı "isUnlocked" bilgisine bakar
                bool isUnlocked = (i == 0) || (result != null && result.isUnlocked);
                int starsEarned = result != null ? result.starsEarned : 0;

                if (isUnlocked) accumulatedStars += starsEarned;

                levelNodes[i].SetupNode(levelIndex, isUnlocked, starsEarned, OnLevelSelected);
            }

            if (totalStarsText != null)
                totalStarsText.text = $"{accumulatedStars}/{currentWorld.MaxStars}";
        }

        private void SetupFooterButtons()
        {
            Button[] buttons = { kitchenButton, bathroomButton, livingRoomButton, bedroomButton };
            int totalStars = TotalStars(LoadProgress());

            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;

                bool exists = worldCatalog != null && i < worldCatalog.Count;
                bool open = exists && totalStars >= worldCatalog.Get(i).starsToUnlock;

                int index = i;
                buttons[i].onClick.RemoveAllListeners();
                buttons[i].onClick.AddListener(() => SelectWorld(index));
                buttons[i].interactable = open;

                if (worldTabs != null && i < worldTabs.Length && worldTabs[i] != null)
                {
                    var state = !exists ? WorldTabView.TabState.ComingSoon
                            : open    ? WorldTabView.TabState.Open
                                        : WorldTabView.TabState.Locked;
                    worldTabs[i].SetState(state, exists ? worldCatalog.Get(i).starsToUnlock : 0);
                }
            }
        }

        private void OnLevelSelected(int levelIndex)
        {
            Debug.Log($"[{currentWorld.worldID}] Seviye {levelIndex} seçildi, sahne: {currentWorld.sceneName}");

            PlayerPrefs.SetString("SelectedWorldID", currentWorld.worldID);
            PlayerPrefs.SetInt("SelectedLevelIndex", levelIndex);
            PlayerPrefs.Save();

            SceneManager.LoadScene(currentWorld.sceneName);
        }

        private PlayerProgress LoadProgress() =>
            progressRepository != null ? progressRepository.LoadProgress() : new PlayerProgress();

        private static int TotalStars(PlayerProgress progress)
        {
            int total = 0;
            foreach (var r in progress.levelResults) total += r.starsEarned;
            return total;
        }
    }
}