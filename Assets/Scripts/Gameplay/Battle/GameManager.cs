using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] private BattleController battleController;

    private void Awake()
    {
        if (battleController == null)
        {
            Debug.LogError("BattleController is not assigned.");
        }
    }
}