using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioEngine : MonoBehaviour
{
    // =========================================================
    // AUDIO SOURCES
    // =========================================================

    [Header("Pre-Battle")]
    [SerializeField]
    private AudioClip startBattleAudio;

    [Header("Start Battle Voice")]
    [SerializeField]
    private List<AudioClip> startBattleVoices =
    new List<AudioClip>();

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource voiceSource;
    [SerializeField] private AudioSource specialSource;


    // =========================================================
    // GIFT SFX
    // =========================================================

    [Header("Gift")]
    [SerializeField] private AudioClip giftPopTeamLeft;
    [SerializeField] private AudioClip giftPopTeamRight;

    // =========================================================
    // TEAM SELECTION
    // =========================================================

    [Header("Team Selection")]
    [SerializeField] private AudioClip teamSelectionLeft;
    [SerializeField] private AudioClip teamSelectionRight;

    // =========================================================
    // FOLLOW / HEART ME
    // =========================================================

    [Header("Follow")]
    [SerializeField] private AudioClip followIntro;
    [SerializeField] private AudioClip followVoice;

    [Header("Heart Me")]
    [SerializeField] private AudioClip heartMeIntro;
    [SerializeField] private AudioClip heartMeVoice;


    // =========================================================
    // ROUND / VICTORY
    // =========================================================

    [Header("Round")]
    [SerializeField] private AudioClip battleStart;

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)]
    private float musicVolume = 0.15f;

    [SerializeField, Range(0f, 1f)]
    private float sfxVolume = 0.30f;

    [SerializeField, Range(0f, 1f)]
    private float voiceVolume = 0.6f;

    [SerializeField, Range(0f, 1f)]
    private float specialVolume = 0.8f;

    private Coroutine musicFadeCoroutine;
    // =========================================================
    // MUSIC
    // =========================================================
    private void Awake()
    {
        if (musicSource != null)
            musicSource.volume = musicVolume;

        if (sfxSource != null)
            sfxSource.volume = sfxVolume;

        if (voiceSource != null)
            voiceSource.volume = voiceVolume;

        if (specialSource != null)
            specialSource.volume = specialVolume;
    }

    public void FadeMusicOut(float duration = 0.5f)
    {
        if (musicSource == null)
            return;

        StartMusicFade(
            0f,
            duration
        );
    }

    public void PlayStartBattleVoice()
    {
        StartCoroutine(
            PlayStartBattleVoiceDelayed()
        );
    }

    private IEnumerator PlayStartBattleVoiceDelayed()
    {
        yield return new WaitForSeconds(1f);

        if (voiceSource == null)
            yield break;

        if (startBattleVoices == null ||
            startBattleVoices.Count == 0)
            yield break;

        List<AudioClip> validVoices =
            startBattleVoices.FindAll(
                x => x != null
            );

        if (validVoices.Count == 0)
            yield break;

        AudioClip randomVoice =
            validVoices[
                UnityEngine.Random.Range(
                    0,
                    validVoices.Count
                )
            ];

        voiceSource.PlayOneShot(
            randomVoice
        );

        Debug.Log(
            $"AUDIO ENGINE → START BATTLE VOICE → {randomVoice.name}"
        );
    }
    public void PlayBattleMusic(
    List<AudioClip> playlist)
    {
        if (musicSource == null)
        {
            Debug.LogWarning(
                "AUDIO ENGINE → Music Source is not assigned."
            );

            return;
        }

        if (playlist == null ||
            playlist.Count == 0)
        {
            Debug.LogWarning(
                "AUDIO ENGINE → Battle music playlist is empty."
            );

            return;
        }

        StopBattleMusic();

        battleMusicCoroutine =
            StartCoroutine(
                BattleMusicSequence(playlist)
            );
    }
    private Coroutine battleMusicCoroutine;

    private IEnumerator BattleMusicSequence(
    List<AudioClip> playlist)
    {
        while (true)
        {
            // =====================================================
            // CRIA UMA CÓPIA DA PLAYLIST
            // =====================================================

            List<AudioClip> shuffledPlaylist =
                new List<AudioClip>(playlist);

            // Remove entradas nulas
            shuffledPlaylist.RemoveAll(
                clip => clip == null
            );

            if (shuffledPlaylist.Count == 0)
            {
                Debug.LogWarning(
                    "AUDIO ENGINE → Battle music playlist has no valid clips."
                );

                yield break;
            }

            // =====================================================
            // EMBARALHA A ORDEM
            // =====================================================

            for (int i = shuffledPlaylist.Count - 1;
                 i > 0;
                 i--)
            {
                int randomIndex =
                    UnityEngine.Random.Range(0, i + 1);

                AudioClip temp =
                    shuffledPlaylist[i];

                shuffledPlaylist[i] =
                    shuffledPlaylist[randomIndex];

                shuffledPlaylist[randomIndex] =
                    temp;
            }

            // =====================================================
            // TOCA TODAS AS MÚSICAS UMA VEZ
            // =====================================================

            foreach (AudioClip clip in shuffledPlaylist)
            {
                if (clip == null)
                    continue;

                musicSource.clip = clip;
                musicSource.loop = false;
                musicSource.Play();

                Debug.Log(
                    $"AUDIO ENGINE → BATTLE MUSIC → {clip.name}"
                );

                yield return new WaitForSeconds(
                    clip.length
                );
            }

            // =====================================================
            // TERMINOU TODA A LISTA
            // VOLTA AO WHILE E EMBARALHA NOVAMENTE
            // =====================================================
        }
    }
    public void StopBattleMusic()
    {
        if (battleMusicCoroutine != null)
        {
            StopCoroutine(
                battleMusicCoroutine
            );

            battleMusicCoroutine = null;
        }

        if (musicSource != null)
        {
            musicSource.Stop();
            musicSource.clip = null;
        }

        Debug.Log(
            "AUDIO ENGINE → BATTLE MUSIC STOPPED"
        );
    }
    public void PlayStartBattleAudio()
    {
        if (startBattleAudio == null)
        {
            Debug.LogWarning(
                "AUDIO ENGINE → Start Battle Audio is not assigned."
            );

            return;
        }

        PlaySFX(startBattleAudio);

        Debug.Log(
            "AUDIO ENGINE → START BATTLE AUDIO"
        );
    }
    public void FadeMusicIn(float duration = 0.5f)
    {
        if (musicSource == null)
            return;

        StartMusicFade(
            musicVolume,
            duration
        );
    }
    private void StartMusicFade(
    float targetVolume,
    float duration)
    {
        if (musicFadeCoroutine != null)
        {
            StopCoroutine(
                musicFadeCoroutine
            );
        }

        musicFadeCoroutine =
            StartCoroutine(
                FadeMusic(
                    targetVolume,
                    duration
                )
            );
    }
    private IEnumerator FadeMusic(
    float targetVolume,
    float duration)
    {
        float startVolume =
            musicSource.volume;

        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;

            float t =
                Mathf.Clamp01(
                    time / duration
                );

            musicSource.volume =
                Mathf.Lerp(
                    startVolume,
                    targetVolume,
                    t
                );

            yield return null;
        }

        musicSource.volume =
            targetVolume;

        musicFadeCoroutine = null;
    }
    public void StopMusic()
    {
        StopBattleMusic();
    }


    // =========================================================
    // SFX
    // =========================================================

    public void PlaySFX(AudioClip clip)
    {
        if (sfxSource == null)
        {
            Debug.LogWarning(
                "AUDIO ENGINE → SFX Source is not assigned."
            );

            return;
        }

        if (clip == null)
            return;

        sfxSource.PlayOneShot(clip);

        Debug.Log(
            $"AUDIO ENGINE → SFX → {clip.name}"
        );
    }


    // =========================================================
    // VOICE
    // =========================================================

    public void PlayVoice(AudioClip clip)
    {
        if (voiceSource == null)
        {
            Debug.LogWarning(
                "AUDIO ENGINE → Voice Source is not assigned."
            );

            return;
        }

        if (clip == null)
            return;

        voiceSource.PlayOneShot(clip);

        Debug.Log(
            $"AUDIO ENGINE → VOICE → {clip.name}"
        );
    }


    // =========================================================
    // SPECIAL
    // =========================================================

    public void PlaySpecial(AudioClip clip)
    {
        if (specialSource == null)
        {
            Debug.LogWarning(
                "AUDIO ENGINE → Special Source is not assigned."
            );

            return;
        }

        if (clip == null)
            return;

        specialSource.PlayOneShot(clip);

        Debug.Log(
            $"AUDIO ENGINE → SPECIAL → {clip.name}"
        );
    }
    public void PlayBattleStart()
    {
        PlaySFX(battleStart);
    }

    // =========================================================
    // GIFT POP
    // =========================================================

    public void PlayGiftPop(FighterSide side)
    {
        AudioClip clip =
            side == FighterSide.Left
                ? giftPopTeamLeft
                : giftPopTeamRight;

        PlaySFX(clip);
    }

    // =========================================================
    // TEAM SELECTION
    // =========================================================

    public void PlayTeamSelection(
    LikeBattleEngine.Team team)
    {
        AudioClip clip = null;

        if (team == LikeBattleEngine.Team.TeamLeft)
        {
            clip = teamSelectionLeft;
        }
        else if (team == LikeBattleEngine.Team.TeamRight)
        {
            clip = teamSelectionRight;
        }

        PlaySFX(clip);
    }

    public void PlayHeartMe()
    {
        if (heartMeIntro != null)
        {
            PlaySFX(heartMeIntro);
        }

        if (heartMeVoice != null)
        {
            PlaySpecial(heartMeVoice);
        }
    }

    public void PlayFollow()
    {
        if (followIntro != null)
        {
            PlaySFX(followIntro);
        }

        if (followVoice != null)
        {
            PlaySpecial(followVoice);
        }
    }

    public void StopSFX()
    {
        if (sfxSource == null)
            return;

        sfxSource.Stop();
    }
  
}