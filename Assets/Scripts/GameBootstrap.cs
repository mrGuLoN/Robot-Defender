using UnityEngine;

public static class GameBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        var player = Object.FindFirstObjectByType<PLayerController>();
        if (player == null)
            return;

        if (Object.FindFirstObjectByType<CurrencySystem>() == null)
        {
            var hud = new GameObject("CurrencyHUD");
            hud.AddComponent<CurrencySystem>();
        }

        if (player.GetComponent<PlayerHealth>() == null)
            player.gameObject.AddComponent<PlayerHealth>();

        if (player.GetComponent<AbilityController>() == null)
            player.gameObject.AddComponent<AbilityController>();

        Debug.Log("[GameBootstrap] Системы стрельбы, валюты, HP и способностей инициализированы.");
    }
}