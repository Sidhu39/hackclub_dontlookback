using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public enum MoveDirection
{
    None = 0,
    Forward = 1,
    Left = 2,
    Right = 3,
    Backward = 4
}

public class MonsterMovementController : MonoBehaviour
{
    private enum MonsterStage
    {
        Stage0 = 0,
        Stage1 = 1,
        Stage2 = 2,
        Stage3 = 3
    }

    [Header("References")]
    [SerializeField] private Transform monsterModel;
    [SerializeField] private Transform player;
    [SerializeField] private List<Transform> roomPoints = new List<Transform>();

    [Header("Monster Timing")]
    [SerializeField] private float normalMoveInterval = 8f;
    [SerializeField] private float idleMoveInterval = 3f;
    [SerializeField] private float playerIdleThreshold = 20f;
    [SerializeField] private float stage3AttackDelay = 3f;
    [SerializeField] private float freezeAfterEscapeSeconds = 10f;

    [Header("Placement")]
    [SerializeField] private Vector3 roomDesignatedOffset = Vector3.zero;
    [SerializeField] private float stage1DoorwayOffset = 1.8f;
    [SerializeField] private float stage2BehindOffset = 1.9f;
    [SerializeField] private float stage2SideOffset = 1.15f;

    [Header("Events")]
    public UnityEvent onJumpscare;

    [Header("Debug")]
    [SerializeField] private bool enableMovementDebugLogs = true;
    [SerializeField] private bool includeWorldPositionsInLogs = true;

    public event Action Jumpscare;

    private readonly Dictionary<Vector2Int, Transform> gridPoints = new Dictionary<Vector2Int, Transform>();
    private readonly List<int> xBins = new List<int>();
    private readonly List<int> zBins = new List<int>();

    private MonsterStage currentStage = MonsterStage.Stage0;
    private Vector2Int monsterCell;
    private Vector2Int playerCell;
    private float lastPlayerMoveTime;
    private float movementLockUntil;
    private int stage2RequiredSuccesses;
    private int stage2SuccessCount;
    private int stage2SideSign = 1;
    private MoveDirection lastStage2Direction = MoveDirection.None;

    private Coroutine movementLoop;
    private Coroutine attackLoop;

    public void Initialize(IReadOnlyList<Transform> points, Transform monster, Transform playerTransform)
    {
        roomPoints.Clear();
        if (points != null)
        {
            for (int i = 0; i < points.Count; i++)
            {
                if (points[i] != null)
                {
                    roomPoints.Add(points[i]);
                }
            }
        }

        monsterModel = monster;
        player = playerTransform;
        BuildPointMap();
        BootstrapCells();
        RefreshStageAndVisual();
    }

    private void Awake()
    {
        BuildPointMap();
        BootstrapCells();
        lastPlayerMoveTime = Time.time;
        LogMonsterDebug($"Awake complete. Player at {FormatCell(playerCell)}, monster at {FormatCell(monsterCell)}.");
    }

    private void OnEnable()
    {
        if (movementLoop == null)
        {
            movementLoop = StartCoroutine(MovementRoutine());
            LogMonsterDebug("Movement routine started.");
        }
    }

    private void OnDisable()
    {
        if (movementLoop != null)
        {
            StopCoroutine(movementLoop);
            movementLoop = null;
            LogMonsterDebug("Movement routine stopped.");
        }

        CancelAttack();
    }

    public void NotifyPlayerMoved(MoveDirection direction)
    {
        if (direction == MoveDirection.Backward)
        {
            Debug.LogWarning("Backward movement is blocked in stage 0/1/2/3.");
            return;
        }

        if (direction == MoveDirection.None)
        {
            return;
        }

        lastPlayerMoveTime = Time.time;
        playerCell = FindClosestCell(player != null ? player.position : Vector3.zero);
        LogMonsterDebug($"Player moved {direction}. Player cell now {FormatCell(playerCell)}.");

        if (currentStage == MonsterStage.Stage2)
        {
            ResolveStage2Move(direction);
        }

        RefreshStageAndVisual();
    }

    public void NotifyPlayerActive()
    {
        lastPlayerMoveTime = Time.time;
    }

    public void StartFlashlightConfrontationNow(bool forceBehindPlayer)
    {
        if (!CanRunLogic())
        {
            return;
        }

        LogMonsterDebug($"Flashlight confrontation triggered. forceBehindPlayer={forceBehindPlayer}.");
        lastPlayerMoveTime = Time.time;
        playerCell = FindClosestCell(player.position);

        if (forceBehindPlayer)
        {
            PlaceMonsterAdjacentToPlayer();
        }

        EnterStage2();
        currentStage = MonsterStage.Stage2;
        CancelAttack();
        ApplyMonsterPlacement();
        LogMonsterDebug($"Confrontation active. Stage={currentStage}, monster={FormatCell(monsterCell)}, player={FormatCell(playerCell)}.");
    }

