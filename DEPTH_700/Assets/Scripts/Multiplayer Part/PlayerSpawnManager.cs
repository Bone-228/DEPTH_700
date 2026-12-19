using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class PlayerSpawnManager : MonoBehaviour
{
    public Transform[] spawnPoints;
    private readonly System.Collections.Generic.HashSet<ulong> spawnRequestsStarted =
        new System.Collections.Generic.HashSet<ulong>();

    private void Start()
    {
        if (NetworkManager.Singleton == null)
        {
            Debug.LogError("NetworkManager was not found!");
            return;
        }

        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;

        // Also handle clients that connected before this scene object subscribed.
        if (NetworkManager.Singleton.IsListening)
        {
            foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
                OnClientConnected(clientId);
        }
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        }
    }

    private void OnClientConnected(ulong clientId)
    {
        if (!spawnRequestsStarted.Add(clientId))
            return;

        Debug.Log($"Player connected! Client ID: {clientId}");

        StartCoroutine(SpawnPlayerWhenReady(clientId));
    }

    private System.Collections.IEnumerator SpawnPlayerWhenReady(ulong clientId)
    {
        while (true)
        {
            if (NetworkManager.Singleton == null)
                yield break;

            if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(
                    clientId,
                    out NetworkClient client))
            {
                yield return null;
                continue;
            }

            if (client.PlayerObject != null && client.PlayerObject.IsSpawned)
                break;

            yield return null;
        }

        NetworkObject playerObject =
            NetworkManager.Singleton.ConnectedClients[clientId].PlayerObject;

        if (playerObject == null)
        {
            Debug.LogError(
                $"PlayerObject not found for Client ID {clientId}"
            );

            yield break;
        }

        // Работаем только со своим Player
        if (!playerObject.IsOwner)
            yield break;

        Transform spawnPoint = GetSpawnPoint(clientId);

        if (spawnPoint == null)
            yield break;

        NetworkTransform networkTransform = playerObject.GetComponent<NetworkTransform>();
        if (networkTransform == null)
        {
            Debug.LogError("PlayerSpawnManager: Player needs a NetworkTransform component.", playerObject);
            yield break;
        }

        // Keep the physics body and network transform at the same spawn pose.
        Rigidbody body = playerObject.GetComponent<Rigidbody>();
        if (body != null)
        {
            body.position = spawnPoint.position;
            body.rotation = spawnPoint.rotation;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        // Use NGO's teleport so its network state doesn't restore the origin position.
        networkTransform.Teleport(
            spawnPoint.position,
            spawnPoint.rotation,
            playerObject.transform.localScale
        );
        Physics.SyncTransforms();

        Debug.Log(
            $"LOCAL Player {clientId} spawned at " +
            $"{spawnPoint.name} | " +
            $"Position: {spawnPoint.position}"
        );
    }

    private Transform GetSpawnPoint(ulong clientId)
    {
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogError("No spawn points assigned!");
            return null;
        }

        int index = (int)clientId % spawnPoints.Length;

        return spawnPoints[index];
    }
}
