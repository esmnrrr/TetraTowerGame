using Unity.Netcode;
using UnityEngine;
using Game.Domain.Turns;
using Game.Presentation.Input;
using Game.Presentation.UI;
using System.Collections;

namespace Game.Infrastructure.Net
{
    /// Aktif oyuncunun ghost'unu rakibe taşır. TurnCoordinator ile AYNI GameObject üzerinde durur.
    public class GhostSync : NetworkBehaviour
    {
        [SerializeField] private PiecePlacementController placement;
        [SerializeField] private TurnCoordinator coordinator;
        [SerializeField] private OpponentGhostView opponentView;
        [SerializeField] private float sendRate = 15f;
        [SerializeField] private HUDPresenter hud;
        [SerializeField] private float hideSelectionDelay = 0.8f;
        private Coroutine hideRoutine;

        private Vector3 pendingPos;
        private Quaternion pendingRot;
        private bool hasPending;
        private float nextSendTime;

        public override void OnNetworkSpawn()
        {
            placement.GhostCreated += OnLocalCreated;
            placement.GhostMoved += OnLocalMoved;
            placement.GhostRemoved += OnLocalRemoved;
            coordinator.ActivePlayerClientId.OnValueChanged += OnTurnChanged;
        }

        public override void OnNetworkDespawn()
        {
            if (placement != null)
            {
                placement.GhostCreated -= OnLocalCreated;
                placement.GhostMoved -= OnLocalMoved;
                placement.GhostRemoved -= OnLocalRemoved;
            }
            if (coordinator != null) coordinator.ActivePlayerClientId.OnValueChanged -= OnTurnChanged;
            if (opponentView != null) opponentView.Clear();
        }

        // Sıra değişti: rakip ekranında kalmış ghost varsa temizle
        private void OnTurnChanged(ulong prev, ulong next)
        {
            opponentView.Clear();
            if (hideRoutine != null) { StopCoroutine(hideRoutine); hideRoutine = null; }
        }

        // ---------- YEREL -> SUNUCU ----------
        private void OnLocalCreated(Game.Domain.Pieces.PieceDefinition def)
        {
            if (!IsSpawned || def == null) return;
            SubmitStartRpc(def.name);
        }

        private void OnLocalMoved(Vector3 pos, Quaternion rot)
        {
            pendingPos = pos;
            pendingRot = rot;
            hasPending = true;
        }

        private void OnLocalRemoved()
        {
            hasPending = false;
            if (!IsSpawned) return;
            SubmitRemoveRpc();
        }

        // Konumları saniyede ~15 kez gönder (her kare değil)
        private void Update()
        {
            if (!IsSpawned || !hasPending || Time.unscaledTime < nextSendTime) return;

            nextSendTime = Time.unscaledTime + 1f / sendRate;
            hasPending = false;
            SubmitMoveRpc(pendingPos, pendingRot);
        }

        // ---------- SUNUCU: doğrula + yay ----------
        private bool IsActiveSender(RpcParams p) =>
            p.Receive.SenderClientId == coordinator.ActivePlayerClientId.Value;

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void SubmitStartRpc(string pieceName, RpcParams p = default)
        {
            if (!IsActiveSender(p)) return;
            ShowStartRpc(pieceName, p.Receive.SenderClientId);
        }

        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Everyone)]
        private void SubmitMoveRpc(Vector3 pos, Quaternion rot, RpcParams p = default)
        {
            if (!IsActiveSender(p)) return;
            ShowMoveRpc(pos, rot, p.Receive.SenderClientId);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void SubmitRemoveRpc(RpcParams p = default)
        {
            if (!IsActiveSender(p)) return;
            ShowRemoveRpc(p.Receive.SenderClientId);
        }

        // ---------- RAKİP: göster ----------
        private bool IsMine(ulong owner) => NetworkManager.LocalClientId == owner;

        [Rpc(SendTo.ClientsAndHost)]
        private void ShowStartRpc(string pieceName, ulong owner)
        {
            if (IsMine(owner)) return;
            opponentView.Begin(coordinator.GetPieceDefByName(pieceName));

            if (hideRoutine != null) StopCoroutine(hideRoutine);
            hideRoutine = StartCoroutine(HideSelectionAfterDelay());
        }

        [Rpc(SendTo.ClientsAndHost, Delivery = RpcDelivery.Unreliable)]
        private void ShowMoveRpc(Vector3 pos, Quaternion rot, ulong owner)
        {
            if (IsMine(owner)) return;
            opponentView.MoveTo(pos, rot);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ShowRemoveRpc(ulong owner)
        {
            if (IsMine(owner)) return;
            opponentView.Clear();
        }

        private IEnumerator HideSelectionAfterDelay()
        {
            yield return new WaitForSecondsRealtime(hideSelectionDelay);
            hud.HideSelectionPanel();
            hideRoutine = null;
        }
    }
}