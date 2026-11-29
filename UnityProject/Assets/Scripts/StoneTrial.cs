using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class StoneTrial : MonoBehaviour
{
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

    [Header("Room grid")]
    [SerializeField] private Vector2Int minimumCell = Vector2Int.one;
    [SerializeField] private Vector2Int maximumCell = new Vector2Int(9, 5);
    [SerializeField] private Vector2Int playerStart;
    [SerializeField] private Vector2Int exitCell;
    [SerializeField] private Vector2Int[] blockedCells = Array.Empty<Vector2Int>();
    [SerializeField] private Stone[] stones;
    [SerializeField] private PressurePlate[] plates;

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
    [SerializeField] private TMP_Text objective;
    [SerializeField] private GameObject completionPanel;
    [SerializeField] private Button replayButton;
    [SerializeField] private Button nextTrialButton;
    [SerializeField] private string nextTrialScene;
    [SerializeField] private string menuScene = "Rakhmatulin";

    private const float StepInterval = .15f;
    private const float TravelSpeed = 11f;
    private const float StickThreshold = .4f;

    private Vector2Int playerCell;
    private Vector2Int heldDirection;
    private Vector2Int bufferedDirection;
    private float nextStepTime;
    private bool gateIsOpen;
    private bool completed;
    private bool changingScene;
    private TrialProgress progress;

    private void Start()
    {
        if (TrialProgress.TryLoad(out TrialProgress saved) && saved.level == gameObject.scene.name)
            progress = saved;

        player.sprite = progress?.hero == "female" ? femaleSprite : maleSprite;
        if (!TryRestoreRoom(progress?.room))
            RestartRoom();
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
        InputAction action = moveInput.action;
        action.performed -= OnMove;
        action.canceled -= OnMove;
        action.Disable();
    }

    private void Update()
    {
        if (changingScene)
            return;

        roomCamera.orthographicSize = Mathf.Max(minimumCameraSize, 5.85f / roomCamera.aspect);
        Keyboard keyboard = Keyboard.current;
        if (keyboard?.escapeKey.wasPressedThisFrame == true)
        {
            ReturnToMenu();
            return;
        }
        if (keyboard?.rKey.wasPressedThisFrame == true)
        {
            RestartRoom();
            return;
        }

        if (!completed)
            ReadMovement();

        float travel = TravelSpeed * Time.deltaTime;
        player.transform.position = Vector3.MoveTowards(player.transform.position, PlayerPosition(), travel);
        foreach (Stone stone in stones)
        {
            Transform visual = stone.renderer.transform;
            visual.position = Vector3.MoveTowards(visual.position, At(stone.cell), travel);
        }
    }

    public void RestartRoom()
    {
        if (changingScene)
            return;

        if (completionPanel.activeInHierarchy && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        playerCell = playerStart;
        heldDirection = Vector2Int.zero;
        bufferedDirection = Vector2Int.zero;
        nextStepTime = 0;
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

        AsyncOperation load = SceneManager.LoadSceneAsync(nextTrialScene);
        if (load == null)
            return;

        changingScene = true;
        new TrialProgress { hero = progress?.hero ?? "male", level = nextTrialScene }.Save();
    }

    private bool CanStartNextTrial() =>
        !string.IsNullOrEmpty(nextTrialScene) && Application.CanStreamedLevelBeLoaded(nextTrialScene);

    private void OnMove(InputAction.CallbackContext context)
    {
        Vector2 value = context.ReadValue<Vector2>();
        Vector2Int direction = Vector2Int.zero;
        if (value.sqrMagnitude >= StickThreshold * StickThreshold)
        {
            direction = Mathf.Abs(value.x) >= Mathf.Abs(value.y)
                ? new Vector2Int(value.x > 0 ? 1 : -1, 0)
                : new Vector2Int(0, value.y > 0 ? 1 : -1);
        }

        if (!completed && direction != Vector2Int.zero && direction != heldDirection)
            bufferedDirection = direction;
        heldDirection = direction;
    }

    private void ReadMovement()
    {
        Vector2Int direction = heldDirection;

        // Keep a tap made during the previous animation for the next step.
        if (Vector3.SqrMagnitude(player.transform.position - PlayerPosition()) > .0001f)
            return;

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
        UpdateRoomState(playPlateSound: stone != null);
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

        var stoneCells = new Vector2Int[stones.Length];
        for (int i = 0; i < stones.Length; i++)
            stoneCells[i] = stones[i].cell;

        progress.room = new TrialProgress.Room
        {
            player = playerCell,
            stones = stoneCells,
            completed = completed
        };
        progress.Save();
    }

    private bool TryRestoreRoom(TrialProgress.Room room)
    {
        if (room?.stones == null || room.stones.Length != stones.Length)
            return false;

        var occupied = new HashSet<Vector2Int>();
        foreach (Vector2Int cell in room.stones)
        {
            if (!InsideRoom(cell) || !occupied.Add(cell))
                return false;
        }

        if (room.completed)
        {
            if (room.player != exitCell || plates.Length == 0)
                return false;

            foreach (PressurePlate plate in plates)
            {
                if (!occupied.Contains(plate.cell))
                    return false;
            }
        }
        else if (!InsideRoom(room.player) || occupied.Contains(room.player))
        {
            return false;
        }

        playerCell = room.player;
        for (int i = 0; i < stones.Length; i++)
            stones[i].cell = room.stones[i];
        SnapRoomVisuals();
        if (room.completed)
            ShowCompletion();
        return true;
    }

    private void SnapRoomVisuals()
    {
        player.transform.position = PlayerPosition();
        foreach (Stone stone in stones)
            stone.renderer.transform.position = At(stone.cell);
        UpdateRoomState();
    }

    private void ShowCompletion()
    {
        completed = true;
        bool nextAvailable = nextTrialButton != null && CanStartNextTrial();
        if (nextTrialButton != null)
            nextTrialButton.gameObject.SetActive(nextAvailable);
        completionPanel.SetActive(true);
        Button firstButton = nextAvailable ? nextTrialButton : replayButton;
        EventSystem.current?.SetSelectedGameObject(firstButton.gameObject);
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

    private bool InsideRoom(Vector2Int cell) =>
        cell.x >= minimumCell.x && cell.x <= maximumCell.x &&
        cell.y >= minimumCell.y && cell.y <= maximumCell.y &&
        Array.IndexOf(blockedCells, cell) < 0;

    private Vector3 PlayerPosition() => At(playerCell) + new Vector3(0, -.32f, 0);

    private static Vector3 At(Vector2Int cell) => new Vector3(cell.x, cell.y, 0);

    private void UpdateRoomState(bool playPlateSound = false)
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

        if (playPlateSound && newlyPressed)
            GameAudio.PlayPlatePress();

        gateIsOpen = plates.Length > 0 && pressed == plates.Length;
        gate.sprite = gateIsOpen ? openGate : closedGate;
        objective.text = gateIsOpen ? "Gate open. Reach the exit."
            : plates.Length == 1 ? "Push the stone onto the plate."
            : $"Cover both plates. {pressed}/{plates.Length}";
        objective.color = gateIsOpen ? new Color32(255, 178, 117, 255) : new Color32(231, 205, 194, 255);
        player.sortingOrder = 24 - playerCell.y * 2;
        foreach (Stone stone in stones)
            stone.renderer.sortingOrder = 25 - stone.cell.y * 2;
    }
}
