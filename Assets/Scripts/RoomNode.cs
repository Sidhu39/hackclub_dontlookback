using UnityEngine;

public class RoomNode : MonoBehaviour
{
    public int gridX;
    public int gridY;
    public bool isExit;

    [Header("Exit Detection")]
    public Collider roomCollider;  // Assign the room's main collider (walls + floor)
    public Transform roomCenter;   // Center of the room (for player positioning)

    [Header("Doorways")]
    public RoomDoorway[] doorways;

    public bool TryGetDoorway(RoomDirection direction, out RoomDoorway doorway)
    {
        doorway = null;

        if (doorways == null || doorways.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < doorways.Length; i++)
        {
            RoomDoorway candidate = doorways[i];
            if (candidate == null)
            {
                continue;
            }

            if (candidate.Direction != direction)
            {
                continue;
            }

            doorway = candidate;
            return true;
        }

        return false;
    }

    void Awake()
    {
        AutoCollectDoorwaysIfMissing();
        // In RoomNode Awake():
        if (isExit)
        {
            // Glow effect
            MeshRenderer rend = GetComponentInChildren<MeshRenderer>();
            if (rend) 
            {
                rend.material.color = Color.white;
                rend.material.SetColor("_EmissionColor", Color.white * 3f);
            }
        }

    }
    

#if UNITY_EDITOR
    void OnValidate()
    {
        AutoCollectDoorwaysIfMissing();
    }
#endif

    void AutoCollectDoorwaysIfMissing()
    {
        if (doorways != null && doorways.Length > 0)
        {
            return;
        }

        doorways = GetComponentsInChildren<RoomDoorway>(true);
    }
}
