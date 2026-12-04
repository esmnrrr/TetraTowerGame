using Unity.Netcode;
using UnityEngine;
using Game.Domain.Turns;
using Game.Presentation.UI;

namespace Game.Infrastructure.Net
{
    /// Multiplayer'da aktif oyuncunun üzerine geldiği kartı rakip ekranında gösterir.
    /// TurnCoordinator ile AYNI GameObject üzerinde durur.
    public class SelectionSync : NetworkBehaviour
    {
        [SerializeField] private HUDPresenter hud;
        [SerializeField] private TurnCoordinator coordinator;

        private SelectionHighlightController Highlight =>
            hud != null ? hud.highlightController : null;

        public override void OnNetworkSpawn()
        {
            if (Highlight != null) Highlight.CardHovered += OnLocalHover;
        }

        public override void OnNetworkDespawn()
        {
            if (Highlight != null) Highlight.CardHovered -= OnLocalHover;
        }

        // Yerel oyuncu bir karta geldi -> sunucuya bildir
        private void OnLocalHover(int index)
        {
            if (!IsSpawned) return;
            SubmitHoverRpc(index);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void SubmitHoverRpc(int index, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;

            // Sadece sırası gelen oyuncunun hover'ı geçerli
            if (sender != coordinator.ActivePlayerClientId.Value) return;
            if (index < 0 || index > 2) return;

            ShowHoverRpc(index, sender);
        }

        [Rpc(SendTo.ClientsAndHost)]
        private void ShowHoverRpc(int index, ulong hoveringClientId)
        {
            // Kendi hover'ımı tekrar uygulama
            if (NetworkManager.LocalClientId == hoveringClientId) return;
            hud.HighlightCardForAI(index);
        }
    }
}