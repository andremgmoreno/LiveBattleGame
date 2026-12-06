using UnityEngine;

public class ArenaEngine : MonoBehaviour
{
    [Header("Arena Renderers")]
    [SerializeField] private SpriteRenderer leftArena;
    [SerializeField] private SpriteRenderer rightArena;

    [Header("Arena Pairs")]
    [SerializeField] private Sprite[] leftArenas;
    [SerializeField] private Sprite[] rightArenas;

    private int currentArenaIndex = -1;

    private void Start()
    {
        ChooseRandomArena();
    }

    public void NextArena()
    {
        ChooseRandomArena();
    }

    private void ChooseRandomArena()
    {
        int pairCount = Mathf.Min(
            leftArenas.Length,
            rightArenas.Length
        );

        if (pairCount == 0)
        {
            Debug.LogWarning(
                "ARENA ENGINE → No arenas configured."
            );

            return;
        }

        int newIndex;

        // Evita repetir a arena anterior
        if (pairCount > 1)
        {
            do
            {
                newIndex = UnityEngine.Random.Range(0, pairCount);
            }
            while (newIndex == currentArenaIndex);
        }
        else
        {
            newIndex = 0;
        }

        currentArenaIndex = newIndex;

        ApplyArena(currentArenaIndex);
    }

    private void ApplyArena(int index)
    {
        if (index < 0 ||
            index >= leftArenas.Length ||
            index >= rightArenas.Length)
            return;

        if (leftArena != null)
            leftArena.sprite = leftArenas[index];

        if (rightArena != null)
            rightArena.sprite = rightArenas[index];

        Debug.Log(
            $"RANDOM ARENA → PAIR {index + 1} | " +
            $"LEFT={leftArenas[index].name} | " +
            $"RIGHT={rightArenas[index].name}"
        );
    }
}