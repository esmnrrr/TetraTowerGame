using System.Collections.Generic;
using UnityEngine;

namespace Game.Application.UseCases
{
    /// Parçanın şu an hangi collider'lara değdiğini tutar.
    public class PieceContactTracker : MonoBehaviour
    {
        private readonly HashSet<Collider> contacts = new HashSet<Collider>();
        public IReadOnlyCollection<Collider> Contacts => contacts;

        private void OnCollisionEnter(Collision c) { contacts.Add(c.collider); }
        private void OnCollisionExit(Collision c)  { contacts.Remove(c.collider); }
    }
}