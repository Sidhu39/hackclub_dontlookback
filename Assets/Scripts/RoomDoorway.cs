using UnityEngine;

public class RoomDoorway : MonoBehaviour
{
    public bool isExit = false;
    [SerializeField] private RoomDirection direction = RoomDirection.North;
    [SerializeField] private Transform centerPoint;

    private RoomNode ownerRoom;

    public RoomDirection Direction => direction;
    public RoomNode OwnerRoom => ownerRoom;

    public Vector3 CenterPosition
    {
        get
        {
            if (centerPoint != null)
            {
                return centerPoint.position;
            }

            return transform.position;
        }
    }

    void Awake()
    {
        ownerRoom = GetComponentInParent<RoomNode>();

        if (centerPoint == null)
        {
            centerPoint = transform;
        }
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (centerPoint == null)
        {
            centerPoint = transform;
        }
    }
#endif
}