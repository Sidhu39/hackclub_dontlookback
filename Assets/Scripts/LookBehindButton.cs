using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class LookBehindButton : MonoBehaviour
{
    [Header("UI")]
    public Button button;
    public Image arrowIcon; // Down arrow sprite
    
    [Header("Player")]
    public ClickToMoveRooms player;
    
    void Start()
    {
        button ??= GetComponent<Button>();
        button.onClick.AddListener(OnLookBehind);
        
        // Hover scale effect
        var trigger = button.gameObject.AddComponent<EventTrigger>();
        // Add hover animations...
    }
    
    void OnLookBehind()
    {
        player?.SetLookingBack(!player.IsLookingBack());  // TOGGLE!
        Debug.Log($"🔄 Look {(player.IsLookingBack() ? "BEHIND" : "FORWARD")}");
    }
        
    
}
