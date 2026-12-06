using Unity.Netcode;
using UnityEngine;

namespace Game.Infrastructure.Net
{
    /// Ana menüye dönmeden önce ağ oturumunu kapatır ve DDOL'daki NetworkManager'ı yok eder.
    /// MainMenu sahnesi kendi taze kopyasını oluşturur, böylece her zaman tek NetworkManager kalır.
    public static class NetworkTeardown
    {
        public static void ShutdownAndDestroy()
        {
            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null) return;

            nm.Shutdown();
            Object.Destroy(nm.gameObject);
        }
    }
}