    public void NotifyFlashlightState(bool flashlightOn)
    {
        if (!CanRunLogic() || !flashlightOn)
        {
            return;
        }

        LogMonsterDebug($"Flashlight state changed to ON during stage {currentStage}.");
        if (currentStage == MonsterStage.Stage2 || currentStage == MonsterStage.Stage3)
        {
            playerCell = FindClosestCell(player.position);
            TeleportMonsterAwayFromPlayer();
            movementLockUntil = Time.time + freezeAfterEscapeSeconds;
            RefreshStageAndVisual();
            LogMonsterDebug($"Flashlight repel applied. Monster moved to {FormatCell(monsterCell)}. Locked until t={movementLockUntil:0.00}.");
        }
    }

    private IEnumerator MovementRoutine()
    {
        while (true)
        {
            if (!CanRunLogic())
            {
                yield return null;
                continue;
            }

            if (Time.time < movementLockUntil)
            {
                yield return null;
                continue;
            }

            float interval = GetCurrentMoveInterval();
            yield return new WaitForSeconds(interval);

            if (!CanRunLogic() || Time.time < movementLockUntil)
            {
                continue;
            }

            playerCell = FindClosestCell(player.position);
            StepMonsterOneRoomTowardPlayer();
            RefreshStageAndVisual();
        }
    }

    private bool CanRunLogic()
    {
        return monsterModel != null && player != null && gridPoints.Count > 0;
    }

    private float GetCurrentMoveInterval()
    {
        bool playerIdle = Time.time - lastPlayerMoveTime >= playerIdleThreshold;
        return playerIdle ? idleMoveInterval : normalMoveInterval;
    }

    private void StepMonsterOneRoomTowardPlayer()
    {
        Vector2Int fromCell = monsterCell;

        if (monsterCell == playerCell)
        {
            LogMonsterDebug("Step skipped: monster is already in player cell.");
            return;
        }

        Vector2Int[] dirs =
        {
            new Vector2Int(0, 1),
            new Vector2Int(1, 0),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0)
        };

        int bestDistance = int.MaxValue;
        List<Vector2Int> bestCandidates = new List<Vector2Int>(4);

