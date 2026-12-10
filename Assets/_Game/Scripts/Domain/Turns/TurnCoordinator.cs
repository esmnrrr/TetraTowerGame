using System;
using System.Collections;
using UnityEngine;
using Unity.Netcode;
using Game.Presentation.UI;
using Game.Application.UseCases;
using Game.Presentation.Input;
using Game.Domain.Pieces;
using System.Collections.Generic;
using UnityEngine.SceneManagement; 

namespace Game.Domain.Turns
{
    public enum TurnState
    {
        Setup,              // Oyun başlatılıyor
        WaitingForSelection,// İlgili oyuncunun parça seçimi bekleniyor
        PlacingPiece,       // Parça seçildi, yerleştiriliyor
        Simulating,         // Parça bırakıldı, fizik çalışıyor (Kule sallanıyor)
        Evaluating,         // Fizik durdu, çöküş ve hedef kontrolü yapılıyor
        GameOver            // Oyun bitti
    }

    public enum GameMode
    {
        Practice,    // Solo (Pathway) Mod
        VsAI,        // Yapay Zekaya Karşı Mod
        Multiplayer  // Çok Oyunculu Mod
    }

    public enum PlayerType
    {
        Human,
        AI
    }

    /// <summary>
    /// Game State Machine ve tur orkestrasyonunu yöneten temel domain sınıfı.
    /// Practice (Pathway), VsAI ve Multiplayer modlarını tek bir çatı altında esnek ve güvenli şekilde yönetir.
    /// </summary>
    public class TurnCoordinator : NetworkBehaviour
    {
        [Header("Current State")]
        public TurnState currentState = TurnState.Setup;
        public int currentTurnNumber = 1;

        [Header("Game Configuration")]
        public GameMode currentMode = GameMode.Practice;
        public PlayerType currentPlayer = PlayerType.Human;
                private string[] currentTurnPieceNames = new string[3];


        [Header("Multiplayer Sync")]
        [Tooltip("Ağda sırası gelen oyuncunun ClientId'si (Yalnızca Server günceller)")]
        public NetworkVariable<ulong> ActivePlayerClientId = new NetworkVariable<ulong>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        [Header("References")]
        public HUDPresenter uiPresenter;
        public PiecePlacementController placementController;
        public PhysicsSettleDetector settleDetector;
        public CollapseEvaluator collapseEvaluator;

        // Observer Pattern: AI dinleyicileri için olaylar
        public event Action OnAITurnRequested;

        private PlayerType lastPlacer = PlayerType.Human;
        private ulong lastPlacerClientId = 0;

        [Header("Timed Level")]
        public LevelTimer levelTimer;

        private void Awake()
        {
            string savedMode = PlayerPrefs.GetString("SelectedGameMode", "Practice");
            currentMode = Enum.TryParse(savedMode, out GameMode parsed) ? parsed : GameMode.Practice;
        }
        
        private void Start()
        {
            if (settleDetector != null) settleDetector.OnPhysicsSettled += OnPhysicsSettled;
            if (placementController != null) placementController.OnPieceDropped += OnHumanPieceDropped;

            // Multiplayer dışındaki yerel modlarda (Pathway & VsAI) turu doğrudan başlatır
            if (currentMode != GameMode.Multiplayer)
            {
                StartTurn();
            }
        }

        private void OnEnable()  { if (levelTimer != null) levelTimer.TimeUp += OnLevelTimeUp; }
        private void OnDisable() { if (levelTimer != null) levelTimer.TimeUp -= OnLevelTimeUp; }

        private void OnLevelTimeUp()
        {
            if (currentMode != GameMode.Practice) return;
            if (currentState == TurnState.GameOver) return;

            currentState = TurnState.GameOver;
            Debug.Log("SÜRE DOLDU!");

            if (placementController != null) placementController.SelectPiece(null); // eldeki ghost'u kaldır

            var lm = FindAnyObjectByType<LevelManager>();
            if (lm != null) lm.EvaluateAndFinishLevel(isTowerCollapsed: false, isTimeUp: true);
        }

        public override void OnNetworkSpawn()
        {
            if (currentMode == GameMode.Multiplayer)
            {
                ActivePlayerClientId.OnValueChanged += OnMultiplayerTurnPlayerChanged;

                if (NetworkManager.Singleton != null)
                {
                    // Bağlantı kopmalarını ve ayrılmaları dinle
                    NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
                }

                if (IsServer)
                {
                    NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;

                    if (NetworkManager.Singleton.ConnectedClientsIds.Count >= 2)
                    {
                        SelectRandomStartingPlayerAndStart();
                    }
                }
                else
                {
                    RequestCurrentTurnStateRpc();
                }
            }
        }

