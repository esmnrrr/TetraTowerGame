using System.Collections.Generic;
using UnityEngine;

namespace Game.Application.UseCases
{
    /// Platforma (doğrudan ya da başka parçalar üzerinden) bağlı parça sayısını verir.
    public static class PieceSupportCounter
    {
        public static int CountSupported(GameObject board)
        {
            if (board == null) return 0;

            var all = Object.FindObjectsByType<PieceContactTracker>(FindObjectsSortMode.None);
            var supported = new HashSet<PieceContactTracker>();

            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (PieceContactTracker piece in all)
                {
                    if (piece == null || supported.Contains(piece)) continue;

                    foreach (Collider c in piece.Contacts)
                    {
                        if (c == null) continue;

                        bool touchesBoard = c.transform.IsChildOf(board.transform);
                        PieceContactTracker other = touchesBoard ? null : c.GetComponentInParent<PieceContactTracker>();

                        if (touchesBoard || (other != null && supported.Contains(other)))
                        {
                            supported.Add(piece);
                            changed = true;
                            break;
                        }
                    }
                }
            }

            return supported.Count;
        }
    }
}