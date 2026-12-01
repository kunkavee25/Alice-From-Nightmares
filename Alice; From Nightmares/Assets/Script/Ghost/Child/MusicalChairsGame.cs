
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class MusicalChairsGame : MonoBehaviour
{
    public enum MusicEndMode
    {
        WaitForSongEnd,
        AfterSeconds
    }

    [System.Serializable]
    public class RoundMusicSetting
    {
        [Header("Music Settings")]
        public MusicEndMode musicEndMode = MusicEndMode.WaitForSongEnd;

        [Min(0.1f)]
        public float musicDuration = 15f;

        public AudioClip musicClip;

        [Header("Screen Fade Settings")]
        [Min(0f)]
        public float fadeOutDuration = 1f;

        [Min(0f)]
        public float fadeHoldDuration = 2f;

        [Min(0f)]
        public float fadeInDuration = 1f;
    }

    [Header("Player Spawn")]
    public Node[] playgroundPlayerSpawnNodes;

    [Header("Orbit Settings")]
    public float orbitRadius = 5f;
    public float orbitSpeed = 90f;
    public bool clockwise = true;

    [Header("Start Settings")]
    public float startDelay = 3f;

    [Header("Ghosts")]
    public Transform[] ghosts;

    [Header("Music")]
    public AudioSource music;

    [Header("Round Settings")]
    public RoundMusicSetting[] roundSettings;

    [Header("Default Round Settings")]
    public MusicEndMode defaultMusicEndMode = MusicEndMode.WaitForSongEnd;

    [Min(0.1f)]
    public float defaultMusicDuration = 15f;

    [Header("Default Screen Fade")]
    [Min(0f)]
    public float fadeOutDuration = 1f;

    [Min(0f)]
    public float fadeHoldDuration = 2f;

    [Min(0f)]
    public float fadeInDuration = 1f;

    [Header("Player Interaction")]
    public float reactionTime = 3f;

    [Header("Orbit Center")]
    public Transform orbitCenter;

    private TheChildSystemManager manager;

    private Transform player;
    private Rigidbody2D playerRb;
    private Animator playerAnimator;

    private bool isRunning;
    private bool isPlayingMusic;
    private bool isResolving;
    private bool waitingForInput;
    private bool hasPressedZ;
    private bool fadeSequenceFinished;

    private float reactionTimer;
    private float musicTimer;
    private float orbitAngle;

    private float currentFadeOutDuration;
    private float currentFadeHoldDuration;
    private float currentFadeInDuration;

    private int remainingGhosts;
    private int totalGhosts;

    private MusicEndMode currentMusicEndMode;

    private void Awake()
    {
        if (orbitCenter == null)
            orbitCenter = transform;
    }

    public void BeginGame(TheChildSystemManager systemManager)
    {
        manager = systemManager;

        if (manager == null)
            return;

        player = manager.Player;

        if (player == null || music == null)
        {
            Debug.LogError("MusicalChairsGame: ไม่พบ Player หรือ AudioSource");
            manager.FailGame();
            return;
        }

        if (ghosts == null || ghosts.Length == 0)
        {
            Debug.LogError("MusicalChairsGame: ไม่ได้กำหนด Ghosts");
            manager.FailGame();
            return;
        }

        playerRb = player.GetComponent<Rigidbody2D>();
        playerAnimator = player.GetComponent<Animator>();

        remainingGhosts = 0;

        foreach (Transform ghost in ghosts)
        {
            if (ghost == null)
                continue;

            ghost.gameObject.SetActive(true);

            remainingGhosts++;

            NPC_Controller npc = ghost.GetComponent<NPC_Controller>();

            if (npc != null)
                npc.enabled = false;
        }

        totalGhosts = remainingGhosts;

        if (remainingGhosts == 0)
        {
            FinishGame();
            return;
        }

        isRunning = true;
        isPlayingMusic = false;
        isResolving = false;
        waitingForInput = false;
        hasPressedZ = false;
        fadeSequenceFinished = false;

        music.Stop();
        music.loop = false;

        manager.TeleportPlayerToRandomNode(
            playgroundPlayerSpawnNodes,
            success =>
            {
                if (!success)
                {
                    manager.FailGame();
                    return;
                }

                StartCoroutine(StartGameAfterDelay());
            }
        );
    }

    private IEnumerator StartGameAfterDelay()
    {
        PauseController.SetPause(true);

        orbitAngle = 0f;

        ArrangeParticipants();

        yield return new WaitForSecondsRealtime(startDelay);

        if (!isRunning)
            yield break;

        StartRound();
    }

    private void Update()
    {
        if (!isRunning)
            return;

        if (isPlayingMusic)
        {
            bool shouldEndMusic = false;

            if (currentMusicEndMode == MusicEndMode.WaitForSongEnd)
            {
                shouldEndMusic = !music.isPlaying;
            }
            else if (currentMusicEndMode == MusicEndMode.AfterSeconds)
            {
                musicTimer -= Time.deltaTime;

                if (musicTimer <= 0f)
                    shouldEndMusic = true;
            }

            if (shouldEndMusic)
            {
                isPlayingMusic = false;

                music.Pause();

                StopAllAnimations();

                ResolveRound();
            }
        }

        if (!waitingForInput)
            return;

        if (Keyboard.current != null &&
            Keyboard.current.zKey.wasPressedThisFrame)
        {
            hasPressedZ = true;
            waitingForInput = false;

            if (fadeSequenceFinished)
                KillOneGhost();

            return;
        }

        reactionTimer -= Time.deltaTime;

        if (reactionTimer <= 0f)
        {
            waitingForInput = false;
            isRunning = false;
            manager.FailGame();
        }
    }

    private void FixedUpdate()
    {
        if (!isRunning || !isPlayingMusic)
            return;

        float direction = clockwise ? -1f : 1f;

        orbitAngle += direction * orbitSpeed * Time.fixedDeltaTime;

        MoveParticipants();
    }

    private void ArrangeParticipants()
    {
        int totalParticipants = remainingGhosts + 1;

        if (totalParticipants <= 0)
            return;

        float angleStep = 360f / totalParticipants;

        SetPlayerPosition(GetOrbitPosition(orbitAngle));

        int index = 1;

        foreach (Transform ghost in ghosts)
        {
            if (ghost == null || !ghost.gameObject.activeSelf)
                continue;

            float angle = orbitAngle + angleStep * index;

            SetGhostPosition(ghost, GetOrbitPosition(angle));

            index++;
        }
    }

    private void MoveParticipants()
    {
        int totalParticipants = remainingGhosts + 1;

        if (totalParticipants <= 0)
            return;

        float angleStep = 360f / totalParticipants;

        SetPlayerPosition(GetOrbitPosition(orbitAngle));

        UpdatePlayerAnimation(orbitAngle);

        int index = 1;

        foreach (Transform ghost in ghosts)
        {
            if (ghost == null || !ghost.gameObject.activeSelf)
                continue;

            float angle = orbitAngle + angleStep * index;

            SetGhostPosition(ghost, GetOrbitPosition(angle));

            UpdateGhostAnimation(ghost, angle);

            index++;
        }
    }

    private Vector2 GetOrbitPosition(float angle)
    {
        float radians = angle * Mathf.Deg2Rad;

        Vector2 offset = new Vector2(
            Mathf.Cos(radians),
            Mathf.Sin(radians)
        ) * orbitRadius;

        return (Vector2)orbitCenter.position + offset;
    }

    private void SetPlayerPosition(Vector2 position)
    {
        if (playerRb != null)
        {
            playerRb.position = position;
            playerRb.linearVelocity = Vector2.zero;
        }
        else if (player != null)
        {
            player.position = position;
        }
    }

    private void SetGhostPosition(Transform ghost, Vector2 position)
    {
        Rigidbody2D rb = ghost.GetComponent<Rigidbody2D>();

        if (rb != null)
        {
            rb.MovePosition(position);
            rb.linearVelocity = Vector2.zero;
        }
        else
        {
            ghost.position = position;
        }
    }

    private Vector2 GetWalkingDirection(float angle)
    {
        float radians = angle * Mathf.Deg2Rad;

        float direction = clockwise ? -1f : 1f;

        return new Vector2(
            -Mathf.Sin(radians) * direction,
            Mathf.Cos(radians) * direction
        ).normalized;
    }

    private void UpdatePlayerAnimation(float angle)
    {
        if (playerAnimator == null)
            return;

        Vector2 direction = GetWalkingDirection(angle);

        playerAnimator.SetFloat("InputX", direction.x);
        playerAnimator.SetFloat("InputY", direction.y);

        playerAnimator.SetFloat("LastInputX", direction.x);
        playerAnimator.SetFloat("LastInputY", direction.y);

        playerAnimator.SetBool("IsWalking", true);
    }

    private void UpdateGhostAnimation(Transform ghost, float angle)
    {
        Animator animator = ghost.GetComponentInChildren<Animator>();

        if (animator == null)
            return;

        Vector2 direction = GetWalkingDirection(angle);

        animator.SetFloat("InputX", direction.x);
        animator.SetFloat("InputY", direction.y);

        animator.SetFloat("LastInputX", direction.x);
        animator.SetFloat("LastInputY", direction.y);

        animator.SetBool("IsWalking", true);
    }

    private void StopAllAnimations()
    {
        if (playerAnimator != null)
            playerAnimator.SetBool("IsWalking", false);

        foreach (Transform ghost in ghosts)
        {
            if (ghost == null)
                continue;

            Animator animator = ghost.GetComponent<Animator>();

            if (animator != null)
                animator.SetBool("IsWalking", false);
        }
    }

    private void StartRound()
    {
        if (!isRunning)
            return;

        if (remainingGhosts <= 0)
        {
            FinishGame();
            return;
        }

        DialogueManager.Instance.ShowSubtitle("Please Z when the music stops.",4f);

        isResolving = false;
        waitingForInput = false;
        isPlayingMusic = false;
        hasPressedZ = false;
        fadeSequenceFinished = false;

        PauseController.SetPause(true);

        ArrangeParticipants();

        

        int currentRound = totalGhosts - remainingGhosts;

        RoundMusicSetting setting = GetRoundSetting(currentRound);

        currentMusicEndMode = setting.musicEndMode;

        currentFadeOutDuration = setting.fadeOutDuration;
        currentFadeHoldDuration = setting.fadeHoldDuration;
        currentFadeInDuration = setting.fadeInDuration;


        bool clipChanged = setting.musicClip != null &&
                   setting.musicClip != music.clip;

        if (clipChanged)
            music.clip = setting.musicClip;


        if (music.clip == null)
        {
            Debug.LogError("MusicalChairsGame: รอบนี้ไม่มีเพลง");
            isRunning = false;
            manager.FailGame();
            return;
        }

        if (currentMusicEndMode == MusicEndMode.AfterSeconds)
        {
            music.loop = true;
            musicTimer = setting.musicDuration;
        }
        else
        {
            music.loop = false;
        }


        if (currentRound == 0 || clipChanged ||
    currentMusicEndMode == MusicEndMode.WaitForSongEnd)
        {
            music.Play();
        }
        else
        {
            music.UnPause();
        }

        isPlayingMusic = true;


        
    }

    private RoundMusicSetting GetRoundSetting(int roundIndex)
    {
        if (roundSettings != null &&
            roundIndex >= 0 &&
            roundIndex < roundSettings.Length &&
            roundSettings[roundIndex] != null)
        {
            return roundSettings[roundIndex];
        }

        return new RoundMusicSetting
        {
            musicEndMode = defaultMusicEndMode,
            musicDuration = defaultMusicDuration,
            musicClip = null,

            fadeOutDuration = fadeOutDuration,
            fadeHoldDuration = fadeHoldDuration,
            fadeInDuration = fadeInDuration
        };
    }

    private void ResolveRound()
    {
        if (isResolving || !isRunning)
            return;

        isResolving = true;

        PauseController.SetPause(true);

        if (playerRb != null)
            playerRb.linearVelocity = Vector2.zero;

        StopAllAnimations();

        reactionTimer = reactionTime;

        waitingForInput = true;
        hasPressedZ = false;
        fadeSequenceFinished = false;

        StartCoroutine(ScreenFadeSequence());
    }

    private IEnumerator ScreenFadeSequence()
    {
        if (ScreenFader.instance == null)
        {
            fadeSequenceFinished = true;

            if (hasPressedZ)
                KillOneGhost();

            yield break;
        }

        var fadeOutTask = ScreenFader.instance.FadeOut(currentFadeOutDuration);

        while (!fadeOutTask.IsCompleted)
            yield return null;

        if (!isRunning)
            yield break;

        yield return new WaitForSecondsRealtime(currentFadeHoldDuration);

        if (!isRunning)
            yield break;

        if (ScreenFader.instance != null)
        {
            var fadeInTask = ScreenFader.instance.FadeIn(currentFadeInDuration);

            while (!fadeInTask.IsCompleted)
                yield return null;
        }

        if (!isRunning)
            yield break;

        fadeSequenceFinished = true;

        if (hasPressedZ)
            KillOneGhost();
    }

    private void KillOneGhost()
    {
        if (!isRunning || !hasPressedZ || !fadeSequenceFinished)
            return;

        hasPressedZ = false;
        waitingForInput = false;

        for (int i = ghosts.Length - 1; i >= 0; i--)
        {
            if (ghosts[i] == null || !ghosts[i].gameObject.activeSelf)
                continue;

            ghosts[i].gameObject.SetActive(false);

            remainingGhosts--;

            break;
        }

        if (remainingGhosts <= 0)
        {
            FinishGame();
            return;
        }

        StartRound();
    }

    private void FinishGame()
    {
        isRunning = false;
        isPlayingMusic = false;
        waitingForInput = false;
        hasPressedZ = false;

        music.Stop();

        StopAllAnimations();

        PauseController.SetPause(false);

        if (manager != null)
            manager.CompleteMinigame(1);
    }
}
