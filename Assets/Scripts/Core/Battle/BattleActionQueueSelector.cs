using System;
using System.Collections.Generic;

/// <summary>
/// Selects and removes the highest-priority action while preserving queue order.
/// Equal-priority actions keep their original FIFO order.
/// </summary>
public static class BattleActionQueueSelector
{
    public static BattleAction TakeNext(
        Queue<BattleAction> queue,
        Func<BattleAction, int> getPriority)
    {
        if (queue == null || queue.Count == 0 || getPriority == null)
            return null;

        BattleAction selectedAction = null;
        int selectedPriority = -1;

        foreach (BattleAction action in queue)
        {
            int priority = getPriority(action);

            if (priority > selectedPriority)
            {
                selectedAction = action;
                selectedPriority = priority;
            }
        }

        if (selectedAction == null)
            return null;

        int originalCount = queue.Count;
        bool removedSelectedAction = false;

        for (int i = 0; i < originalCount; i++)
        {
            BattleAction action = queue.Dequeue();

            if (!removedSelectedAction && action == selectedAction)
            {
                removedSelectedAction = true;
                continue;
            }

            queue.Enqueue(action);
        }

        return selectedAction;
    }
}
