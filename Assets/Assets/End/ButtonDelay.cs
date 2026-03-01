using UnityEngine;
using System.Collections;

public class ButtonDelay : MonoBehaviour
{
    // Drag your Button GameObject here in the Inspector
    public GameObject myButton; 
    public float delaySeconds = 3f;

    void Start()
    {
        // 1. Make sure the button starts hidden
        if (myButton != null)
        {
            myButton.SetActive(false);
        }

        // 2. Start the timer
        StartCoroutine(ShowButtonAfterDelay());
    }

    IEnumerator ShowButtonAfterDelay()
    {
        // 3. Wait for the specified time
        yield return new WaitForSeconds(delaySeconds);

        // 4. Make the button appear
        if (myButton != null)
        {
            myButton.SetActive(true);
        }
    }
}