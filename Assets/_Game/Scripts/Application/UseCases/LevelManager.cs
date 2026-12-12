using UnityEngine;
using Game.Domain.Progression;
using Game.Infrastructure.Save;
using Game.Presentation.UI;
using Game.Domain.Turns;
using Unity.Netcode;
using Game.Domain.Boards;
using Game.Infrastructure.Net;
using Game.Presentation.Audio;

namespace Game.Application.UseCases
{
    [DefaultExecutionOrder(-100)]
    public class LevelManager : MonoBehaviour
    {
        [Header("Current Level Data")]
        public LevelDefinition currentLevelDefinition;
        
        [Header("References")]
        public ProgressRepository progressRepository;
        public HUDPresenter hudPresenter;
        public GameObject defaultMultiplayerBoardPrefab;
        public BoardCatalog boardCatalog;

        private int placedPieceCount = 0;
        private int droppedPieceCount = 0;

        // Dışarıdan okunduğunda doğrudan private değişkeni döndürmeli
        public int PlacedPieceCount => placedPieceCount;
        public int DroppedPieceCount => droppedPieceCount;
        /// Platforma bağlı olmayan parça sayısı (kill zone'a düşenler + masada/yerde duranlar).
        public int LostPieceCount =>
            Mathf.Max(0, placedPieceCount - PieceSupportCounter.CountSupported(boardInstance));

        public LevelTimer levelTimer;
        public float SecondsLeft =>
            (levelTimer != null && currentLevelDefinition != null && currentLevelDefinition.isTimed) ? levelTimer.Remaining : -1f;

        [Header("Goal")]
        public TowerHeightMeter heightMeter;
        public GoalLineView goalLine;

        private ILevelGoal goal;
        private bool goalWasReached;
        private GameObject boardInstance;
        private GameObject environmentEffectInstance;

        [Header("Briefing")]
        public LevelBriefingView briefingView;

        [Header("Worlds")]
        public WorldCatalog worldCatalog;
        private WorldDefinition currentWorld;
        private void Start()
        {
            string savedMode = PlayerPrefs.GetString("SelectedGameMode", "Practice");

            // --- MULTIPLAYER MODU ---
            if (savedMode == "Multiplayer")
            {
                Debug.Log("Multiplayer modu seçildi. Network bağlantısı ve Server durumu bekleniyor...");

                if (NetworkManager.Singleton != null)
                {
                    // Host/Server başladığında çalışması için olaya abone oluyoruz
                    NetworkManager.Singleton.OnServerStarted += OnServerStarted;

                    // Eğer buton zaten tıklandıysa ve Server aktifse doğrudan çalıştır
                    if (NetworkManager.Singleton.IsServer)
                    {
                        SpawnMultiplayerBoard();
                    }
                }
                return; 
            }

            // --- VSAI MODU: pathway level'inden bağımsız, sabit platform ---
            if (savedMode == "VsAI")
            {
                SpawnVsAIBoard();
                return;
            }

            // --- PATHWAY / PRACTICE MODU ---
            int selectedLevelIndex = PlayerPrefs.GetInt("SelectedLevelIndex", 1);
            string selectedWorldID = PlayerPrefs.GetString("SelectedWorldID", "");

            if (worldCatalog != null && worldCatalog.Count > 0)
            {
                int worldIdx = worldCatalog.IndexOf(selectedWorldID);
                currentWorld = worldCatalog.Get(Mathf.Max(0, worldIdx));
                currentLevelDefinition = currentWorld.GetLevel(selectedLevelIndex);
            }
            else
            {
                currentLevelDefinition = Resources.Load<LevelDefinition>($"Levels/Level_{selectedLevelIndex}");
            }

            if (currentLevelDefinition != null)
            {
                Debug.Log($"Şu an Seviye {selectedLevelIndex} oynanıyor. Hedef: {currentLevelDefinition.targetPieceCount} parça");

                // 1. Denge Tahtasını (Platform) Sahneye Yükle
                if (currentLevelDefinition.boardPrefab != null)
                {
                    //Instantiate(currentLevelDefinition.boardPrefab, Vector3.zero, Quaternion.identity);
                    var boardPrefab = currentLevelDefinition.boardPrefab;
                    // Instantiate(boardPrefab, boardPrefab.transform.position, boardPrefab.transform.rotation);
                    boardInstance = Instantiate(boardPrefab, boardPrefab.transform.position, boardPrefab.transform.rotation);
                    if (MapEnvironment.Current != null) MapEnvironment.Current.ApplyToBoard(boardInstance);
                }
                else
                {
                    Debug.LogWarning("LevelManager: Bu seviye için boardPrefab atanmamış!");
                }

                // 2. Varsa Çevre Etkisini (Rüzgar / Moving Board) Sahneye Yükle
                if (currentLevelDefinition.environmentEffectPrefab != null)
                {
                    environmentEffectInstance = Instantiate(currentLevelDefinition.environmentEffectPrefab);
                }

                // 3. Süre, parça havuzu ve hedef sadece Pathway (Practice) modunda geçerli
                if (savedMode == "Practice")
                {
                    SetupTimer();
                    ApplyPiecePool();
                    SetupGoal();
                    if (briefingView != null)
                    {
                        string rule = MapEnvironment.Current != null ? MapEnvironment.Current.RuleHint : null;
                        briefingView.Show(currentLevelDefinition, rule);
                    }
                }
                else if (hudPresenter != null)
                {
                    hudPresenter.HideTimer();
                }
            }
            else
            {
                Debug.LogError($"Level_{selectedLevelIndex} bulunamadı! Lütfen Resources/Levels/ klasörüne ekleyin.");
            }
        }

