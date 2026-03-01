using System.Collections;
using UnityEngine;

public class BossJump : MonoBehaviour
{
    [Header("Movement Settings")]
    [Tooltip("How long it takes to complete the movement (in seconds).")]
    [SerializeField] private float movementDuration = 2.0f;
    
    // The specific coordinates requested
    private Vector3 startPosition = new Vector3(0f, 0f, 0.94f);
    private Vector3 endPosition = new Vector3(0f, 0f, -4.02f);

    [Header("UI Objects to Unhide")]
    [Tooltip("Drag the UI GameObjects you want to reveal here.")]
    [SerializeField] private GameObject[] uiObjectsToReveal;

    private void Start()
    {
        // Make sure the UI objects are hidden when the scene starts (optional, but good practice)
        HideUIObjects();

        // Start the animation sequence
        StartCoroutine(MoveToTarget());
    }

    private IEnumerator MoveToTarget()
    {
        float elapsedTime = 0f;

        // Ensure the object starts exactly at the starting coordinates
        transform.position = startPosition;

        // Loop until the elapsed time reaches the chosen duration
        while (elapsedTime < movementDuration)
        {
            // Lerp (Linear Interpolate) calculates the position based on the percentage of time passed
            float timePercentage = elapsedTime / movementDuration;
            transform.position = Vector3.Lerp(startPosition, endPosition, timePercentage);
            
            elapsedTime += Time.deltaTime;
            
            // Wait until the next frame before continuing the loop
            yield return null;
        }

        // Snap the object to the exact end position to prevent floating point inaccuracies
        transform.position = endPosition;

        // Unhide the UI objects now that the movement is done
        UnhideUIObjects();
    }

    private void HideUIObjects()
    {
        foreach (GameObject uiObject in uiObjectsToReveal)
        {
            if (uiObject != null)
            {
                uiObject.SetActive(false);
            }
        }
    }

    private void UnhideUIObjects()
    {
        foreach (GameObject uiObject in uiObjectsToReveal)
        {
            if (uiObject != null)
            {
                uiObject.SetActive(true);
            }
        }
    }
}