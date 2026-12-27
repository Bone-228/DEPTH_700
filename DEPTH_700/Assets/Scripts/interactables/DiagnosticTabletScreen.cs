using UnityEngine;

// Place at the centre of the tablet screen. Local +Z points into the tablet.
public sealed class DiagnosticTabletScreen : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float width = 0.22f;
    [SerializeField, Min(0.01f)] private float height = 0.132f;
    public float Width => width;
    public float Height => height;
}