        [ContextMenu("Recalculate Goal (debug)")]
        private void DebugRecalculateGoal()
        {
            if (currentLevelDefinition != null && boardInstance != null) SetupGoal();
        }

        private void OnDestroy()
        {
            // Olay aboneliğini temizle
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnServerStarted -= OnServerStarted;
            }

            if (levelTimer != null && hudPresenter != null) levelTimer.Ticked -= hudPresenter.SetTimer;
        }

        private void OnServerStarted()
        {
            Debug.Log("[LevelManager] Server başlatıldı! Platform ağda doğuruluyor...");
            SpawnMultiplayerBoard();
        }

        private void SetupTimer()
        {
            if (hudPresenter != null) hudPresenter.HideTimer();
            if (levelTimer == null || !currentLevelDefinition.isTimed) return;

            if (hudPresenter != null) levelTimer.Ticked += hudPresenter.SetTimer;
            levelTimer.Initialize(currentLevelDefinition.timeLimitSeconds);
        }

        private void SetupGoal()
        {
            var def = currentLevelDefinition;

            if (def.goalType == LevelGoalType.ReachHeight && heightMeter != null && boardInstance != null)
            {
                heightMeter.SetBaseline(boardInstance);
                goal = new HeightGoal(heightMeter, def.targetHeight);

                if (goalLine != null)
                    goalLine.Show(heightMeter.BoardBounds, heightMeter.BaselineY + def.targetHeight);

                Debug.Log($"[Goal] Yükseklik hedefi: taban Y={heightMeter.BaselineY:0.00}, hedef Y={heightMeter.BaselineY + def.targetHeight:0.00}");
            }
            else
            {
                if (def.goalType != LevelGoalType.ReachPieceCount)
                    Debug.LogWarning($"[Goal] {def.goalType} henüz desteklenmiyor veya referans eksik, parça sayısı hedefi kullanılıyor.");
                goal = new PieceCountGoal(() => placedPieceCount, def.targetPieceCount);
            }

            RefreshGoalHud();
        }

        public bool IsGoalReached() => goal != null && goal.IsReached();

        public void RefreshGoalHud()
        {
            if (goal == null || hudPresenter == null) return;
            hudPresenter.SetGoalProgress(goal.ProgressText);

            bool reached = goal.IsReached();
            if (reached && !goalWasReached)
            {
                SfxPlayer.Play(Sfx.StarPop);              
            }
            goalWasReached = reached;
            if (goalLine != null) goalLine.SetReached(reached);
        }
        public void ApplyPiecePool()
        {
            var service = hudPresenter != null ? hudPresenter.selectionService : null;
            if (service == null || currentLevelDefinition == null) return;

            service.SetPool(currentLevelDefinition.piecePool);
        }

