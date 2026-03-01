using UnityEngine;

public class RoomGridGenerator : MonoBehaviour
{
    [Header("Grid")]
    public GameObject roomPrefab;
    [Min(1)]
    public int gridWidth = 7;
    public GameObject whirlpoolPrefab;      // Drag white swirl particle system
    public Material whiteEmissiveMaterial;  // White glowing material
    [Min(1)]
    public int gridHeight = 7;
    public float roomSpacing = 20f;
    public Vector2Int exitGrid = new Vector2Int(3, 3);

    [Header("Safety")]
    [Min(1)]
    public int maxRoomsAllowed = 400;
    public bool clearExistingRoomsBeforeGenerate = true;

    public RoomNode[,] rooms;
    
    // ✅ ADD THIS LINE:
    public RoomNode exitRoom;

    void Awake()
    {
        GenerateGrid();
    }

    [ContextMenu("Generate Grid")]
    public void GenerateGrid()
    {
        if (!ValidateSettings(out int totalRooms)) return;

        if (clearExistingRoomsBeforeGenerate) ClearExistingRooms();

        rooms = new RoomNode[gridWidth, gridHeight];
        Vector3 origin = transform.position;
        Vector2Int clampedExit = new Vector2Int(
            Mathf.Clamp(exitGrid.x, 0, gridWidth - 1),
            Mathf.Clamp(exitGrid.y, 0, gridHeight - 1)
        );

        bool warnedMissingRoomNode = false;

        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                Vector3 pos = origin + new Vector3(x * roomSpacing, 0f, y * roomSpacing);
                GameObject go = Instantiate(roomPrefab, pos, Quaternion.identity, transform);
                go.name = $"Room_{x}_{y}";

                RoomNode node = go.GetComponent<RoomNode>();
                if (node == null)
                {
                    if (!warnedMissingRoomNode)
                    {
                        Debug.LogError($"{nameof(RoomGridGenerator)} expected {nameof(RoomNode)} on '{roomPrefab.name}'.", this);
                        warnedMissingRoomNode = true;
                    }
                    if (Application.isPlaying) Destroy(go); else DestroyImmediate(go);
                    continue;
                }

                node.gridX = x;
                node.gridY = y;
                node.isExit = (x == clampedExit.x && y == clampedExit.y);  // Your existing exit

                rooms[x, y] = node;
            }
        }

        // ✅ FIXED - AFTER loop, define + assign:
        int exitX = Random.Range(0, gridWidth);   // Random X
        int exitY = Random.Range(0, gridHeight);  // Random Y
        exitRoom = rooms[exitX, exitY];
        if (exitRoom != null)
        {
            // ✅ WHITE WHIRLPOOL CENTER:
            GameObject whirlpool = Instantiate(whirlpoolPrefab, exitRoom.roomCenter.position, Quaternion.identity, exitRoom.transform);
            whirlpool.name = "ExitWhirlpool";
            
            // ✅ WHITE GLOWING DOORWAYS:
            RoomDoorway[] doors = exitRoom.GetComponentsInChildren<RoomDoorway>();
            foreach (RoomDoorway door in doors)
            {
                // Change material to white emissive
                Renderer rend = door.GetComponent<Renderer>();
                if (rend != null) rend.material = whiteEmissiveMaterial;
                
                // Or set color:
                door.GetComponent<MeshRenderer>().material.color = Color.white;
                door.GetComponent<MeshRenderer>().material.SetColor("_EmissionColor", Color.white * 2f);
            }
        }

        
        // Optional: Mark a doorway as special exit
        RoomDoorway exitDoor = exitRoom.GetComponentInChildren<RoomDoorway>();
        if (exitDoor != null) exitDoor.isExit = true;
        Debug.Log($"🎲 RANDOM EXIT: {exitRoom.name} [{exitX},{exitY}]");
        Debug.Log($"Generated {totalRooms} rooms ({gridWidth}x{gridHeight}).", this);
    }


    bool ValidateSettings(out int totalRooms)
    {
        totalRooms = 0;

        if (roomPrefab == null)
        {
            Debug.LogError($"{nameof(RoomGridGenerator)} has no roomPrefab assigned.", this);
            return false;
        }

        if (roomPrefab.GetComponent<RoomGridGenerator>() != null)
        {
            Debug.LogError(
                $"{nameof(RoomGridGenerator)} found on roomPrefab '{roomPrefab.name}'. " +
                "This causes recursive spawning and can lock/crash the editor or PC. Remove that component from the prefab.",
                this
            );
            return false;
        }

        long rawTotal = (long)gridWidth * gridHeight;
        if (rawTotal <= 0)
        {
            Debug.LogError($"{nameof(RoomGridGenerator)} grid size must be greater than zero.", this);
            return false;
        }

        if (rawTotal > int.MaxValue)
        {
            Debug.LogError($"{nameof(RoomGridGenerator)} grid size is too large.", this);
            return false;
        }

        totalRooms = (int)rawTotal;
        if (totalRooms > maxRoomsAllowed)
        {
            Debug.LogError(
                $"{nameof(RoomGridGenerator)} aborted: {totalRooms} rooms requested, but maxRoomsAllowed is {maxRoomsAllowed}. " +
                "Increase maxRoomsAllowed only if you are sure the prefab cost is acceptable.",
                this
            );
            return false;
        }

        return true;
    }

    void ClearExistingRooms()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (Application.isPlaying)
            {
                Destroy(child.gameObject);
            }
            else
            {
                DestroyImmediate(child.gameObject);
            }
        }
    }

    void OnValidate()
    {
        gridWidth = Mathf.Max(1, gridWidth);
        gridHeight = Mathf.Max(1, gridHeight);
        maxRoomsAllowed = Mathf.Max(1, maxRoomsAllowed);

        if (gridWidth > 0 && gridHeight > 0)
        {
            exitGrid.x = Mathf.Clamp(exitGrid.x, 0, gridWidth - 1);
            exitGrid.y = Mathf.Clamp(exitGrid.y, 0, gridHeight - 1);
        }
    }
}
