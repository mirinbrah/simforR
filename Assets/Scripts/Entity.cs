using UnityEngine;
using TMPro;

public class Entity : MonoBehaviour
{
    public SimulationManager.EntityType Type;
    public int X;
    public int Y;
    public float Energy;
    public bool HasMoved;
    public bool IsDead; // Флаг смерти вместо магических чисел

    [SerializeField] private TextMeshPro textMesh;

    public void Setup(SimulationManager.EntityType type, int x, int y)
    {
        Type = type;
        X = x;
        Y = y;
        Energy = 1.0f;
        HasMoved = false;
        IsDead = false;
        UpdateVisuals();
    }

    public void UpdateVisuals()
    {
        transform.position = new Vector3(X, Y, 0);

        if (Type != SimulationManager.EntityType.Rabbit && textMesh != null)
        {
            textMesh.text = $"{Energy:F1}";
        }
    }
}