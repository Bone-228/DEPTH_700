using Unity.Netcode;
using UnityEngine;

/// <summary>Server-owned dead state applied when a player remains in a lethal flood.</summary>
public sealed class PlayerFloodDeath : NetworkBehaviour
{
    private readonly NetworkVariable<bool> isDead = new(
        false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private PlayerMovement movement;
    private PlayerInteraction interaction;
    private Rigidbody body;

    public bool IsDead => isDead.Value;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        interaction = GetComponent<PlayerInteraction>();
        body = GetComponent<Rigidbody>();
    }

    public override void OnNetworkSpawn()
    {
        isDead.OnValueChanged += OnDeadChanged;
        ApplyDeadState(isDead.Value);
    }

    public override void OnNetworkDespawn()
    {
        isDead.OnValueChanged -= OnDeadChanged;
    }

    public void KillOnServer()
    {
        if (!IsServer || isDead.Value)
            return;

        isDead.Value = true;
        Debug.Log($"Player {OwnerClientId} died in a flooded section.", this);
    }

    private void OnDeadChanged(bool previousValue, bool newValue)
    {
        ApplyDeadState(newValue);
    }

    private void ApplyDeadState(bool dead)
    {
        if (movement != null)
            movement.enabled = !dead;

        if (interaction != null)
            interaction.enabled = !dead;

        if (dead && body != null)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
        }
    }
}