        public override void OnNetworkDespawn()
        {
            if (currentMode == GameMode.Multiplayer)
            {
                ActivePlayerClientId.OnValueChanged -= OnMultiplayerTurnPlayerChanged;

                if (NetworkManager.Singleton != null)
                {
                    NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;

                    if (IsServer)
                    {
                        NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
                    }
                }
            }
        }

        private void OnClientConnected(ulong clientId)
        {
            if (!IsServer) return;

            // Odada 2 oyuncu tamamlandığı an (Host + Client) rastgele seçimi yap ve maçı başlat!
            if (NetworkManager.Singleton.ConnectedClientsIds.Count >= 2)
            {
                SelectRandomStartingPlayerAndStart();
            }
        }

        private void SelectRandomStartingPlayerAndStart()
        {
            var connectedClients = NetworkManager.Singleton.ConnectedClientsIds;
            if (connectedClients.Count > 0)
            {
                // 2 oyuncu arasından (0: Host, 1: Client) %50 şansla rastgele ilk hamle yapanı seç
                int randomIndex = UnityEngine.Random.Range(0, connectedClients.Count);
                ulong startingPlayerId = connectedClients[randomIndex];

                ActivePlayerClientId.Value = startingPlayerId;
                Debug.Log($"[TurnCoordinator] 2 Oyuncu Bağlandı! Maça başlayan rastgele oyuncu ClientId: {startingPlayerId}");
            }

            StartTurn();
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            if (settleDetector != null) settleDetector.OnPhysicsSettled -= OnPhysicsSettled;
            if (placementController != null) placementController.OnPieceDropped -= OnHumanPieceDropped;
        }

        public void StartTurn()
        {
            if (levelTimer != null) levelTimer.Resume();
            if (currentState == TurnState.GameOver) return;

            Debug.Log($"--- TUR {currentTurnNumber} BAŞLADI | MOD: {currentMode} | SIRA: {currentPlayer} ---");

            // --- MULTIPLAYER AKIŞI ---
            if (currentMode == GameMode.Multiplayer)
            {
                if (IsServer)
                {
                    currentState = TurnState.WaitingForSelection;

                    // 1. Sunucu TEK BİR KEZ 3 rastgele parça belirler ve hafızaya kaydeder
                    if (uiPresenter != null && uiPresenter.selectionService != null)
                    {
                        var pieces = uiPresenter.selectionService.GetThreeRandomPieces();
                        if (pieces != null && pieces.Count >= 3)
                        {
                            currentTurnPieceNames[0] = pieces[0].name;
                            currentTurnPieceNames[1] = pieces[1].name;
                            currentTurnPieceNames[2] = pieces[2].name;
                        }
                    }

                    Debug.Log($"--- TUR {currentTurnNumber} BAŞLADI | SIRA PLAYER ID: {ActivePlayerClientId.Value} ---");

                    // 2. Hem Host hem Client için BİREBİR AYNI 3 kartı senkronize et
                    SyncTurnToClientsClientRpc(currentTurnNumber, ActivePlayerClientId.Value, currentTurnPieceNames[0], currentTurnPieceNames[1], currentTurnPieceNames[2]);
                }
                return;
            }

            // --- PRACTICE (SOLO) & VS AI AKIŞI ---
            bool isAITurn = (currentMode == GameMode.VsAI && currentPlayer == PlayerType.AI);
            currentState = isAITurn ? TurnState.PlacingPiece : TurnState.WaitingForSelection;

            if (uiPresenter != null)
            {
                if (currentMode == GameMode.VsAI) uiPresenter.SetTurnOwner(!isAITurn);
                else uiPresenter.HideTurnIndicator();       // Practice'te gösterge yok
            }

            if (uiPresenter != null)
            {
                uiPresenter.UpdateRoundText(currentTurnNumber);
                uiPresenter.ShowPieceSelection();
                uiPresenter.SetHumanInputInteractable(!isAITurn);
            }

            if (isAITurn)
            {
                OnAITurnRequested?.Invoke();
            }
        }
        
