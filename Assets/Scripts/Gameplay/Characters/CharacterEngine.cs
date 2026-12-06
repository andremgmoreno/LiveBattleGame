using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

[System.Serializable]
public class CharacterPairRuntime
{
    public CharacterPairDefinition pair;

    [Header("Scene Characters")]
    public GameObject leftCharacter;
    public GameObject rightCharacter;

    [Header("Scene Animators")]
    public Animator leftAnimator;
    public Animator rightAnimator;

    [Header("Arena")]
    public float fighterOffset = 0.8f;

    [Header("Fatality")]
    public GameObject leftFatality;
    public GameObject rightFatality;
}

public class CharacterEngine : MonoBehaviour
{
    [Header("Character Pairs")]
    [SerializeField]
    private List<CharacterPairRuntime> characterPairs =
        new List<CharacterPairRuntime>();

    [Header("Character Audio")]
    [SerializeField] private AudioSource characterAudioSource;

    private List<int> availablePairIndices = new List<int>();
    private CharacterPairDefinition currentPair;
    private int currentPairIndex = -1;

    [Range(0f, 1f)]
    private float characterAudioVolume = 0.4f;

    public CharacterPairDefinition CurrentPair => currentPair;
    public bool IsInitialized => currentPair != null;

    private void Awake()
    {
        if (characterAudioSource != null)
            characterAudioSource.volume = characterAudioVolume;

        SelectFirstCharacterPair();
    }
    public IEnumerator PlayActionAudioAndWait(
    FighterSide side,
    CharacterActionType action)
    {
        if (characterAudioSource == null)
            yield break;

        if (side == FighterSide.None)
            yield break;

        CharacterAnimationSet animations =
            GetAnimations(side);

        if (animations == null)
            yield break;

        List<AudioClip> clips =
            GetAudioList(
                animations,
                action
            );

        if (clips == null || clips.Count == 0)
            yield break;

        AudioClip clip =
            clips[UnityEngine.Random.Range(0, clips.Count)];

        if (clip == null)
            yield break;

        characterAudioSource.PlayOneShot(clip);

        yield return new WaitForSeconds(
            clip.length
        );
    }
    public AudioClip GetVersusVoice()
    {
        if (currentPair == null)
            return null;

        return currentPair.versusVoice;
    }
    public void NextCharacters()
    {
        if (characterPairs == null || characterPairs.Count == 0)
        {
            Debug.LogWarning(
                "CharacterEngine → No character pairs configured."
            );

            return;
        }

        // Se não houver mais personagens disponíveis,
        // cria um novo ciclo e embaralha tudo novamente.
        if (availablePairIndices.Count == 0)
        {
            RebuildCharacterBag();
        }

        // Pega o próximo personagem da lista embaralhada.
        int newIndex = availablePairIndices[0];

        availablePairIndices.RemoveAt(0);

        currentPairIndex = newIndex;

        ApplyCurrentCharacterPair();
    }
    private void RebuildCharacterBag()
    {
        availablePairIndices.Clear();

        // Adiciona todos os personagens.
        for (int i = 0; i < characterPairs.Count; i++)
        {
            availablePairIndices.Add(i);
        }

        // Fisher-Yates shuffle.
        for (int i = availablePairIndices.Count - 1; i > 0; i--)
        {
            int randomIndex = UnityEngine.Random.Range(0, i + 1);

            int temp = availablePairIndices[i];
            availablePairIndices[i] = availablePairIndices[randomIndex];
            availablePairIndices[randomIndex] = temp;
        }

        // Evita que o primeiro personagem do novo ciclo
        // seja imediatamente igual ao último personagem.
        if (availablePairIndices.Count > 1 &&
            availablePairIndices[0] == currentPairIndex)
        {
            int swapIndex = UnityEngine.Random.Range(
                1,
                availablePairIndices.Count
            );

            int temp = availablePairIndices[0];
            availablePairIndices[0] = availablePairIndices[swapIndex];
            availablePairIndices[swapIndex] = temp;
        }

        Debug.Log(
            $"CHARACTER BAG REBUILT → {availablePairIndices.Count} characters"
        );
    }
    public float GetFighterOffset()
    {
        if (currentPairIndex < 0 ||
            currentPairIndex >= characterPairs.Count)
            return 0.8f;

        return characterPairs[currentPairIndex].fighterOffset;
    }

    private void SelectFirstCharacterPair()
    {
        if (characterPairs == null || characterPairs.Count == 0)
        {
            Debug.LogWarning(
                "CharacterEngine → No character pairs configured."
            );

            return;
        }

        RebuildCharacterBag();

        currentPairIndex = availablePairIndices[0];

        availablePairIndices.RemoveAt(0);

        ApplyCurrentCharacterPair();
    }

