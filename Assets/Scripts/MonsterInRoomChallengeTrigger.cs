using UnityEngine;

[RequireComponent(typeof(Collider))]
public class MonsterInRoomChallengeTrigger : MonoBehaviour
{
    [SerializeField] private MonsterMovementController monsterController;
    [SerializeField] private Transform playerRoot;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool triggerOncePerActivation = true;

    private bool hasTriggered;

    private void OnEnable()
    {
        hasTriggered = false;
    }

    private void Reset()
    {
        Collider colliderComponent = GetComponent<Collider>();
        if (colliderComponent != null)
        {
            colliderComponent.isTrigger = true;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (triggerOncePerActivation && hasTriggered)
        {
            return;
        }

        if (!IsPlayerCollider(other))
        {
            return;
        }

        if (monsterController == null)
        {
            monsterController = FindFirstObjectByType<MonsterMovementController>();
        }

        if (monsterController == null)
        {
            Debug.LogWarning("MonsterInRoomChallengeTrigger: No MonsterMovementController found.", this);
            return;
        }

        monsterController.StartFlashlightConfrontationNow(true);
        hasTriggered = true;
    }

    private bool IsPlayerCollider(Collider other)
    {
        if (other == null)
        {
            return false;
        }

        if (playerRoot != null)
        {
            Transform t = other.transform;
            return t == playerRoot || t.IsChildOf(playerRoot);
        }

        if (!string.IsNullOrWhiteSpace(playerTag) && other.CompareTag(playerTag))
        {
            return true;
        }

        return other.GetComponentInParent<ClickToMoveRooms>() != null;
    }
}
