using UnityEngine;

namespace Game.Application.UseCases
{
    /// Platform prefab'ının köküne konur. Doğunca bulunduğu map'in görünümünü kendine uygular.
    public class BoardLookApplier : MonoBehaviour
    {
        private void Start()
        {
            if (MapEnvironment.Current != null) MapEnvironment.Current.ApplyLook(gameObject);
        }
    }
}