using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Game.Domain.Lobby;
using Game.Presentation.Lobby;

namespace Game.Presentation.UI
{
    /// VsAI kurulum kartı: harita + platform seç, oyunu başlat.
    /// Seçicileri multiplayer lobisiyle paylaşıyoruz (MapSelectorView / BoardSelectorView).
    public class VsAISetupPresenter : MonoBehaviour
    {
        public const string BoardIndexKey = "SelectedBoardIndex";

        [SerializeField] private MapCatalog mapCatalog;
        [SerializeField] private MapSelectorView mapSelector;
        [SerializeField] private BoardSelectorView boardSelector;
        [SerializeField] private Button startButton;

        private void Awake()
        {
            startButton.onClick.AddListener(StartGame);
        }

        private void StartGame()
        {
            MapEntry map = mapCatalog.Get(mapSelector.SelectedIndex);
            if (map == null || string.IsNullOrEmpty(map.sceneName))
            {
                Debug.LogError("[VsAISetup] Seçilen harita için sceneName yok!");
                return;
            }

            PlayerPrefs.SetString("SelectedGameMode", "VsAI");
            PlayerPrefs.SetInt(BoardIndexKey, boardSelector.SelectedIndex);
            PlayerPrefs.Save();

            SceneManager.LoadScene(map.sceneName);
        }
    }
}