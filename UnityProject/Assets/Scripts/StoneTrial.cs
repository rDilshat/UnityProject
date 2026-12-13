using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class StoneTrial : MonoBehaviour
{
    private enum Facing { Side, Back, Front }

    [Serializable]
    private sealed class Stone
    {
        public Vector2Int start;
        public SpriteRenderer renderer;

        [NonSerialized] public Vector2Int cell;
    }

    [Serializable]
    private sealed class PressurePlate
    {
        public Vector2Int cell;
        public SpriteRenderer renderer;
    }

    [Serializable]
    private sealed class SpikeTile
    {
        public Vector2Int cell;
        public SpriteRenderer renderer;
        public bool raisedOnAlternateTurn;
        public bool reversedCircuit;
    }

    [Serializable]
    private sealed class Detour
    {
        public PressurePlate spikeControl;
        public PressurePlate switchPlate;
        public Vector2Int gateCell;
        public SpriteRenderer gate;
        public bool gateRequiresWeight;
        public bool switchesSpikeCircuits;
    }

    [Header("Room grid")]
    [SerializeField] private Vector2Int minimumCell = Vector2Int.one;
    [SerializeField] private Vector2Int maximumCell = new Vector2Int(9, 5);
    [SerializeField] private Vector2Int playerStart;
    [SerializeField] private Vector2Int exitCell;
    [SerializeField] private Vector2Int[] blockedCells = Array.Empty<Vector2Int>();
    [SerializeField] private Stone[] stones;
    [SerializeField] private PressurePlate[] plates;
    [SerializeField] private int exitGateTurns;
    [SerializeField] private SpriteRenderer[] exitTurnLights = Array.Empty<SpriteRenderer>();
    [SerializeField] private string roomHint;

    [Header("Spike traps")]
    [SerializeField] private SpikeTile[] spikes = Array.Empty<SpikeTile>();
    [SerializeField] private Sprite loweredSpikes;
    [SerializeField] private Sprite raisedSpikes;

    [Header("Detour puzzle")]
    [SerializeField] private Detour detour;

    [Header("Scene references")]
    [SerializeField] private InputActionReference moveInput;
    [SerializeField] private SpriteRenderer player;
    [SerializeField] private SpriteRenderer gate;
    [SerializeField] private Sprite maleSprite;
    [SerializeField] private Sprite femaleSprite;
    [SerializeField] private Sprite inactivePlate;
    [SerializeField] private Sprite activePlate;
    [SerializeField] private Sprite closedGate;
    [SerializeField] private Sprite openGate;
    [SerializeField] private Camera roomCamera;
    [SerializeField] private float minimumCameraSize = 4.85f;
    [SerializeField] private float minimumCameraHalfWidth = 5.85f;
    [SerializeField] private RectTransform roomHeaderDivider;
    [SerializeField] private TMP_Text objective;
    [SerializeField] private GameObject completionPanel;
    [SerializeField] private Button replayButton;
    [SerializeField] private Button nextTrialButton;
    [SerializeField] private TrialFailureScreen failureScreenPrefab;
    [SerializeField] private string nextTrialScene;
    [SerializeField] private string menuScene = "Rakhmatulin";

    private const float StepInterval = .15f;
    private const float TravelSpeed = 11f;
    private const float StickThreshold = .4f;
    private const float TrapResetDelay = .65f;
    private const float FailureScreenDelay = .25f;
    private const float DetourShadowRadius = .7f;
    private const float DetourShadowBrightness = .65f;

    private Vector2Int playerCell;
    private Vector2Int heldDirection;
    private Vector2Int bufferedDirection;
    private float nextStepTime;
    private float failureScreenAt;
    private bool alternateSpikes;
    private bool detourOpen;
    private bool waitingForTurn;
    private bool gateIsOpen;
    private bool exitPlatesCovered;
    private int exitTurnsLeft;
    private bool completed;
    private int completionReadyFrame = int.MaxValue;
    private bool changingScene;
    private TrialProgress progress;
    private TrialFailureScreen failureScreen;
    private GameMenu gameMenu;
    private Sprite[] frontWalkFrames;
    private Sprite[] directionalPoses;
    private Vector2Int facingDirection = Vector2Int.down;
    private bool pushingStone;

    private bool HasDetour => detour?.gate != null;
    private bool GateRequiresWeight => HasDetour && detour.gateRequiresWeight;
    private bool SpikeControlPressed => detour?.spikeControl?.renderer != null && FindStone(detour.spikeControl.cell) != null;
    private bool SwitchesSpikeCircuits => HasDetour && detour.switchesSpikeCircuits;
    private bool CyclesSpikes => !HasDetour || SwitchesSpikeCircuits || detour.spikeControl?.renderer == null;
    private string Hero => progress?.hero ?? GameSettings.Skin;
    private bool IsFemaleHero => Hero == "female";
    private bool IsFinalTrial => gameObject.scene.name == "Level10";

    private void Awake()
    {
        if (failureScreenPrefab == null)
            return;

        failureScreen = Instantiate(failureScreenPrefab, completionPanel.transform.parent);
        failureScreen.Initialize(RestartRoom, ReturnToMenu);
    }

    private void Start()
    {
        if (TrialProgress.TryLoad(out TrialProgress saved) && saved.level == gameObject.scene.name)
            progress = saved;

        LoadPlayerSprites();
        if (!TryRestoreRoom(progress?.room))
            RestartRoom();
    }

    private void LoadPlayerSprites()
    {
        string hero = IsFemaleHero ? "woman" : "man";
        frontWalkFrames = LoadSprites($"TheFiveTrials/{hero}Walk");
        directionalPoses = LoadSprites($"TheFiveTrials/{hero}Movement");
    }

    private static Sprite[] LoadSprites(string path)
    {
        Sprite[] frames = Resources.LoadAll<Sprite>(path);
        Array.Sort(frames, (first, second) => StringComparer.Ordinal.Compare(first.name, second.name));
        return frames;
    }

    private void OnEnable()
    {
        InputAction action = moveInput.action;
        action.performed += OnMove;
        action.canceled += OnMove;
        action.Enable();
    }

    private void OnDisable()
    {
        if (gameMenu != null)
            gameMenu.Hide();

        InputAction action = moveInput.action;
        action.performed -= OnMove;
        action.canceled -= OnMove;
        action.Disable();
    }

    private void Update()
    {
        FrameRoom();
        if (changingScene || (completed && IsFinalTrial))
            return;

        Keyboard keyboard = Keyboard.current;
        if (GameMenu.BackPressed)
        {
            if (gameMenu != null && gameMenu.IsOpen)
            {
                gameMenu.Back();
            }
            else
            {
                gameMenu ??= GameMenu.Create(completionPanel.GetComponentInParent<Canvas>(true).rootCanvas.transform);
                heldDirection = Vector2Int.zero;
                bufferedDirection = Vector2Int.zero;
                waitingForTurn = false;
                gameMenu.ShowPause(Hero, ChangeSkin, RestartRoom, ReturnToMenu);
            }
            return;
        }
        if (gameMenu != null && gameMenu.BlocksGameplay)
            return;

        if (keyboard?.rKey.wasPressedThisFrame == true ||
            (failureScreen != null && failureScreen.IsVisible && keyboard?.spaceKey.wasPressedThisFrame == true))
        {
            RestartRoom();
            return;
        }

        if (failureScreenAt > 0 && Time.time >= failureScreenAt)
        {
            if (failureScreen == null)
                RestartRoom();
            else if (!failureScreen.IsVisible)
                failureScreen.Show(IsFemaleHero);
        }

        if (!completed && failureScreenAt == 0)
        {
            if ((exitGateTurns > 0 || (spikes.Length > 0 && CyclesSpikes)) && (keyboard?.spaceKey.wasPressedThisFrame == true ||
                Gamepad.current?.buttonSouth.wasPressedThisFrame == true))
                waitingForTurn = true;

            ReadMovement();
        }

        float travel = TravelSpeed * Time.deltaTime;
        MovePlayer(travel);
        foreach (Stone stone in stones)
        {
            Transform visual = stone.renderer.transform;
            visual.position = Vector3.MoveTowards(visual.position, At(stone.cell), travel);
        }
        UpdateDetourShadow();
    }

    private void LateUpdate()
    {
        if (changingScene || !completionPanel.activeInHierarchy || Time.frameCount <= completionReadyFrame ||
            (gameMenu != null && gameMenu.BlocksGameplay) || GameMenu.BackPressed ||
            Keyboard.current?.spaceKey.wasPressedThisFrame != true)
            return;

        Button defaultButton = nextTrialButton != null && nextTrialButton.isActiveAndEnabled ? nextTrialButton : replayButton;
        GameMenu.SubmitFocusedButton(completionPanel.transform, defaultButton);
    }

    private void MovePlayer(float travel)
    {
        Vector3 position = player.transform.position;
        Vector3 destination = PlayerPosition(playerCell);
        Vector3 nextPosition = Vector3.MoveTowards(position, destination, travel);
        player.transform.position = nextPosition;

        // Each accepted move covers one world unit. Sample from the start of this frame.
        float stepProgress = Mathf.Clamp01(1f - Vector3.Distance(position, destination));
        SetPlayerPose(position != nextPosition, stepProgress);
    }

    private void SetPlayerPose(bool moving, float stepProgress = 0f)
    {
        const int posesPerRow = 3;
        Facing facing = facingDirection.x != 0 ? Facing.Side : facingDirection.y > 0 ? Facing.Back : Facing.Front;
        player.flipX = facingDirection.x < 0;

        // The first two rows contain walk/idle poses. The third row contains one push pose per facing.
        if (directionalPoses.Length == 9)
        {
            if (moving && pushingStone)
            {
                player.sprite = directionalPoses[2 * posesPerRow + (int)facing];
                return;
            }

            if (facing != Facing.Front)
            {
                int column = moving ? Mathf.Min((int)(stepProgress * posesPerRow), posesPerRow - 1) : 1;
                player.sprite = directionalPoses[(int)facing * posesPerRow + column];
                return;
            }
        }

        if (moving && frontWalkFrames.Length > 0)
        {
            int frame = Mathf.Min((int)(stepProgress * frontWalkFrames.Length), frontWalkFrames.Length - 1);
            player.sprite = frontWalkFrames[frame];
        }
        else
        {
            player.sprite = IsFemaleHero ? femaleSprite : maleSprite;
        }
    }

    private void FrameRoom()
    {
        float size = Mathf.Max(minimumCameraSize, minimumCameraHalfWidth / roomCamera.aspect);
        if (roomHeaderDivider != null)
        {
            RectTransform footer = objective.rectTransform;
            float headerBottom = roomHeaderDivider.TransformPoint(0, roomHeaderDivider.rect.yMin, 0).y;
            float footerTop = footer.TransformPoint(0, footer.rect.yMax, 0).y;
            const float margin = .02f;
            float top = Mathf.Clamp(headerBottom / Screen.height - margin, .68f, 1f);
            float bottom = Mathf.Clamp(footerTop / Screen.height + margin, 0f, .32f);

            float roomTop = exitCell.y + .95f;
            float roomBottom = minimumCell.y - 1.55f;
            size = Mathf.Max(size, (roomTop - roomBottom) / (2f * (top - bottom)));
            float center = (roomTop + roomBottom) * .5f - (top + bottom - 1f) * size;
            Transform view = roomCamera.transform;
            Vector3 position = view.position;
            position.y = center;
            view.position = position;
        }
        roomCamera.orthographicSize = size;
    }

    public void RestartRoom()
    {
        if (changingScene)
            return;

        if (completed && IsFinalTrial)
        {
            if (completionPanel.activeInHierarchy)
                ReplayGame();
            return;
        }

        if (completionPanel.activeInHierarchy && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        playerCell = playerStart;
        heldDirection = Vector2Int.zero;
        bufferedDirection = Vector2Int.zero;
        nextStepTime = 0;
        failureScreenAt = 0;
        failureScreen?.Hide();
        alternateSpikes = false;
        detourOpen = false;
        exitPlatesCovered = false;
        exitTurnsLeft = 0;
        waitingForTurn = false;
        if (spikes.Length > 0)
            player.color = Color.white;
        completed = false;
        completionPanel.SetActive(false);
        foreach (Stone stone in stones)
            stone.cell = stone.start;
        SnapRoomVisuals();
    }

    public void ReturnToMenu()
    {
        if (changingScene)
            return;

        SaveProgress();
        changingScene = true;
        SceneManager.LoadScene(menuScene);
    }

    public void StartNextTrial()
    {
        if (!completed || changingScene || !CanStartNextTrial())
            return;

        StartNewTrial(nextTrialScene);
    }

    private void ReplayGame()
    {
        const string firstTrial = "Level01";
        if (Application.CanStreamedLevelBeLoaded(firstTrial))
            StartNewTrial(firstTrial);
    }

    private void StartNewTrial(string scene)
    {
        AsyncOperation load = SceneManager.LoadSceneAsync(scene);
        if (load == null)
            return;

        changingScene = true;
        new TrialProgress { hero = Hero, level = scene }.Save();
    }

    private void ChangeSkin(string skin)
    {
        if (progress != null)
        {
            progress.hero = skin;
            progress.Save();
        }
        LoadPlayerSprites();
        SetPlayerPose(false);
    }

    private bool CanStartNextTrial() =>
        !string.IsNullOrEmpty(nextTrialScene) && Application.CanStreamedLevelBeLoaded(nextTrialScene);

    private void OnMove(InputAction.CallbackContext context)
    {
        if (gameMenu != null && gameMenu.BlocksGameplay)
            return;

        Vector2 value = context.ReadValue<Vector2>();
        Vector2Int direction = Vector2Int.zero;
        if (value.sqrMagnitude >= StickThreshold * StickThreshold)
        {
            direction = Mathf.Abs(value.x) >= Mathf.Abs(value.y)
                ? new Vector2Int(value.x > 0 ? 1 : -1, 0)
                : new Vector2Int(0, value.y > 0 ? 1 : -1);
        }

        if (!completed && failureScreenAt == 0 && direction != Vector2Int.zero && direction != heldDirection)
            bufferedDirection = direction;
        heldDirection = direction;
    }

    private void ReadMovement()
    {
        Vector2Int direction = heldDirection;

        // Keep a tap made during the previous animation for the next step.
        if (Vector3.SqrMagnitude(player.transform.position - PlayerPosition(playerCell)) > .0001f)
            return;

        if (waitingForTurn)
        {
            waitingForTurn = false;
            bufferedDirection = Vector2Int.zero;
            nextStepTime = Time.time + StepInterval;
            FinishTurn();
            return;
        }

        if (bufferedDirection != Vector2Int.zero)
        {
            direction = bufferedDirection;
            bufferedDirection = Vector2Int.zero;
        }
        else if (direction == Vector2Int.zero || Time.time < nextStepTime)
        {
            return;
        }

        nextStepTime = Time.time + StepInterval;
        TryStep(direction);
    }

    private void TryStep(Vector2Int direction)
    {
        Vector2Int nextCell = playerCell + direction;
        if (nextCell == exitCell && gateIsOpen)
        {
            playerCell = nextCell;
            facingDirection = direction;
            pushingStone = false;
            UpdatePlayerSorting();
            ShowCompletion();
            return;
        }

        if (!InsideRoom(nextCell))
            return;

        Stone stone = FindStone(nextCell);
        if (stone != null)
        {
            Vector2Int destination = stone.cell + direction;
            if (!InsideRoom(destination) || FindStone(destination) != null)
                return;

            stone.cell = destination;
        }

        playerCell = nextCell;
        facingDirection = direction;
        pushingStone = stone != null;
        if (HasDetour && !GateRequiresWeight && !detourOpen && playerCell == detour.switchPlate.cell)
        {
            detourOpen = true;
            GameAudio.PlayPlatePress();
        }
        FinishTurn(playSounds: stone != null);
    }

    private void FinishTurn(bool playSounds = false)
    {
        if (exitTurnsLeft > 0)
            exitTurnsLeft--;
        UpdateRoomState(playSounds);
        AdvanceSpikes();
    }

    private void AdvanceSpikes()
    {
        if (spikes.Length == 0)
            return;

        if (CyclesSpikes)
            alternateSpikes = !alternateSpikes;
        UpdateSpikeVisuals();
        if (!IsSpikeRaised(playerCell, alternateSpikes, SpikeControlPressed))
            return;

        player.color = new Color32(255, 121, 109, 255);
        if (failureScreen == null)
        {
            objective.color = player.color;
            objective.text = "Hit by spikes. Try again.";
        }
        failureScreenAt = Time.time + (failureScreen == null ? TrapResetDelay : FailureScreenDelay);
        GameAudio.PlayDeath(IsFemaleHero);
    }

    private bool IsSpikeRaised(Vector2Int cell, bool alternateTurn, bool controlPressed)
    {
        foreach (SpikeTile spike in spikes)
        {
            if (spike.cell == cell && SpikeIsRaised(spike, alternateTurn, controlPressed))
                return true;
        }
        return false;
    }

    private bool SpikeIsRaised(SpikeTile spike, bool alternateTurn, bool controlPressed)
    {
        if (!CyclesSpikes)
            return !controlPressed;
        return (SwitchesSpikeCircuits && spike.reversedCircuit != controlPressed) ||
            spike.raisedOnAlternateTurn == alternateTurn;
    }

    private void UpdateSpikeVisuals()
    {
        bool controlPressed = SpikeControlPressed;
        foreach (SpikeTile spike in spikes)
            spike.renderer.sprite = SpikeIsRaised(spike, alternateSpikes, controlPressed) ? raisedSpikes : loweredSpikes;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
            SaveProgress();
    }

    private void OnApplicationQuit() => SaveProgress();

    private void SaveProgress()
    {
        if (progress == null || changingScene)
            return;

        if (failureScreenAt > 0)
        {
            progress.room = null;
            progress.Save();
            return;
        }

        var stoneCells = new Vector2Int[stones.Length];
        for (int i = 0; i < stones.Length; i++)
            stoneCells[i] = stones[i].cell;

        progress.room = new TrialProgress.Room
        {
            player = playerCell,
            stones = stoneCells,
            completed = completed,
            alternateSpikes = alternateSpikes,
            detourOpen = detourOpen,
            exitTurnsLeft = exitTurnsLeft
        };
        progress.Save();
    }

    private bool TryRestoreRoom(TrialProgress.Room room)
    {
        if (room?.stones == null || room.stones.Length != stones.Length)
            return false;

        bool restoredDetour = GateRequiresWeight
            ? Array.IndexOf(room.stones, detour.switchPlate.cell) >= 0
            : HasDetour && room.detourOpen;
        var occupied = new HashSet<Vector2Int>();
        foreach (Vector2Int cell in room.stones)
        {
            // A remote plate can release while a stone is parked in the passage.
            if (!InsideRoom(cell, restoredDetour || GateRequiresWeight) || !occupied.Add(cell))
                return false;
        }

        bool platesCovered = plates.Length > 0;
        foreach (PressurePlate plate in plates)
            platesCovered &= occupied.Contains(plate.cell);

        if (room.exitTurnsLeft < 0 || room.exitTurnsLeft > exitGateTurns || (room.exitTurnsLeft > 0 && !platesCovered))
            return false;

        if (room.completed)
        {
            if (room.player != exitCell || !platesCovered || (exitGateTurns > 0 && room.exitTurnsLeft == 0) ||
                (HasDetour && !GateRequiresWeight && !restoredDetour))
                return false;

        }
        else if (!InsideRoom(room.player, restoredDetour) || occupied.Contains(room.player) ||
            IsSpikeRaised(room.player, room.alternateSpikes,
                detour?.spikeControl?.renderer != null && occupied.Contains(detour.spikeControl.cell)))
        {
            return false;
        }

        playerCell = room.player;
        alternateSpikes = room.alternateSpikes;
        detourOpen = restoredDetour;
        exitPlatesCovered = platesCovered;
        exitTurnsLeft = room.exitTurnsLeft;
        for (int i = 0; i < stones.Length; i++)
            stones[i].cell = room.stones[i];
        SnapRoomVisuals();
        if (room.completed)
            ShowCompletion();
        return true;
    }

    private void SnapRoomVisuals()
    {
        player.transform.position = PlayerPosition(playerCell);
        facingDirection = Vector2Int.down;
        pushingStone = false;
        SetPlayerPose(false);
        foreach (Stone stone in stones)
            stone.renderer.transform.position = At(stone.cell);
        UpdateDetourShadow();
        UpdateRoomState();
        UpdateSpikeVisuals();
    }

    private void ShowCompletion()
    {
        completed = true;
        if (IsFinalTrial)
        {
            SaveProgress();
            TrialEndingStory story = Resources.Load<TrialEndingStory>("TheFiveTrials/TrialEndingStory");
            if (story != null)
            {
                GameAudio.PlayEndingMusic();
                CharacterIntro ending = null;
                ending = CharacterIntro.Show(completionPanel.transform.parent, story.FramesFor(IsFemaleHero),
                    replayButton.GetComponentInChildren<TMP_Text>(true).font, replayButton.image.sprite,
                    () => ShowCompletionPanel(ending.gameObject), panelName: "EndingPanel", finalFrameHold: 2f);
                return;
            }

            Debug.LogError("The final cutscene asset is missing.", this);
        }

        ShowCompletionPanel();
    }

    private void ShowCompletionPanel(GameObject previousPanel = null)
    {
        bool nextAvailable = nextTrialButton != null && CanStartNextTrial();
        if (nextTrialButton != null)
            nextTrialButton.gameObject.SetActive(nextAvailable);
        Button firstButton = nextAvailable ? nextTrialButton : replayButton;
        if (IsFinalTrial)
        {
            StartCoroutine(RevealResults(firstButton, previousPanel));
            return;
        }

        completionPanel.SetActive(true);
        FocusCompletionButton(firstButton);
    }

    private IEnumerator RevealResults(Button firstButton, GameObject previousPanel)
    {
        const float duration = .45f;
        CanvasGroup panel = completionPanel.GetComponent<CanvasGroup>();
        panel.alpha = 0f;
        panel.interactable = false;
        completionPanel.transform.SetAsLastSibling();
        completionPanel.SetActive(true);

        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            panel.alpha = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            yield return null;
        }

        panel.alpha = 1f;
        panel.interactable = true;
        if (previousPanel != null)
            Destroy(previousPanel);
        FocusCompletionButton(firstButton);
    }

    private void FocusCompletionButton(Button button)
    {
        completionReadyFrame = Time.frameCount;
        EventSystem.current?.SetSelectedGameObject(button.gameObject);
    }

    private Stone FindStone(Vector2Int cell)
    {
        foreach (Stone stone in stones)
        {
            if (stone.cell == cell)
                return stone;
        }
        return null;
    }

    private bool InsideRoom(Vector2Int cell) => InsideRoom(cell, detourOpen);

    private bool InsideRoom(Vector2Int cell, bool bypassOpen) =>
        cell.x >= minimumCell.x && cell.x <= maximumCell.x &&
        cell.y >= minimumCell.y && cell.y <= maximumCell.y &&
        (!HasDetour || bypassOpen || cell != detour.gateCell) &&
        Array.IndexOf(blockedCells, cell) < 0;

    private void UpdateDetourShadow()
    {
        if (!HasDetour)
            return;

        if (failureScreenAt == 0)
            player.color = DetourTint(player.transform.position, PlayerPosition(detour.gateCell));
        foreach (Stone stone in stones)
            stone.renderer.color = DetourTint(stone.renderer.transform.position, At(detour.gateCell));
    }

    private Color DetourTint(Vector3 position, Vector3 shadowCenter)
    {
        if (!detourOpen)
            return Color.white;

        float distance = Vector3.Distance(position, shadowCenter);
        float brightness = Mathf.SmoothStep(DetourShadowBrightness, 1f, distance / DetourShadowRadius);
        return new Color(brightness, brightness, brightness, 1f);
    }

    private static Vector3 PlayerPosition(Vector2Int cell) => At(cell) + new Vector3(0, -.32f, 0);

    private static Vector3 At(Vector2Int cell) => new Vector3(cell.x, cell.y, 0);

    private void UpdatePlayerSorting()
    {
        int order = 24 - playerCell.y * 2;
        if (playerCell.x == exitCell.x && playerCell.y >= exitCell.y - 1)
            order = Mathf.Max(order, gate.sortingOrder + 1);
        if (HasDetour && playerCell == detour.gateCell)
            order = Mathf.Max(order, detour.gate.sortingOrder + 1);
        player.sortingOrder = order;
    }

    private void UpdateRoomState(bool playSounds = false)
    {
        int pressed = 0;
        bool newlyPressed = false;
        foreach (PressurePlate plate in plates)
        {
            bool active = FindStone(plate.cell) != null;
            newlyPressed |= active && plate.renderer.sprite != activePlate;
            plate.renderer.sprite = active ? activePlate : inactivePlate;
            if (active)
                pressed++;
        }

        if (playSounds && newlyPressed)
            GameAudio.PlayPlatePress();

        bool allCovered = plates.Length > 0 && pressed == plates.Length;
        if (exitGateTurns > 0)
        {
            if (!allCovered)
                exitTurnsLeft = 0;
            else if (!exitPlatesCovered)
                exitTurnsLeft = exitGateTurns;
        }
        exitPlatesCovered = allCovered;

        bool gateWasOpen = gateIsOpen;
        gateIsOpen = allCovered && (exitGateTurns == 0 || exitTurnsLeft > 0);
        gate.sprite = gateIsOpen ? openGate : closedGate;
        for (int i = 0; i < exitTurnLights.Length; i++)
            exitTurnLights[i].color = i < exitTurnsLeft ? new Color32(255, 210, 118, 255) : new Color32(79, 64, 84, 255);
        if (playSounds && gateIsOpen && !gateWasOpen)
            GameAudio.PlayExitGateOpen();

        if (HasDetour)
        {
            bool controlPressed = SpikeControlPressed;
            SpriteRenderer control = detour.spikeControl?.renderer;
            bool wasOpen = detourOpen;
            if (GateRequiresWeight)
                detourOpen = FindStone(detour.switchPlate.cell) != null;

            if (playSounds && ((!wasOpen && detourOpen) ||
                (controlPressed && control.sprite != activePlate)))
                GameAudio.PlayPlatePress();

            if (control != null)
                control.sprite = controlPressed ? activePlate : inactivePlate;
            detour.switchPlate.renderer.sprite = detourOpen ? activePlate : inactivePlate;
            detour.gate.sprite = detourOpen ? openGate : closedGate;
        }

        if (exitGateTurns > 0 && gateIsOpen)
            objective.text = $"Gate open. Steps left: {exitTurnsLeft}/{exitGateTurns}";
        else if (exitGateTurns > 0 && exitPlatesCovered)
            objective.text = "Gate closed. Lift the stone off the plate to reset it.";
        else if (gateIsOpen)
            objective.text = "Gate open. Reach the exit.";
        else if (!string.IsNullOrEmpty(roomHint))
            objective.text = roomHint;
        else if (GateRequiresWeight)
            objective.text = $"Blue: spikes    Amber: gate    Exit plates: {pressed}/{plates.Length}";
        else if (HasDetour)
            objective.text = detourOpen ? "Bring the stone around to the exit plate." : SpikeControlPressed
                ? "Spikes down. Find the switch across the hall." : "Hold down the blue plate to retract the spikes.";
        else if (spikes.Length > 0 && plates.Length > 0 && playerCell.y < plates[0].cell.y)
            objective.text = "Raised spikes retract on your next move.";
        else if (plates.Length == 1)
            objective.text = "Push the stone onto the plate.";
        else
            objective.text = $"Cover both plates. {pressed}/{plates.Length}";
        objective.color = gateIsOpen ? new Color32(255, 178, 117, 255) : new Color32(231, 205, 194, 255);
        UpdatePlayerSorting();
        foreach (Stone stone in stones)
            stone.renderer.sortingOrder = 25 - stone.cell.y * 2;
    }
}