        for (int i = 0; i < dirs.Length; i++)
        {
            Vector2Int next = monsterCell + dirs[i];
            if (!gridPoints.ContainsKey(next))
            {
                continue;
            }

            int distance = Manhattan(next, playerCell);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestCandidates.Clear();
                bestCandidates.Add(next);
            }
            else if (distance == bestDistance)
            {
                bestCandidates.Add(next);
            }
        }

        if (bestCandidates.Count == 0)
        {
            LogMonsterDebug($"Step skipped: no valid neighbors from {FormatCell(fromCell)}.");
            return;
        }

        monsterCell = bestCandidates[UnityEngine.Random.Range(0, bestCandidates.Count)];
        LogMonsterDebug($"Step move {FormatCell(fromCell)} -> {FormatCell(monsterCell)} (target player {FormatCell(playerCell)}).");
    }

    private void RefreshStageAndVisual()
    {
        if (!CanRunLogic())
        {
            return;
        }

        MonsterStage previous = currentStage;
        int distance = Manhattan(monsterCell, playerCell);

        if (distance <= 0)
        {
            currentStage = MonsterStage.Stage3;
        }
        else if (distance == 1)
        {
            currentStage = MonsterStage.Stage2;
        }
        else if (distance == 2)
        {
            currentStage = MonsterStage.Stage1;
        }
        else
        {
            currentStage = MonsterStage.Stage0;
        }

        if (previous != MonsterStage.Stage2 && currentStage == MonsterStage.Stage2)
        {
            EnterStage2();
        }

        if (previous != currentStage)
        {
            LogMonsterDebug($"Stage changed {previous} -> {currentStage} (distance={distance}, monster={FormatCell(monsterCell)}, player={FormatCell(playerCell)}).");
        }

        if (currentStage == MonsterStage.Stage3)
        {
            StartAttackCountdown();
        }
        else
        {
            CancelAttack();
        }

        ApplyMonsterPlacement();
    }

    private void EnterStage2()
    {
        stage2RequiredSuccesses = UnityEngine.Random.Range(2, 6);
        stage2SuccessCount = 0;
        lastStage2Direction = MoveDirection.None;
        stage2SideSign = UnityEngine.Random.value < 0.5f ? -1 : 1;
        LogMonsterDebug($"Entered Stage2. Required direction changes={stage2RequiredSuccesses}, sideSign={stage2SideSign}.");
    }

    private void ResolveStage2Move(MoveDirection direction)
    {
        FollowPlayerStage2Visual();

        bool changedDirection = lastStage2Direction == MoveDirection.None || direction != lastStage2Direction;
        lastStage2Direction = direction;

        if (!changedDirection)
        {
            LogMonsterDebug($"Stage2 move ignored. Direction did not change ({direction}).");
            return;
        }

        stage2SuccessCount++;
        LogMonsterDebug($"Stage2 direction change registered ({stage2SuccessCount}/{stage2RequiredSuccesses}).");
        if (stage2SuccessCount < stage2RequiredSuccesses)
        {
            return;
        }

        TeleportMonsterAwayFromPlayer();
        movementLockUntil = Time.time + freezeAfterEscapeSeconds;
        stage2SuccessCount = 0;
        lastStage2Direction = MoveDirection.None;
    }

    private void TeleportMonsterAwayFromPlayer()
    {
        Vector2Int fromCell = monsterCell;
        List<Vector2Int> candidates = new List<Vector2Int>();
        foreach (KeyValuePair<Vector2Int, Transform> kv in gridPoints)
        {
            int distance = Manhattan(kv.Key, playerCell);
            if (distance > 1)
            {
                candidates.Add(kv.Key);
            }
        }

        if (candidates.Count == 0)
        {
            LogMonsterDebug("Teleport skipped: no candidate cells farther than 1 from player.");
            return;
        }

        monsterCell = candidates[UnityEngine.Random.Range(0, candidates.Count)];
        LogMonsterDebug($"Teleport move {FormatCell(fromCell)} -> {FormatCell(monsterCell)}.");
    }

    private void PlaceMonsterAdjacentToPlayer()
    {
        Vector2Int fromCell = monsterCell;
        List<Vector2Int> neighbors = new List<Vector2Int>(4);
        Vector2Int[] dirs =
        {
            new Vector2Int(0, 1),
            new Vector2Int(1, 0),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0)
        };

        for (int i = 0; i < dirs.Length; i++)
        {
            Vector2Int candidate = playerCell + dirs[i];
            if (gridPoints.ContainsKey(candidate))
            {
                neighbors.Add(candidate);
            }
        }

        if (neighbors.Count == 0)
        {
            monsterCell = playerCell;
            LogMonsterDebug($"No adjacent player cell found. Monster snapped {FormatCell(fromCell)} -> {FormatCell(monsterCell)}.");
            return;
        }

        int bestDistance = int.MaxValue;
        List<Vector2Int> best = new List<Vector2Int>(neighbors.Count);
        for (int i = 0; i < neighbors.Count; i++)
        {
            int distance = Manhattan(neighbors[i], monsterCell);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best.Clear();
                best.Add(neighbors[i]);
            }
            else if (distance == bestDistance)
            {
                best.Add(neighbors[i]);
            }
        }

        monsterCell = best[UnityEngine.Random.Range(0, best.Count)];
        LogMonsterDebug($"Placed adjacent to player {FormatCell(fromCell)} -> {FormatCell(monsterCell)}.");
    }

    private void ApplyMonsterPlacement()
    {
        if (!gridPoints.TryGetValue(monsterCell, out Transform monsterPoint))
        {
            return;
        }

        switch (currentStage)
        {
            case MonsterStage.Stage1:
                PlaceStage1(monsterPoint);
                break;
            case MonsterStage.Stage2:
                FollowPlayerStage2Visual();
                break;
            case MonsterStage.Stage3:
                FollowPlayerStage2Visual();
                break;
            default:
                monsterModel.position = monsterPoint.position + roomDesignatedOffset;
                FacePlayerFlat();
                break;
        }
    }

    private void PlaceStage1(Transform monsterPoint)
    {
        Vector3 origin = player != null ? player.position : monsterPoint.position;
        Vector3 towardMonster = (monsterPoint.position - origin);
        towardMonster.y = 0f;
        if (towardMonster.sqrMagnitude < 0.0001f)
        {
            if (player != null)
            {
                towardMonster = -player.forward;
                towardMonster.y = 0f;
            }
            else
            {
                towardMonster = Vector3.forward;
            }
        }

        towardMonster.Normalize();
        Vector3 stage1Pos = origin + towardMonster * stage1DoorwayOffset + new Vector3(0f, roomDesignatedOffset.y, 0f);
        monsterModel.position = stage1Pos;
        FacePlayerFlat();
    }

    private void FollowPlayerStage2Visual()
    {
        if (player == null)
        {
            return;
        }

        Vector3 stage2Pos = player.position
                            - (player.forward * stage2BehindOffset)
                            + (player.right * stage2SideSign * stage2SideOffset)
                            + new Vector3(0f, roomDesignatedOffset.y, 0f);
        monsterModel.position = stage2Pos;
        FacePlayerFlat();
    }

    private void FacePlayerFlat()
    {
        if (player == null)
        {
            return;
        }

        Vector3 target = player.position;
        target.y = monsterModel.position.y;
        monsterModel.LookAt(target);
    }

    private void StartAttackCountdown()
    {
        if (attackLoop != null)
        {
            return;
        }

        attackLoop = StartCoroutine(AttackCountdownRoutine());
        LogMonsterDebug($"Attack countdown started ({stage3AttackDelay:0.00}s).");
    }

    private IEnumerator AttackCountdownRoutine()
    {
        yield return new WaitForSeconds(stage3AttackDelay);
        LogMonsterDebug("Attack countdown elapsed. Triggering jumpscare.");
        onJumpscare?.Invoke();
        Jumpscare?.Invoke();
        attackLoop = null;
    }

    private void CancelAttack()
    {
        if (attackLoop == null)
        {
            return;
        }

        StopCoroutine(attackLoop);
        attackLoop = null;
        LogMonsterDebug("Attack countdown canceled.");
    }

    private void BuildPointMap()
    {
        gridPoints.Clear();
        xBins.Clear();
        zBins.Clear();

        if (roomPoints == null || roomPoints.Count == 0)
        {
            return;
        }

        HashSet<int> xSet = new HashSet<int>();
        HashSet<int> zSet = new HashSet<int>();

        for (int i = 0; i < roomPoints.Count; i++)
        {
            if (roomPoints[i] == null)
            {
                continue;
            }

            Vector3 p = roomPoints[i].position;
            xSet.Add(ToBin(p.x));
            zSet.Add(ToBin(p.z));
        }

        xBins.AddRange(xSet);
        zBins.AddRange(zSet);
        xBins.Sort();
        zBins.Sort();

        for (int i = 0; i < roomPoints.Count; i++)
        {
            Transform point = roomPoints[i];
            if (point == null)
            {
                continue;
            }

            int xb = ToBin(point.position.x);
            int zb = ToBin(point.position.z);
            int gx = ClosestIndex(xBins, xb);
            int gz = ClosestIndex(zBins, zb);
            Vector2Int cell = new Vector2Int(gx, gz);

            if (!gridPoints.ContainsKey(cell))
            {
                gridPoints.Add(cell, point);
            }
        }

        LogMonsterDebug($"Built point map with {gridPoints.Count} grid cells.");
    }

    private void BootstrapCells()
    {
        if (gridPoints.Count == 0)
        {
            return;
        }

        playerCell = FindClosestCell(player != null ? player.position : Vector3.zero);
        monsterCell = FindClosestCell(monsterModel != null ? monsterModel.position : Vector3.zero);
        LogMonsterDebug($"Bootstrapped cells. Player={FormatCell(playerCell)}, monster={FormatCell(monsterCell)}.");
    }

    private void LogMonsterDebug(string message)
    {
        if (!enableMovementDebugLogs)
        {
            return;
        }

        Debug.Log($"[MonsterMovement] {message}", this);
    }

    private string FormatCell(Vector2Int cell)
    {
        if (!includeWorldPositionsInLogs || !gridPoints.TryGetValue(cell, out Transform point) || point == null)
        {
            return cell.ToString();
        }

        Vector3 p = point.position;
        return $"{cell} ({p.x:0.00}, {p.y:0.00}, {p.z:0.00})";
    }

    private Vector2Int FindClosestCell(Vector3 worldPos)
    {
        float best = float.MaxValue;
        Vector2Int bestCell = Vector2Int.zero;

        foreach (KeyValuePair<Vector2Int, Transform> kv in gridPoints)
        {
            float sqr = (kv.Value.position - worldPos).sqrMagnitude;
            if (sqr < best)
            {
                best = sqr;
                bestCell = kv.Key;
            }
        }

        return bestCell;
    }

    private static int Manhattan(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    private static int ToBin(float v)
    {
        return Mathf.RoundToInt(v * 100f);
    }

    private static int ClosestIndex(List<int> values, int target)
    {
        if (values == null || values.Count == 0)
        {
            return 0;
        }

        int bestIndex = 0;
        int bestDelta = Mathf.Abs(values[0] - target);
        for (int i = 1; i < values.Count; i++)
        {
            int delta = Mathf.Abs(values[i] - target);
            if (delta < bestDelta)
            {
                bestDelta = delta;
                bestIndex = i;
            }
        }

        return bestIndex;
    }
}
