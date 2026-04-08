using UnityEngine;

public abstract class TensorSource : MonoBehaviour
{
    [SerializeField] protected float weight;
    public abstract Vector2 Sample(Vector2 worldPos, out float weight);
}