    private void ApplyCurrentCharacterPair()
    {
        if (currentPairIndex < 0 ||
            currentPairIndex >= characterPairs.Count)
        {
            return;
        }

        currentPair = characterPairs[currentPairIndex].pair;

        if (currentPair == null)
        {
            Debug.LogError(
                "CharacterEngine → Character pair is NULL."
            );
            return;
        }

        ApplyLeftCharacter();
        ApplyRightCharacter();
        UpdateCharacterVisibility();

        Debug.Log(
            $"CHARACTER PAIR → {currentPair.displayName} | " +
            $"LEFT={currentPair.left.characterName} | " +
            $"RIGHT={currentPair.right.characterName}"
        );
    }
    private void UpdateCharacterVisibility()
    {
        Debug.Log("=== UPDATE CHARACTER VISIBILITY ===");
        Debug.Log("CURRENT INDEX = " + currentPairIndex);

        for (int i = 0; i < characterPairs.Count; i++)
        {
            bool isCurrent = i == currentPairIndex;

            Debug.Log(
                $"PAIR {i} | CURRENT={isCurrent} | " +
                $"LEFT={characterPairs[i].leftCharacter?.name} | " +
                $"RIGHT={characterPairs[i].rightCharacter?.name}"
            );

            if (characterPairs[i].leftCharacter != null)
                characterPairs[i].leftCharacter.SetActive(isCurrent);

            if (characterPairs[i].rightCharacter != null)
                characterPairs[i].rightCharacter.SetActive(isCurrent);
        }
    }
    private void ApplyLeftCharacter()
    {
        Animator animator =
            characterPairs[currentPairIndex].leftAnimator;

        if (animator == null)
            return;

        if (currentPair?.left == null)
            return;

        RuntimeAnimatorController controller =
            currentPair.left.animatorController;

        if (controller == null)
        {
            Debug.LogWarning(
                $"CharacterEngine → No animator controller configured for LEFT character: " +
                $"{currentPair.left.characterName}"
            );

            return;
        }

        animator.runtimeAnimatorController = controller;

        animator.Rebind();
        animator.Update(0f);
    }
    public List<AudioClip> GetBattleMusic()
    {
        if (currentPair == null)
            return null;

        return currentPair.battleMusic;
    }
    public void PlayTeamSelectionVoice(FighterSide side)
    {
        if (characterAudioSource == null)
        {
            Debug.LogWarning(
                "CharacterEngine → Character Audio Source is not assigned."
            );

            return;
        }

        if (side == FighterSide.None)
            return;

        CharacterAnimationSet animations =
            GetAnimations(side);

        if (animations == null)
            return;

        if (animations.teamSelectionVoice == null)
        {
            Debug.LogWarning(
                $"CharacterEngine → No Team Selection Voice " +
                $"configured for {GetCharacterName(side)}"
            );

            return;
        }

        characterAudioSource.PlayOneShot(
            animations.teamSelectionVoice
        );

        Debug.Log(
            $"CHARACTER ENGINE → TEAM SELECTION VOICE → " +
            $"{GetCharacterName(side)} → " +
            $"{animations.teamSelectionVoice.name}"
        );
    }
    private void ApplyRightCharacter()
    {
        Animator animator =
            characterPairs[currentPairIndex].rightAnimator;

        if (animator == null)
            return;

        if (currentPair?.right == null)
            return;

        RuntimeAnimatorController controller =
            currentPair.right.animatorController;

        if (controller == null)
        {
            Debug.LogWarning(
                $"CharacterEngine → No animator controller configured for RIGHT character: " +
                $"{currentPair.right.characterName}"
            );

            return;
        }

        animator.runtimeAnimatorController = controller;

        animator.Rebind();
        animator.Update(0f);
    }

    public CharacterSideAssets GetSideAssets(FighterSide side)
    {
        if (currentPair == null)
            return null;

        return side == FighterSide.Left
            ? currentPair.left
            : currentPair.right;
    }

    public string GetCharacterName(FighterSide side)
    {
        CharacterSideAssets assets = GetSideAssets(side);

        if (assets == null)
            return string.Empty;

        return assets.characterName;
    }
    public string GetCharacterCommand(FighterSide side)
    {
        CharacterSideAssets assets = GetSideAssets(side);

        if (assets == null)
            return string.Empty;

        return assets.characterCommand;
    }
    public CharacterAnimationSet GetAnimations(FighterSide side)
    {
        CharacterSideAssets assets = GetSideAssets(side);

        if (assets == null)
            return null;

        return assets.animations;
    }
    public GameObject GetFatalityObject(FighterSide side)
    {
        if (currentPairIndex < 0 ||
            currentPairIndex >= characterPairs.Count)
            return null;

        CharacterPairRuntime runtime =
            characterPairs[currentPairIndex];

        if (runtime == null)
            return null;

        return side == FighterSide.Left
            ? runtime.leftFatality
            : runtime.rightFatality;
    }
    public FatalityController GetFatalityController(FighterSide side)
    {
        GameObject fatalityObject =
            GetFatalityObject(side);

        if (fatalityObject == null)
            return null;

        return fatalityObject.GetComponent<FatalityController>();
    }
    public void PlayActionAudio(
        FighterSide side,
        CharacterActionType action)
    {
        if (characterAudioSource == null)
        {
            Debug.LogWarning(
                "CharacterEngine → Character Audio Source is not assigned."
            );
            return;
        }

        if (side == FighterSide.None)
            return;

        CharacterAnimationSet animations =
            GetAnimations(side);

        if (animations == null)
            return;

        List<AudioClip> clips = GetAudioList(
            animations,
            action
        );

        if (clips == null || clips.Count == 0)
            return;

        AudioClip clip = clips[
            UnityEngine.Random.Range(0, clips.Count)
        ];

        if (clip != null)
            characterAudioSource.PlayOneShot(clip);
    }

