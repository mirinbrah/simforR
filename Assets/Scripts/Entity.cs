using UnityEngine;
using TMPro;

public class Entity : MonoBehaviour
{
    public SimulationManager.EntityType Type;
    [HideInInspector] public int X;
    [HideInInspector] public int Y;
    [HideInInspector] public float Energy;
    [HideInInspector] public bool HasMoved;

    [SerializeField] private TextMeshPro textMesh;

    public void Setup(SimulationManager.EntityType type, int x, int y)
    {
        Type = type;
        X = x;
        Y = y;
        Energy = 1.0f;
        HasMoved = false;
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