        private void SpawnMultiplayerBoard()
        {
            // Host'un lobide seçtiği platform; bulunamazsa eski varsayılana düş
            int boardIndex = LobbyNetworkState.Instance != null ? LobbyNetworkState.Instance.BoardIndex : 0;
            BoardDefinition def = boardCatalog != null ? boardCatalog.Get(boardIndex) : null;
            GameObject prefab = (def != null && def.networkPrefab != null) ? def.networkPrefab : defaultMultiplayerBoardPrefab;

            if (prefab == null)
            {
                Debug.LogError("[LevelManager] Multiplayer platform prefab'ı bulunamadı!");
                return;
            }

            Debug.Log($"[LevelManager] Multiplayer platformu: {prefab.name} (index {boardIndex})");
            GameObject boardInstance = Instantiate(prefab, prefab.transform.position, prefab.transform.rotation);

            NetworkObject netObj = boardInstance.GetComponent<NetworkObject>();
            if (netObj == null)
            {
                Debug.LogError($"[LevelManager] '{prefab.name}' prefab'ının ROOT'unda NetworkObject yok! Platform spawn edilemedi, client göremez.");
                Destroy(boardInstance);
                return;
            }
            if (MapEnvironment.Current != null) MapEnvironment.Current.ApplyToBoard(boardInstance);
            netObj.Spawn(true);
        }

        private void SpawnVsAIBoard()
        {
            int boardIdx = PlayerPrefs.GetInt("SelectedBoardIndex", 0);
            BoardDefinition def = boardCatalog != null ? boardCatalog.Get(boardIdx) : null;
            if (def == null || def.soloPrefab == null)
            {
                Debug.LogError("LevelManager: VsAI için BoardCatalog veya soloPrefab atanmamış!");
                return;
            }

            boardInstance = Instantiate(def.soloPrefab, def.soloPrefab.transform.position, def.soloPrefab.transform.rotation);
            if (MapEnvironment.Current != null) MapEnvironment.Current.ApplyToBoard(boardInstance);
            if (hudPresenter != null) hudPresenter.HideTimer();
        }

        public void RegisterPiecePlaced()
        {
            placedPieceCount++;
            Debug.Log($"[LevelManager] Parça sayısı başarıyla artırıldı! Yeni Sayı: {placedPieceCount}");
        }

        public void RegisterPieceDropped()
        {
            droppedPieceCount++;
        }

        public void EvaluateAndFinishLevel(bool isTowerCollapsed, bool isTimeUp = false)
        {
            if (currentLevelDefinition == null) return;
            if (levelTimer != null) levelTimer.Stop();

            if (environmentEffectInstance != null)
            {
                var wind = environmentEffectInstance.GetComponent<Game.Application.UseCases.WindForceController>();
                if (wind != null) wind.StopEffects();
            }

            int starsEarned = 0;
            if (!isTowerCollapsed && !isTimeUp)
            {
                starsEarned = StarEvaluator.EvaluateStars(currentLevelDefinition, IsGoalReached(), LostPieceCount, SecondsLeft);
            }

            SaveLevelProgress(currentLevelDefinition.levelIndex, starsEarned);

            if (hudPresenter != null)
            {
                GameResultData resultData = new GameResultData
                {
                    Mode = GameMode.Practice,
                    LevelIndex = currentLevelDefinition.levelIndex,
                    StarsEarned = starsEarned,
                    IsTowerCollapsed = isTowerCollapsed,
                    IsTimeUp = isTimeUp,  
                    ScoreOrTurns = placedPieceCount,
                    HasNextLevel = currentWorld != null && currentWorld.GetLevel(currentLevelDefinition.levelIndex + 1) != null,
                };

                hudPresenter.DisplayGameOver(resultData);
            }
        }

        private void SaveLevelProgress(int levelIndex, int starsEarned)
        {
            if (progressRepository == null) progressRepository = FindAnyObjectByType<ProgressRepository>();
            if (progressRepository == null) return;

            PlayerProgress progress = progressRepository.LoadProgress();
            
            string currentLevelID = currentLevelDefinition.levelID;
            LevelDefinition nextDef = currentWorld != null ? currentWorld.GetLevel(currentLevelDefinition.levelIndex + 1) : null;
            string nextLevelID = nextDef != null ? nextDef.levelID : null;

            var currentResult = progress.levelResults.Find(r => r.levelID == currentLevelID);
            if (currentResult == null)
            {
                currentResult = new LevelResultData { levelID = currentLevelID, starsEarned = starsEarned, isUnlocked = true };
                progress.levelResults.Add(currentResult);
            }
            else if (starsEarned > currentResult.starsEarned)
            {
                currentResult.starsEarned = starsEarned;
            }

            if (starsEarned > 0 && nextLevelID != null)
            {
                var nextResult = progress.levelResults.Find(r => r.levelID == nextLevelID);
                if (nextResult == null)
                {
                    progress.levelResults.Add(new LevelResultData { levelID = nextLevelID, starsEarned = 0, isUnlocked = true });
                }
                else
                {
                    nextResult.isUnlocked = true;
                }
            }

            progressRepository.SaveProgress(progress);
        }
    }
}