    private List<AudioClip> GetAudioList(
        CharacterAnimationSet animations,
        CharacterActionType action)
    {
        switch (action)
        {
            case CharacterActionType.Punch:
                return animations.punchAudio;

            case CharacterActionType.Attack:
                return animations.attackAudio;

            case CharacterActionType.StrongAttack:
                return animations.strongAttackAudio;

            case CharacterActionType.FatalityMovement:
                return animations.fatalityMovementAudio;

            case CharacterActionType.FatalityVoice:
                return animations.fatalityVoiceAudio;

            case CharacterActionType.FatalityExplosion:
                return animations.fatalityExplosionAudio;

            case CharacterActionType.UltimateMovement:
                return animations.ultimateMovementAudio;

            case CharacterActionType.UltimateVideo:
                return animations.ultimateVideoAudio;

            case CharacterActionType.Victory:
                return animations.victoryAudio;

            case CharacterActionType.FinalVictory:
                return animations.finalVictoryAudio;

            default:
                return null;
        }
    }
    public Animator GetAnimator(FighterSide side)
    {
        if (currentPairIndex < 0 ||
            currentPairIndex >= characterPairs.Count)
            return null;

        CharacterPairRuntime runtime =
            characterPairs[currentPairIndex];

        return side == FighterSide.Left
            ? runtime.leftAnimator
            : runtime.rightAnimator;
    }

    public void PlayPunch(FighterSide side)
    {
        Animator animator = GetAnimator(side);

        if (animator != null)
            animator.SetTrigger("Punch");
    }

    public void PlayAttack(FighterSide side)
    {
        Animator animator = GetAnimator(side);

        if (animator != null)
            animator.SetTrigger("Attack");
    }
    public GameObject GetCurrentCharacter(FighterSide side)
    {
        if (currentPairIndex < 0 ||
            currentPairIndex >= characterPairs.Count)
            return null;

        CharacterPairRuntime runtime =
            characterPairs[currentPairIndex];

        if (runtime == null)
            return null;

        return side == FighterSide.Left
            ? runtime.leftCharacter
            : runtime.rightCharacter;
    }
    public Sprite GetVersusImage()
    {
        if (currentPair == null)
        {
            Debug.LogError(
                "CHARACTER ENGINE → Current Pair is NULL."
            );

            return null;
        }

        if (currentPair.versusImage == null)
        {
            Debug.LogError(
                $"CHARACTER ENGINE → No Versus Image configured " +
                $"for pair: {currentPair.displayName}"
            );

            return null;
        }

        Debug.Log(
            $"CHARACTER ENGINE → VERSUS IMAGE = " +
            $"{currentPair.versusImage.name}"
        );

        return currentPair.versusImage;
    }
    public VideoClip GetUltimateVideo(FighterSide side)
    {
        CharacterSideAssets assets = GetSideAssets(side);

        if (assets == null)
            return null;

        return assets.ultimateVideo;
    }

    public VideoClip GetVictoryVideo(FighterSide side)
    {
        CharacterSideAssets assets = GetSideAssets(side);

        if (assets == null)
            return null;

        return assets.victoryVideo;
    }
    public void PlayStrongAttack(FighterSide side)
    {
        Animator animator = GetAnimator(side);

        if (animator != null)
            animator.SetTrigger("StrongAtack");
    }
    public Sprite GetWinningIcon(FighterSide side)
    {
        CharacterSideAssets assets = GetSideAssets(side);

        if (assets == null)
            return null;

        return assets.winningIcon;
    }

    public Sprite GetLosingIcon(FighterSide side)
    {
        CharacterSideAssets assets = GetSideAssets(side);

        if (assets == null)
            return null;

        return assets.losingIcon;
    }
}

public enum CharacterActionType
{
    Punch,
    Attack,
    StrongAttack,

    FatalityMovement,
    FatalityVoice,
    FatalityExplosion,

    UltimateMovement,
    UltimateVideo,

    Victory,
    FinalVictory
}