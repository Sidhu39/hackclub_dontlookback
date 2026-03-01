using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class ClickToMoveRooms : MonoBehaviour
{
    [Header("References")]
    public Camera mainCam;
    public Transform viewPivot;
    public RoomGridGenerator gridGen;
    public MonsterMovementController monsterController;
    
    // In ClickToMoveRooms.cs fields:
    [Header("Flashlight")]
    public Light flashlightLight;
    public float lookBackRotateSpeed = 1800f; // deg/sec for head turn

    [Header("State")]
    public RoomNode currentRoom;
    public RoomDirection startingFacing = RoomDirection.North;

    [Header("Layers")]
    [FormerlySerializedAs("roomLayer")]
    public LayerMask doorwayLayer = 1;
    public float maxRayDistance = 100f;

    [Header("Movement")]
    public float moveSpeed = 3f;
    public float arriveDistance = 0.05f;
    public bool IsLookingBack() => isLookingBack;
    public bool allowMovementWhileLookingBack = false;
    public bool rotateToMovementDirection = true;
    public float turnBeforeMoveAngleTolerance = 2f;
    public Vector3 roomCenterCameraOffset = new Vector3(5.2f, 42.4f, -47.9f);
    public bool wrapAtMapEdges = true;

    [Header("Look")]
    [Range(0f, 89f)]
    public float maxPanAngle = 35f;
    public float panFollowSpeed = 220f;
    public float bodyRotateSpeed = 540f;

    [Header("Swipe Look Back")]
    [Range(0f, 1f)]
    public float swipeStartViewportYMax = 0.35f;
    public float swipePixelsThreshold = 70f;

    [Header("Edge Wrap Fade")]
    public float fadeOutSeconds = 0.25f;
    public float fadeInSeconds = 0.25f;
    public Color fadeColor = Color.black;
    public int fadeSortOrder = 1000;

    private Quaternion baseViewLocalRotation = Quaternion.identity;
    private float currentPanAngle;
    private bool isLookingBack;

    private bool isMoving;
    private bool isTurningForMove;
    private Vector3 targetPosition;
    private readonly List<Vector3> movePath = new List<Vector3>(2);
    private int movePathIndex;

    private RoomNode pendingRoom;
    private MoveDirection pendingMoveDirection;
    private bool pendingEdgeWrap;
    private Vector3 pendingTeleportPosition;
    private Vector3 pendingPostTeleportTarget;
    private bool teleportTransitionRunning;
    private Coroutine teleportTransitionRoutine;

    private RoomDirection facingDirection;

    private bool swipeTracking;
    private bool pressStartedInSwipeZone;
    private Vector2 swipeStartMousePos;

    private Canvas fadeCanvas;

    void Start()
    {
        if (!Initialize())
        {
            enabled = false;
            return;
        }

        facingDirection = startingFacing;
        EnsureFadeOverlay();
        SnapToCurrentRoomCenter();
        ApplyBodyRotation(instant: true);
        ApplyViewRotation();
    }
    private Image fadeImage;

    void Update()
    {
        if (mainCam == null || currentRoom == null)
        {
            return;
        }

        HandleSwipeLookBackInput();
        UpdatePan();
        HandleMoveClick();
        ApplyBodyRotation(instant: false);
        UpdateMovement();
        ApplyViewRotation();
    }

    bool Initialize()
    {
        if (gridGen == null)
        {
            gridGen = FindObjectOfType<RoomGridGenerator>();
        }

        if (mainCam == null)
        {
            mainCam = Camera.main;
        }

        if (viewPivot == null && mainCam != null)
        {
            viewPivot = mainCam.transform;
        }

        if (monsterController == null)
        {
            monsterController = FindObjectOfType<MonsterMovementController>();
        }

        if (viewPivot != null)
        {
            baseViewLocalRotation = viewPivot.localRotation;
        }

        if (gridGen == null)
        {
            Debug.LogError("ClickToMoveRooms: RoomGridGenerator reference is missing.", this);
            return false;
        }

        if (gridGen.rooms == null || gridGen.rooms.Length == 0)
        {
            gridGen.GenerateGrid();
        }

        if (gridGen.rooms == null || gridGen.rooms.Length == 0)
        {
            Debug.LogError("ClickToMoveRooms: Grid was not generated.", this);
            return false;
        }

        currentRoom = gridGen.rooms[0, 0];
        if (currentRoom == null)
        {
            Debug.LogError("ClickToMoveRooms: Current room is null.", this);
            return false;
        }

        if (mainCam == null)
        {
            Debug.LogError("ClickToMoveRooms: Main camera is missing.", this);
            return false;
        }

        if (viewPivot == null)
        {
            Debug.LogError("ClickToMoveRooms: View pivot is missing.", this);
            return false;
        }

        return true;
    }
    public void SetLookingBack(bool lookBack)
    {
        if (isLookingBack == lookBack) return;

        isLookingBack = lookBack;
        currentPanAngle = 0f;

        // Turn flashlight OFF when starting to look behind, ON when returning
        if (flashlightLight != null)
            flashlightLight.enabled = !lookBack;
    }


    void OnDisable()
    {
        if (teleportTransitionRoutine != null)
        {
            StopCoroutine(teleportTransitionRoutine);
            teleportTransitionRoutine = null;
        }

        teleportTransitionRunning = false;
        if (fadeImage != null)
        {
            Color color = fadeImage.color;
            color.a = 0f;
            fadeImage.color = color;
        }
    }

    void SnapToCurrentRoomCenter()
    {
        if (!TryGetRoomCenter(currentRoom, out Vector3 center))
        {
            return;
        }

        transform.position = center + GetDirectionalCenterOffset(facingDirection);
    }

    void HandleSwipeLookBackInput()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            return;
        }

        if (mouse.leftButton.wasPressedThisFrame)
        {
            Vector2 pointer = mouse.position.ReadValue();
            pressStartedInSwipeZone = pointer.y <= Screen.height * swipeStartViewportYMax;
            swipeTracking = pressStartedInSwipeZone;
            swipeStartMousePos = pointer;
        }

        if (swipeTracking && mouse.leftButton.isPressed)
        {
            Vector2 swipeDelta = mouse.position.ReadValue() - swipeStartMousePos;
            if (swipeDelta.y <= -swipePixelsThreshold)
            {
                SetLookingBack(true);
                swipeTracking = false;
                monsterController?.NotifyPlayerActive();
            }
            else if (swipeDelta.y >= swipePixelsThreshold)
            {
                SetLookingBack(false);
                swipeTracking = false;
                monsterController?.NotifyPlayerActive();
            }
        }

        if (mouse.leftButton.wasReleasedThisFrame)
        {
            swipeTracking = false;
            pressStartedInSwipeZone = false;
        }
    }

    void UpdatePan()
    {
        if (isLookingBack)
        {
            currentPanAngle = 0f;
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            return;
        }

        float safeWidth = Mathf.Max(Screen.width, 1);
        float normalizedX = Mathf.Clamp01(mouse.position.ReadValue().x / safeWidth);
        float desiredPan = Mathf.Lerp(-maxPanAngle, maxPanAngle, normalizedX);

        currentPanAngle = Mathf.MoveTowards(
            currentPanAngle,
            desiredPan,
            panFollowSpeed * Time.deltaTime
        );
    }

    void HandleMoveClick()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
        {
            return;
        }

        if (pressStartedInSwipeZone || swipeTracking || isMoving)
        {
            return;
        }

        if (isLookingBack && !allowMovementWhileLookingBack)
        {
            return;
        }

        Ray ray = mainCam.ScreenPointToRay(mouse.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit, maxRayDistance, doorwayLayer))
        {
            return;
        }

        RoomDoorway doorway = hit.collider.GetComponentInParent<RoomDoorway>();
        if (doorway == null) return;

        // ✅ EXIT CHECK:
        if (doorway.isExit || doorway.OwnerRoom == gridGen.exitRoom)
        {
            Debug.Log("🎉 EXIT REACHED - WIN!");
            // Load win scene, show UI, etc:
            // SceneManager.LoadScene("WinScene");
            // or UIManager.ShowWinScreen();
            return;
        }

        RoomNode doorwayRoom = doorway.OwnerRoom != null ? doorway.OwnerRoom : doorway.GetComponentInParent<RoomNode>();
        if (doorwayRoom == null || doorwayRoom != currentRoom)
        {
            return;
        }

        RoomDirection worldDirection = doorway.Direction;
        MoveDirection relativeDirection = GetRelativeDirection(worldDirection);
        if (relativeDirection == MoveDirection.Backward || relativeDirection == MoveDirection.None)
        {
            return;
        }

        if (!TryResolveRoomTransition(worldDirection, out RoomNode nextRoom, out bool edgeWrapped, out Vector3 teleportTarget))
        {
            return;
        }

        if (!TryGetRoomCenter(nextRoom, out Vector3 nextRoomCenter))
        {
            return;
        }

        BeginMoveThroughDoor(
            doorway.CenterPosition,
            nextRoomCenter,
            nextRoom,
            worldDirection,
            relativeDirection,
            edgeWrapped,
            teleportTarget
        );

        monsterController?.NotifyPlayerActive();
    }

    void BeginMoveThroughDoor(
        Vector3 doorwayCenter,
        Vector3 nextRoomCenter,
        RoomNode nextRoom,
        RoomDirection worldDirection,
        MoveDirection relativeDirection,
        bool edgeWrapped,
        Vector3 teleportTarget
    )
    {
        pendingRoom = nextRoom;
        pendingMoveDirection = relativeDirection;
        pendingEdgeWrap = edgeWrapped;

        Vector3 directionalOffset = GetDirectionalCenterOffset(worldDirection);
        Vector3 doorwayTarget = doorwayCenter + directionalOffset;
        Vector3 roomCenterTarget = nextRoomCenter + directionalOffset;

        if (pendingEdgeWrap)
        {
            pendingTeleportPosition = teleportTarget + directionalOffset;
            pendingPostTeleportTarget = roomCenterTarget;
            BuildMovePath(doorwayTarget, doorwayTarget);
        }
        else
        {
            pendingTeleportPosition = Vector3.zero;
            pendingPostTeleportTarget = Vector3.zero;
            BuildMovePath(doorwayTarget, roomCenterTarget);
        }

        if (movePath.Count == 0)
        {
            CompleteMove();
            return;
        }

        movePathIndex = 0;
        targetPosition = movePath[movePathIndex];
        isMoving = true;

        if (rotateToMovementDirection)
        {
            facingDirection = worldDirection;
            isTurningForMove = true;
        }
        else
        {
            isTurningForMove = false;
        }
    }

    void BuildMovePath(Vector3 doorwayCenter, Vector3 nextRoomCenter)
    {
        movePath.Clear();

        float sqrStep = arriveDistance * arriveDistance;
        if ((transform.position - doorwayCenter).sqrMagnitude > sqrStep)
        {
            movePath.Add(doorwayCenter);
        }

        if (movePath.Count == 0 || (movePath[movePath.Count - 1] - nextRoomCenter).sqrMagnitude > 0.0001f)
        {
            movePath.Add(nextRoomCenter);
        }
    }

    MoveDirection GetRelativeDirection(RoomDirection worldDirection)
    {
        int diff = ((int)worldDirection - (int)facingDirection + 4) % 4;

        if (diff == 0)
        {
            return MoveDirection.Forward;
        }

        if (diff == 1)
        {
            return MoveDirection.Right;
        }

        if (diff == 3)
        {
            return MoveDirection.Left;
        }

        return MoveDirection.Backward;
    }

    bool TryResolveRoomTransition(
        RoomDirection direction,
        out RoomNode neighbor,
        out bool edgeWrapped,
        out Vector3 teleportTarget
    )
    {
        neighbor = null;
        edgeWrapped = false;
        teleportTarget = Vector3.zero;

        int x = currentRoom.gridX;
        int y = currentRoom.gridY;

        switch (direction)
        {
            case RoomDirection.North:
                y += 1;
                break;
            case RoomDirection.South:
                y -= 1;
                break;
            case RoomDirection.East:
                x += 1;
                break;
            case RoomDirection.West:
                x -= 1;
                break;
        }

        bool outOfBounds = x < 0 || x >= gridGen.gridWidth || y < 0 || y >= gridGen.gridHeight;
        if (outOfBounds)
        {
            if (!wrapAtMapEdges)
            {
                return false;
            }

            edgeWrapped = true;

            switch (direction)
            {
                case RoomDirection.North:
                    y = 0;
                    break;
                case RoomDirection.South:
                    y = gridGen.gridHeight - 1;
                    break;
                case RoomDirection.East:
                    x = 0;
                    break;
                case RoomDirection.West:
                    x = gridGen.gridWidth - 1;
                    break;
            }
        }

        if (x < 0 || x >= gridGen.gridWidth || y < 0 || y >= gridGen.gridHeight)
        {
            return false;
        }

        neighbor = gridGen.rooms[x, y];
        if (neighbor == null)
        {
            return false;
        }

        if (!edgeWrapped)
        {
            return true;
        }

        RoomDirection entrySide = OppositeDirection(direction);
        if (neighbor.TryGetDoorway(entrySide, out RoomDoorway doorway) && doorway != null)
        {
            teleportTarget = doorway.CenterPosition;
            return true;
        }

        if (TryGetRoomCenter(neighbor, out Vector3 center))
        {
            teleportTarget = center;
            return true;
        }

        return false;
    }

    bool TryGetRoomCenter(RoomNode room, out Vector3 center)
    {
        center = Vector3.zero;
        if (room == null)
        {
            return false;
        }

        if (room.roomCenter != null)
        {
            center = room.roomCenter.position;
            return true;
        }

        center = room.transform.position;
        return true;
    }

    void UpdateMovement()
    {
        if (!isMoving)
        {
            return;
        }

        if (teleportTransitionRunning)
        {
            return;
        }

        if (isTurningForMove && !IsFacingDirectionAligned())
        {
            return;
        }

        isTurningForMove = false;

        transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
        float sqrDistance = (transform.position - targetPosition).sqrMagnitude;
        if (sqrDistance > arriveDistance * arriveDistance)
        {
            return;
        }

        transform.position = targetPosition;

        if (movePathIndex == 0 && pendingRoom != null && currentRoom != pendingRoom)
        {
            if (teleportTransitionRoutine == null)
            {
                teleportTransitionRoutine = StartCoroutine(RoomTransitionRoutine());
            }
            return;
        }

        if (movePathIndex + 1 < movePath.Count)
        {
            movePathIndex++;
            targetPosition = movePath[movePathIndex];
            return;
        }

        CompleteMove();
    }

    bool IsFacingDirectionAligned()
    {
        Quaternion targetRotation = Quaternion.Euler(0f, YawForDirection(facingDirection), 0f);
        return Quaternion.Angle(transform.rotation, targetRotation) <= Mathf.Max(0.1f, turnBeforeMoveAngleTolerance);
    }

    void CompleteMove()
    {
        isMoving = false;
        isTurningForMove = false;
        pendingEdgeWrap = false;

        if (pendingRoom != null)
        {
            currentRoom = pendingRoom;
        }

        if (pendingMoveDirection != MoveDirection.Backward && pendingMoveDirection != MoveDirection.None)
        {
            monsterController?.NotifyPlayerMoved(pendingMoveDirection);
        }

        pendingRoom = null;
        pendingMoveDirection = MoveDirection.None;
        movePath.Clear();
        movePathIndex = 0;
    }

    IEnumerator RoomTransitionRoutine()
    {
        teleportTransitionRunning = true;
        EnsureFadeOverlay();

        yield return FadeToAlpha(1f, fadeOutSeconds);

        if (pendingRoom != null)
        {
            currentRoom = pendingRoom;
        }

        if (pendingEdgeWrap)
        {
            transform.position = pendingTeleportPosition;
        }

        yield return FadeToAlpha(0f, fadeInSeconds);

        if (pendingEdgeWrap)
        {
            pendingEdgeWrap = false;
            movePath.Clear();
            movePathIndex = 0;

            float sqrThreshold = arriveDistance * arriveDistance;
            if ((transform.position - pendingPostTeleportTarget).sqrMagnitude <= sqrThreshold)
            {
                CompleteMove();
            }
            else
            {
                targetPosition = pendingPostTeleportTarget;
                isMoving = true;
            }

            pendingTeleportPosition = Vector3.zero;
            pendingPostTeleportTarget = Vector3.zero;
        }
        else
        {
            if (movePathIndex + 1 < movePath.Count)
            {
                movePathIndex++;
                targetPosition = movePath[movePathIndex];
                isMoving = true;
            }
            else
            {
                CompleteMove();
            }
        }
        teleportTransitionRunning = false;
        teleportTransitionRoutine = null;
    }

    IEnumerator FadeToAlpha(float targetAlpha, float duration)
    {
        EnsureFadeOverlay();
        if (fadeImage == null)
        {
            yield break;
        }

        float clampedDuration = Mathf.Max(0f, duration);
        Color color = fadeImage.color;
        float startAlpha = color.a;

        if (clampedDuration <= 0f)
        {
            color.a = targetAlpha;
            fadeImage.color = color;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < clampedDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / clampedDuration);
            color.a = Mathf.Lerp(startAlpha, targetAlpha, t);
            fadeImage.color = color;
            yield return null;
        }

        color.a = targetAlpha;
        fadeImage.color = color;
    }

    void EnsureFadeOverlay()
    {
        if (fadeImage != null)
        {
            return;
        }

        GameObject canvasObject = new GameObject("ScreenFadeCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);

        fadeCanvas = canvasObject.GetComponent<Canvas>();
        fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        fadeCanvas.sortingOrder = fadeSortOrder;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        GameObject imageObject = new GameObject("FadeImage", typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(canvasObject.transform, false);

        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        fadeImage = imageObject.GetComponent<Image>();
        Color color = fadeColor;
        color.a = 0f;
        fadeImage.color = color;
        fadeImage.raycastTarget = false;
    }

    void ApplyBodyRotation(bool instant)
    {
        float targetYaw = YawForDirection(facingDirection);
        Quaternion targetRotation = Quaternion.Euler(0f, targetYaw, 0f);

        if (instant)
        {
            transform.rotation = targetRotation;
            return;
        }

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            bodyRotateSpeed * Time.deltaTime
        );
    }

    void ApplyViewRotation()
    {
        if (viewPivot == null) return;

        // Desired yaw relative to body
        float desiredOffset = isLookingBack ? 180f : currentPanAngle;

        // Smoothly rotate the view pivot toward desiredOffset
        Quaternion target = baseViewLocalRotation * Quaternion.Euler(0f, desiredOffset, 0f);
        viewPivot.localRotation = Quaternion.RotateTowards(
            viewPivot.localRotation,
            target,
            lookBackRotateSpeed * Time.deltaTime
        );
    }

    static float YawForDirection(RoomDirection direction)
    {
        switch (direction)
        {
            case RoomDirection.East:
                return 90f;
            case RoomDirection.South:
                return 180f;
            case RoomDirection.West:
                return 270f;
            default:
                return 0f;
        }
    }

    static RoomDirection OppositeDirection(RoomDirection direction)
    {
        switch (direction)
        {
            case RoomDirection.North:
                return RoomDirection.South;
            case RoomDirection.South:
                return RoomDirection.North;
            case RoomDirection.East:
                return RoomDirection.West;
            case RoomDirection.West:
                return RoomDirection.East;
            default:
                return RoomDirection.North;
        }
    }

    Vector3 GetDirectionalCenterOffset(RoomDirection direction)
    {
        Vector3 horizontal = new Vector3(roomCenterCameraOffset.x, 0f, roomCenterCameraOffset.z);
        Quaternion yawRotation = Quaternion.Euler(0f, YawForDirection(direction), 0f);
        Vector3 rotated = yawRotation * horizontal;
        return new Vector3(rotated.x, roomCenterCameraOffset.y, rotated.z);
    }

}
