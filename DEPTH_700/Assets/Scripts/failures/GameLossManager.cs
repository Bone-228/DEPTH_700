using Unity.Netcode;
using UnityEngine;

/// <summary>Ends the session's current round when the crew is dead or damage reaches 100%.</summary>
public sealed class GameLossManager : NetworkBehaviour
{
    public const int NoOutcome = 0;
    public const int AllPlayersDead = 1;
    public const int SubmarineDestroyed = 2;

    [SerializeField] private FailureObject[] failures;
    [SerializeField, Min(0f)] private float initialDamagePercent;
    [SerializeField, Min(0.05f)] private float checkInterval = 0.25f;

    private readonly NetworkVariable<float> damagePercent = new(
        0f,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private readonly NetworkVariable<int> gameOutcome = new(
        NoOutcome,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private float checkAccumulator;

    public float DamagePercent => damagePercent.Value;
    public int Outcome => gameOutcome.Value;
    public bool IsGameOver => gameOutcome.Value != NoOutcome;

    public override void OnNetworkSpawn()
    {
        gameOutcome.OnValueChanged += OnGameOutcomeChanged;

        if (IsServer)
        {
            damagePercent.Value = Mathf.Clamp(initialDamagePercent, 0f, 100f);
            gameOutcome.Value = NoOutcome;
        }

        if (IsGameOver)
            ApplyGameOverState();
    }

    public override void OnNetworkDespawn()
    {
        gameOutcome.OnValueChanged -= OnGameOutcomeChanged;
    }

    private void Start()
    {
        if (failures == null || failures.Length == 0)
            failures = FindObjectsByType<FailureObject>(FindObjectsSortMode.None);
    }

    private void Update()
    {
        if (!IsSpawned || !IsServer || IsGameOver)
            return;

        checkAccumulator += Time.deltaTime;
        if (checkAccumulator < checkInterval)
            return;

        float elapsed = checkAccumulator;
        checkAccumulator = 0f;

        if (AreAllConnectedPlayersDead())
        {
            EndGame(AllPlayersDead);
            return;
        }

        if (damagePercent.Value >= 100f)
        {
            EndGame(SubmarineDestroyed);
            return;
        }

        float combinedDamageRate = 0f;
        foreach (FailureObject failure in failures)
        {
            if (failure != null && failure.IsSpawned && failure.IsBroken)
                combinedDamageRate += failure.DamagePerSecond;
        }

        if (combinedDamageRate <= 0f)
            return;

        damagePercent.Value = Mathf.Clamp(
            damagePercent.Value + combinedDamageRate * elapsed,
            0f,
            100f
        );

        if (damagePercent.Value >= 100f)
            EndGame(SubmarineDestroyed);
    }

    private bool AreAllConnectedPlayersDead()
    {
        if (NetworkManager == null || NetworkManager.ConnectedClientsList.Count == 0)
            return false;

        foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
        {
            if (client.PlayerObject == null)
                return false;

            PlayerFloodDeath deathState = client.PlayerObject.GetComponent<PlayerFloodDeath>();
            if (deathState == null || !deathState.IsDead)
                return false;
        }

        return true;
    }

    private void EndGame(int outcome)
    {
        if (!IsServer || IsGameOver)
            return;

        gameOutcome.Value = outcome;
        ApplyGameOverState();
        Debug.Log(outcome == AllPlayersDead
            ? "Game over: all players are dead."
            : "Game over: submarine damage reached 100%.", this);
    }

    private void OnGameOutcomeChanged(int previousValue, int newValue)
    {
        if (newValue != NoOutcome)
            ApplyGameOverState();
    }

    private void ApplyGameOverState()
    {
        if (NetworkManager == null)
            return;

        foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
        {
            NetworkObject playerObject = client.PlayerObject;
            if (playerObject == null)
                continue;

            PlayerMovement movement = playerObject.GetComponent<PlayerMovement>();
            if (movement != null)
                movement.enabled = false;

            PlayerInteraction interaction = playerObject.GetComponent<PlayerInteraction>();
            if (interaction != null)
                interaction.enabled = false;

            Rigidbody body = playerObject.GetComponent<Rigidbody>();
            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = true;
            }
        }
    }
}
