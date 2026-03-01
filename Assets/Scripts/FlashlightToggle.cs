using UnityEngine;
using UnityEngine.InputSystem;

public class FlashlightToggle : MonoBehaviour
{
    [SerializeField] private Light flashlight;
    [SerializeField] private MonsterMovementController monsterController;

    private void Awake()
    {
        if (flashlight == null)
        {
            flashlight = GetComponentInChildren<Light>(true);
        }

        if (monsterController == null)
        {
            monsterController = FindFirstObjectByType<MonsterMovementController>();
        }
    }

    private void Start()
    {
        SyncMonsterWithCurrentLightState();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.fKey.wasPressedThisFrame)
        {
            return;
        }

        ToggleFlashlight();
    }

    public void ToggleFlashlight()
    {
        if (flashlight == null)
        {
            return;
        }

        flashlight.enabled = !flashlight.enabled;
        SyncMonsterWithCurrentLightState();
    }

    public void SyncMonsterWithCurrentLightState()
    {
        if (monsterController == null || flashlight == null)
        {
            return;
        }

        bool isOn = flashlight.enabled && flashlight.gameObject.activeInHierarchy;
        monsterController.NotifyFlashlightState(isOn);
    }
}