        [ClientRpc]
        private void SyncTurnToClientsClientRpc(int turnNumber, ulong activePlayerId, string p1, string p2, string p3)
        {
            currentTurnNumber = turnNumber;

            // İsmi verilen 3 parçayı projeden / hafızadan çek
            List<PieceDefinition> syncedPieces = new List<PieceDefinition>
            {
                GetPieceDefByName(p1),
                GetPieceDefByName(p2),
                GetPieceDefByName(p3)
            };

            // Hem Host hem Client ekranında BİREBİR AYNI 3 kartı göster
            if (uiPresenter != null)
            {
                uiPresenter.ShowSpecificPieceSelection(syncedPieces);
                uiPresenter.HighlightCardForAI(0);
                uiPresenter.UpdateRoundText(turnNumber);

                // Tıklanabilirlik Durumu: Sıra bu bilgisayardaki oyuncuda mı?
                bool isMyTurn = (NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClientId == activePlayerId);
                uiPresenter.SetTurnOwner(isMyTurn);
                uiPresenter.SetHumanInputInteractable(isMyTurn);
            }
        }

        [ClientRpc]
        private void ShowSimulationWaitClientRpc()
        {
            if (uiPresenter != null) uiPresenter.SetTurnOwner(false);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void RequestCurrentTurnStateRpc()
        {
            // Yalnızca Sunucu (Host) yanıt verir ve hafızadaki 3 kart bilgisini istemciye gönderir
            if (IsServer && currentTurnPieceNames != null && currentTurnPieceNames.Length >= 3 && !string.IsNullOrEmpty(currentTurnPieceNames[0]))
            {
                SyncTurnToClientsClientRpc(
                    currentTurnNumber, 
                    ActivePlayerClientId.Value, 
                    currentTurnPieceNames[0], 
                    currentTurnPieceNames[1], 
                    currentTurnPieceNames[2]
                );
            }
        }

        public PieceDefinition GetPieceDefByName(string pieceName)
        {
            if (string.IsNullOrEmpty(pieceName)) return null;

            // 1. HUDPresenter üzerindeki mevcut parçalar listesinden ara
            if (uiPresenter != null && uiPresenter.selectionService != null && uiPresenter.selectionService.availablePieces != null)
            {
                foreach (var def in uiPresenter.selectionService.availablePieces)
                {
                    if (def != null && (def.name.Equals(pieceName, StringComparison.OrdinalIgnoreCase) || 
                                        def.DisplayName.Equals(pieceName, StringComparison.OrdinalIgnoreCase)))
                    {
                        return def;
                    }
                }
            }

            // 2. Bulunamadıysa Resources/Pieces/ klasöründen yükle
            PieceDefinition loaded = Resources.Load<PieceDefinition>($"Pieces/{pieceName}");
            if (loaded != null) return loaded;

            // 3. Klasördeki tüm parçaları tarayarak tam eşleşme sağla
            var allPieces = Resources.LoadAll<PieceDefinition>("Pieces");
            foreach (var def in allPieces)
            {
                if (def != null && (def.name.Equals(pieceName, StringComparison.OrdinalIgnoreCase) || 
                                    def.DisplayName.Equals(pieceName, StringComparison.OrdinalIgnoreCase)))
                {
                    return def;
                }
            }

            return null;
        }
        
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestSpawnPieceServerRpc(string pieceDefName, Vector3 position, Quaternion rotation)
        {
            PieceDefinition pieceDef = GetPieceDefByName(pieceDefName);

            if (pieceDef != null)
            {
                if (placementController != null && placementController.pieceFactory != null)
                {
                    // 1. Gerçek parçayı Sunucu üzerinde doğur
                    placementController.pieceFactory.CreateRealPiece(pieceDef, position, rotation);
                    Debug.Log($"[TurnCoordinator] {pieceDefName} başarıyla Sunucuda doğuruldu!");

                    // 2. KİLİT NOKTA: Sunucuda durum güncellemesi yapıp Fizik Sakinleşme Takibini başlat
                    if (currentState == TurnState.WaitingForSelection || currentState == TurnState.PlacingPiece)
                    {
                        currentState = TurnState.PlacingPiece;
                        BeginSimulation();
                    }
                }
            }
            else
            {
                Debug.LogError($"[TurnCoordinator] {pieceDefName} isimli PieceDefinition bulunamadı!");
            }
        }

        private void OnMultiplayerTurnPlayerChanged(ulong previousPlayerId, ulong newPlayerId)
        {
            Debug.Log($"[TurnCoordinator] Sıra Değişti -> Aktif Player ID: {newPlayerId}");
            UpdateUIForMultiplayerTurn(newPlayerId);
        }

        private void UpdateUIForMultiplayerTurn(ulong activePlayerId)
        {
            if (uiPresenter == null) return;

            bool isMyTurn = (NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClientId == activePlayerId);
            uiPresenter.SetTurnOwner(isMyTurn);
            uiPresenter.UpdateRoundText(currentTurnNumber);
            uiPresenter.SetHumanInputInteractable(isMyTurn);
        }

        public void OnPieceSelectedFromUI()
        {
            if (currentMode == GameMode.VsAI && currentPlayer != PlayerType.Human) return;

            if (currentState == TurnState.WaitingForSelection)
            {
                currentState = TurnState.PlacingPiece;
                Debug.Log("Durum: Parça Yerleştiriliyor...");
            }
        }

        private void OnHumanPieceDropped()
        {
            BeginSimulation();
        }

        public void BeginSimulation()
        {
            if (currentState != TurnState.PlacingPiece) return;

            lastPlacer = currentPlayer;
            if (currentMode == GameMode.Multiplayer)
            {
                lastPlacerClientId = ActivePlayerClientId.Value;   // sırası gelen oyuncu = parçayı bırakan
            }
            
            currentState = TurnState.Simulating;
            if (levelTimer != null) levelTimer.Pause();
            if (currentMode == GameMode.VsAI && uiPresenter != null) uiPresenter.SetTurnOwner(false);
            if (currentMode == GameMode.Multiplayer && IsServer) ShowSimulationWaitClientRpc();
            Debug.Log($"Durum: Fizik Simülasyonu (Kule sallanıyor)... Bırakan: {lastPlacer}");

            if (settleDetector != null) settleDetector.StartDetecting();
        }

        private void OnPhysicsSettled()
        {
            // Multiplayer modunda değerlendirme ve karar yetkisi yalnızca Sunucuya (Server) aittir
            if (currentMode == GameMode.Multiplayer && !IsServer) return;

            if (currentState == TurnState.Simulating)
            {
                currentState = TurnState.Evaluating;
                Debug.Log("Durum: Fizik durdu. Çöküş ve Seviye kontrolü yapılıyor...");

                var levelManager = FindAnyObjectByType<LevelManager>();

                // 1. KULE ÇÖKTÜ MÜ?
                if (collapseEvaluator != null && collapseEvaluator.HasTowerCollapsed)
                {
                    currentState = TurnState.GameOver;
                    Debug.Log("OYUN BİTTİ! Kule yıkıldı.");

                    if (currentMode == GameMode.Multiplayer)
                    {
                        // Sunucu, kuleyi düşüren kişinin ID'sini ağdaki tüm istemcilere bildirir
                        TriggerMultiplayerGameOverClientRpc(lastPlacerClientId);
                    }
                    else if (currentMode == GameMode.Practice && levelManager != null)
                    {
                        levelManager.EvaluateAndFinishLevel(isTowerCollapsed: true);
                    }
                    else if (uiPresenter != null)
                    {
                        bool isWinner = (lastPlacer != PlayerType.Human);
                        string winnerName = (lastPlacer == PlayerType.Human) ? "Yapay Zeka" : "Oyuncu 1";

                        GameResultData resultData = new GameResultData
                        {
                            Mode = currentMode,
                            ScoreOrTurns = currentTurnNumber - 1,
                            IsTowerCollapsed = true,
                            IsWinner = isWinner,
                            WinnerName = winnerName
                        };

                        uiPresenter.DisplayGameOver(resultData);
                    }
                }
                else
                {
                    // 2. KULE SAĞLAM - PATHWAY SEVİYE KONTROLÜ
                    if (currentMode == GameMode.Practice && levelManager != null)
                    {
                        levelManager.RegisterPiecePlaced();

                        int lost = levelManager.LostPieceCount;
                        Debug.Log($"[Kule] bırakılan={levelManager.PlacedPieceCount} kayıp={lost}");

                        if (collapseEvaluator != null && lost > collapseEvaluator.practiceAllowedDrops)
                        {
                            currentState = TurnState.GameOver;
                            Debug.Log("OYUN BİTTİ! Çok fazla parça kayboldu.");
                            levelManager.EvaluateAndFinishLevel(isTowerCollapsed: true);
                            return;
                        }

                        if (levelManager.IsGoalReached())
                        {
                            currentState = TurnState.GameOver;
                            Debug.Log("SEVİYE BAŞARIYLA TAMAMLANDI!");
                            levelManager.EvaluateAndFinishLevel(isTowerCollapsed: false);
                            return;
                        }

                        levelManager.RefreshGoalHud();
                    }

                    StartCoroutine(EndTurnRoutine());
                }
            }
        }

        [ClientRpc]
        private void TriggerMultiplayerGameOverClientRpc(ulong loserClientId)
        {
            currentState = TurnState.GameOver;

            if (uiPresenter != null && NetworkManager.Singleton != null)
            {
                // Yerel oyuncu kuleyi düşüren kişi DEĞİLSE maçı kazanmıştır
                bool amIWinner = (NetworkManager.Singleton.LocalClientId != loserClientId);

                GameResultData resultData = new GameResultData
                {
                    Mode = GameMode.Multiplayer,
                    ScoreOrTurns = currentTurnNumber - 1,
                    IsTowerCollapsed = true,
                    IsWinner = amIWinner,
                    WinnerName = amIWinner ? "WIN!" : "LOSE!"
                };

                uiPresenter.DisplayGameOver(resultData);
            }
        }

        private IEnumerator EndTurnRoutine()
        {
            yield return new WaitForSeconds(1f);

            currentTurnNumber++;

            if (currentMode == GameMode.Multiplayer)
            {
                if (IsServer)
                {
                    var clientIds = NetworkManager.Singleton.ConnectedClientsIds;
                    if (clientIds.Count > 1)
                    {
                        ulong nextPlayer = (ActivePlayerClientId.Value == clientIds[0]) ? clientIds[1] : clientIds[0];
                        ActivePlayerClientId.Value = nextPlayer;
                    }
                }
            }
            else if (currentMode == GameMode.VsAI)
            {
                currentPlayer = (currentPlayer == PlayerType.Human) ? PlayerType.AI : PlayerType.Human;
            }
            else
            {
                currentPlayer = PlayerType.Human;
            }

            StartTurn();
        }

        private readonly HashSet<ulong> rematchVotes = new HashSet<ulong>();

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestRematchServerRpc(RpcParams rpcParams = default)
        {
            if (!IsServer) return;
            if (currentState != TurnState.GameOver) return;

            // Rakip oyundan ayrıldıysa rematch olmaz
            if (NetworkManager.Singleton.ConnectedClientsIds.Count < 2) return;

            ulong sender = rpcParams.Receive.SenderClientId;
            if (!rematchVotes.Add(sender)) return;          // aynı kişi iki kez oy veremesin

            Debug.Log($"[TurnCoordinator] ClientId {sender} Rematch istedi. Oy: {rematchVotes.Count}");

            if (rematchVotes.Count >= NetworkManager.Singleton.ConnectedClientsIds.Count)
            {
                rematchVotes.Clear();
                DespawnMatchObjects();
                // Sahneyi HOST yeniden yükler; iki tarafta da LevelManager.Start() çalışır,
                // platform, çöküş durumu, kamera ve parçalar sıfırdan gelir.
                NetworkManager.Singleton.SceneManager.LoadScene(SceneManager.GetActiveScene().name, LoadSceneMode.Single);
            }
            else
            {
                NotifyRematchRequestedClientRpc(sender);    // "Rakip tekrar oynamak istiyor"
            }
        }

        [ClientRpc]
        private void NotifyRematchRequestedClientRpc(ulong requesterClientId)
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClientId != requesterClientId)
            {
                if (uiPresenter != null && uiPresenter.multiplayerPanel != null)
                {
                    uiPresenter.multiplayerPanel.UpdateRematchStatus("Rakip tekrar oynamak istiyor!");
                }
            }
        }

