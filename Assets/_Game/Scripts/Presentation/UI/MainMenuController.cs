using UnityEngine;
using UnityEngine.SceneManagement;
using Game.Presentation.Lobby;

namespace Game.Presentation.UI
{
    public class MainMenuController : MonoBehaviour
    {
        [Header("Panels / Cards")]
        public GameObject mainCard;
        public GameObject modeSelectionCard;
        public GameObject settingsCard;
        [Tooltip("Yeni eklediğimiz 10 düğümlü Pathway (Harita) paneli")]
        public GameObject pathwayCard; 

        [Header("Presenters")]
        [Tooltip("Haritadaki yıldızları ve kilitleri tazeleyecek olan Presenter")]
        public PathwayMapPresenter pathwayPresenter;

        [Header("Lobi")]
        public LobbyNavigator lobbyNavigator;

        [Tooltip("VsAI için harita + platform seçilen kart")]
        public GameObject vsAISetupCard;

        private void Start()
        {
            // Oyun sahnesinden (Back butonuyla) dönülüp dönülmediğini kontrol et
            if (PlayerPrefs.GetInt("OpenPathwayOnMenu", 0) == 1)
            {
                // Bayrağı temizle ki tekrar girişlerde normal başlasın
                PlayerPrefs.DeleteKey("OpenPathwayOnMenu");

                // Doğrudan Pathway (Harita) kartını ve verilerini aç
                SelectPracticeMode();
            }
            else
            {
                // Normal açılış düzeni
                if (mainCard != null) mainCard.SetActive(true);
                if (modeSelectionCard != null) modeSelectionCard.SetActive(false);
                if (settingsCard != null) settingsCard.SetActive(false);
                if (pathwayCard != null) pathwayCard.SetActive(false);
                if (vsAISetupCard != null) vsAISetupCard.SetActive(false);
            }
        }

        // --- Panel Geçişleri ---
        public void OpenModeSelection()
        {
            if (mainCard != null) mainCard.SetActive(false);
            if (modeSelectionCard != null) modeSelectionCard.SetActive(true);
        }

        public void OpenSettings()
        {
            if (mainCard != null) mainCard.SetActive(false);
            if (settingsCard != null) settingsCard.SetActive(true);
        }

        /// <summary>
        /// Mod Seçiminden Practice (Solo) tıklandığında doğrudan sahneye gitmek YERİNE
        /// 10 Düğümlü Pathway Harita Kartını açar!
        /// </summary>
        public void SelectPracticeMode()
        {
            PlayerPrefs.SetString("SelectedGameMode", "Practice");
            PlayerPrefs.Save();

            if (modeSelectionCard != null) modeSelectionCard.SetActive(false);
            if (mainCard != null) mainCard.SetActive(false);

            if (pathwayCard != null)
            {
                pathwayCard.SetActive(true);
                // Harita açılır açılmaz hafızadaki yıldız ve kilit durumunu tazele
                if (pathwayPresenter != null)
                {
                    pathwayPresenter.RefreshMapUI();
                }
            }
        }

        public void BackToMainMenu()
        {
            if (modeSelectionCard != null) modeSelectionCard.SetActive(false);
            if (settingsCard != null) settingsCard.SetActive(false);
            if (pathwayCard != null) pathwayCard.SetActive(false); // Pathway panelini de kapatır
            if (vsAISetupCard != null) vsAISetupCard.SetActive(false);
            if (mainCard != null) mainCard.SetActive(true);
        }

        // --- Diğer Modlar (Doğrudan Sahneye Geçer) ---
        public void SelectVsAIMode()
        {
            if (modeSelectionCard != null) modeSelectionCard.SetActive(false);
            if (vsAISetupCard != null) vsAISetupCard.SetActive(true);
        }

        public void SelectMultiplayerMode()
        {
            if (modeSelectionCard != null) modeSelectionCard.SetActive(false);
            lobbyNavigator.OpenSetup();
        }

        public void QuitGame()
        {
            UnityEngine.Application.Quit();
        }
    }
}