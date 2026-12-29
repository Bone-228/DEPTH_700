using UnityEngine;
using Unity.Netcode;

public class PlayerAnimation : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private NetworkObject player;
    [SerializeField, Min(0f)] private float blendDamping = 0.08f;
    [SerializeField, Min(0f)] private float stopThreshold = 0.05f;
    [SerializeField, Min(0.01f)] private float maxAnimationSpeed = 5f;

    private Vector3 previousPosition;
    private bool hasPosition;
    private static readonly int Speed = Animator.StringToHash("speed");

    private void OnEnable()
    {
        hasPosition = false;
    }

    private void LateUpdate()
    {
        if (player == null || !player.IsSpawned || animator == null)
        {
            hasPosition = false;
            return;
        }

        Vector3 position = player.transform.position;
        if (!hasPosition)
        {
            previousPosition = position;
            hasPosition = true;
            animator.SetFloat(Speed, 0f);
            return;
        }

        Vector3 delta = position - previousPosition;
        previousPosition = position;
        delta.y = 0f;

        float speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        // Convert horizontal metres per second to the 0–1 Blend Tree range.
        float normalizedSpeed = Mathf.InverseLerp(
            stopThreshold, Mathf.Max(stopThreshold + 0.01f, maxAnimationSpeed), speed);

        if (blendDamping > 0f)
            animator.SetFloat(Speed, normalizedSpeed, blendDamping, Time.deltaTime);
        else
            animator.SetFloat(Speed, normalizedSpeed);
    }
}