        private void OnClientDisconnected(ulong disconnectedClientId)
        {
            Debug.LogWarning($"[TurnCoordinator] ClientId {disconnectedClientId} oyundan ayrıldı veya bağlantısı koptu!");

            // Maç zaten bittiyse (kule çöktüyse vb.) tekrar tetikleme
            if (currentState == TurnState.GameOver) return;

            currentState = TurnState.GameOver;

            // Oyunda kalan taraf bu cihaz olduğu için hükmen KAZANDI sayılır
            if (uiPresenter != null)
            {
                GameResultData resultData = new GameResultData
                {
                    Mode = GameMode.Multiplayer,
                    ScoreOrTurns = currentTurnNumber - 1,
                    IsTowerCollapsed = false,
                    IsWinner = true,
                    WinnerName = "Rival leaved!"
                };

                uiPresenter.DisplayGameOver(resultData);

                // Ekran açıldıktan sonra bilgi mesajını güncelle
                if (uiPresenter.multiplayerPanel != null)
                {
                    uiPresenter.multiplayerPanel.UpdateRematchStatus("Rival disconnected! You win by default.");
                }
            }
        }

        private void DespawnMatchObjects()
        {
            var all = new List<NetworkObject>(NetworkManager.Singleton.SpawnManager.SpawnedObjectsList);
            foreach (var no in all)
            {
                if (no == null || !no.IsSpawned) continue;
                if (no.InScenePlaced) continue;                                               // sahneye elle koyduklarına dokunma
                if (no.GetComponent<Game.Infrastructure.Net.LobbyNetworkState>() != null) continue; // lobi verisi kalsın
                no.Despawn(true);
            }
        }
    }
}