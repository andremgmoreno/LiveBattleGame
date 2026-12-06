using UnityEngine;

public class GiftReceiver : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GiftDatabase giftDatabase;
    [SerializeField] private BattleController battleController;
    [SerializeField] private GiftFloatingManager giftFloatingManager;

    // =========================================================
    // RECEIVE GIFT
    // =========================================================

    public void ReceiveGift(
    string giftId,
    string username,
    int amount)
    {
        if (string.IsNullOrWhiteSpace(giftId))
        {
            Debug.LogWarning("Gift ignored: gift ID is empty.");
            return;
        }

        if (amount <= 0)
        {
            Debug.LogWarning(
                $"Gift ignored: amount must be positive (received {amount})."
            );

            return;
        }

        if (battleController != null &&
             battleController.BattleInputLocked)
        {
            Debug.Log(
                $"GIFT IGNORED → BATTLE INPUT LOCKED → " +
                $"{giftId} → @{username}"
            );

            return;
        }

        if (giftDatabase == null)
        {
            Debug.LogError("Gift Database is not assigned.");
            return;
        }

        if (battleController == null)
        {
            Debug.LogError("Battle Controller is not assigned.");
            return;
        }

        if (!giftDatabase.TryGetGift(
            giftId,
            out GiftDefinition gift))
        {
            Debug.LogWarning(
                $"Unknown gift received: {giftId}"
            );

            return;
        }

        Debug.Log(
            $"GIFT RECEIVED | " +
            $"GIFT={gift.giftName} | " +
            $"TEAM={gift.team} | " +
            $"ACTION={gift.action} | " +
            $"POINTS={gift.points} | " +
            $"AMOUNT={amount} | " +
            $"USER=@{username}"
        );

        // ============================================
        // PAINEL DE PRESENTES
        // UMA ENTRADA PARA CADA GIFT
        // ============================================

        if (giftFloatingManager != null)
        {
            for (int i = 0; i < amount; i++)
            {
                giftFloatingManager.ShowGift(
                    gift.team,
                    gift.action,
                    username
                );
            }
        }

        // ============================================
        // BATTLE ENGINE
        // ENVIA O BATCH COM AMOUNT
        // ============================================

        SendGiftToBattle(
            gift,
            username,
            amount
        );
    }


    // =========================================================
    // SEND TO BATTLE
    // =========================================================

    private void SendGiftToBattle(
    GiftDefinition gift,
    string username,
    int amount)
    {
        GiftEvent giftEvent = new GiftEvent(
            gift.giftId,
            gift.team.ToString(),
            gift.points,
            username,
            amount
        );

        battleController.ReceiveGiftEvent(
            giftEvent
        );
    }
}
