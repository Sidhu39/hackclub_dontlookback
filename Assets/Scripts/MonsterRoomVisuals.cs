using System;
using System.Collections.Generic;
using UnityEngine;

public enum DoorDirection
{
    North = 0,
    East = 1,
    South = 2,
    West = 3
}

[Serializable]
public class DoorwayStageVisual
{
    public DoorDirection door = DoorDirection.North;
    public GameObject stage1Prefab;
    public GameObject stage2Prefab;
}

public class MonsterRoomVisuals : MonoBehaviour
{
    [SerializeField] private List<DoorwayStageVisual> doorwayVisuals = new List<DoorwayStageVisual>();
    [SerializeField] private GameObject stage3InRoomPrefab;

    public void HideAll()
    {
        for (int i = 0; i < doorwayVisuals.Count; i++)
        {
            DoorwayStageVisual visual = doorwayVisuals[i];
            if (visual == null)
            {
                continue;
            }

            if (visual.stage1Prefab != null)
            {
                visual.stage1Prefab.SetActive(false);
            }

            if (visual.stage2Prefab != null)
            {
                visual.stage2Prefab.SetActive(false);
            }
        }

        if (stage3InRoomPrefab != null)
        {
            stage3InRoomPrefab.SetActive(false);
        }
    }

    public bool ShowDoorwayStage(DoorDirection door, int stage)
    {
        for (int i = 0; i < doorwayVisuals.Count; i++)
        {
            DoorwayStageVisual visual = doorwayVisuals[i];
            if (visual == null || visual.door != door)
            {
                continue;
            }

            if (stage == 1 && visual.stage1Prefab != null)
            {
                visual.stage1Prefab.SetActive(true);
                return true;
            }

            if (stage == 2 && visual.stage2Prefab != null)
            {
                visual.stage2Prefab.SetActive(true);
                return true;
            }

            return false;
        }

        return false;
    }

    public bool ShowStage3InRoom()
    {
        if (stage3InRoomPrefab == null)
        {
            return false;
        }

        stage3InRoomPrefab.SetActive(true);
        return true;
    }
}
