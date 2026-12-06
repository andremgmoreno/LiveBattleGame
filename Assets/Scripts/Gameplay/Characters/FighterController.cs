using UnityEngine;

public class FighterController : MonoBehaviour
{
    [Header("Identity")]
    [SerializeField] private FighterSide side;

    private Vector3 initialPosition;
    private float currentPower;

    public FighterSide Side => side;
    public float CurrentPower => currentPower;

    private void Awake()
    {
        initialPosition = transform.position;
    }

    public void AddPower(float amount)
    {
        currentPower += amount;
    }

    public void ResetFighter()
    {
        currentPower = 0f;
        transform.position = initialPosition;
    }
}