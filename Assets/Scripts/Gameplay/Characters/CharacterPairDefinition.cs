using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

[System.Serializable]
public class CharacterAnimationSet
{
    [Header("Animation Clips")]
    public AnimationClip idle;
    public AnimationClip punch;
    public AnimationClip attack;
    public AnimationClip strongAttack;
    public AnimationClip push;
    public AnimationClip pushStrong;
    public AnimationClip victory;
    public AnimationClip defeated;

    [Header("Team Selection")]
    public AudioClip teamSelectionVoice;

    [Header("Character Audio")]
    public List<AudioClip> punchAudio = new List<AudioClip>();
    public List<AudioClip> attackAudio = new List<AudioClip>();
    public List<AudioClip> strongAttackAudio = new List<AudioClip>();

    [Header("Fatality Audio")]
    public List<AudioClip> fatalityMovementAudio = new List<AudioClip>();
    public List<AudioClip> fatalityVoiceAudio = new List<AudioClip>();
    public List<AudioClip> fatalityExplosionAudio = new List<AudioClip>();

    [Header("Ultimate Audio")]
    public List<AudioClip> ultimateMovementAudio = new List<AudioClip>();
    public List<AudioClip> ultimateVideoAudio = new List<AudioClip>();

    [Header("Victory Audio")]
    public List<AudioClip> victoryAudio = new List<AudioClip>();
    public List<AudioClip> finalVictoryAudio = new List<AudioClip>();

    [Header("Reaction Audio")]
    public List<AudioClip> reactionAudio = new List<AudioClip>();
}

[System.Serializable]
public class CharacterSideAssets
{
    [Header("Character")]
    public string characterName;
    public string characterCommand;


    [Header("Character Icons")]
    public Sprite winningIcon;
    public Sprite losingIcon;

    [Header("Animator Controller")]
    public RuntimeAnimatorController animatorController;

    [Header("Ultimate Video")]
    public VideoClip ultimateVideo;

    [Header("Victory Video")]
    public VideoClip victoryVideo;

    [Header("Animations")]
    public CharacterAnimationSet animations;
}

[CreateAssetMenu(
    fileName = "CharacterPair",
    menuName = "Game/Character Pair"
)]
public class CharacterPairDefinition : ScriptableObject
{
    [Header("Pair")]
    public string pairId;
    public string displayName;

    [Header("Battle Music")]
    public List<AudioClip> battleMusic =
    new List<AudioClip>();

    [Header("Pre-Battle")]
    public Sprite versusImage;
    public AudioClip versusVoice;

    [Header("Left Character")]
    public CharacterSideAssets left;

    [Header("Right Character")]
    public CharacterSideAssets right;
}