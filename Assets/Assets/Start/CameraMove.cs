using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections;
using System.Collections.Generic; // Added for Lists
using UnityEngine.SceneManagement; // Required namespace

public class CameraMoveSequence : MonoBehaviour
{
    public float startToMidDuration = 2f;
    public float midToEndDuration = 2f;

    public Volume globalVolume;
    
    [Header("Objects to Hide")]
    public List<GameObject> objectsToHide; // Drag objects here in the Inspector

    private ColorAdjustments colorAdjustments;

    // START
    private Vector3 startPos = new Vector3(-13.48f, 2.29f, -4.37f);
    private Quaternion startRot = Quaternion.Euler(-12.092f, -245.199f, -2.095f);

    // MIDDLE
    private Vector3 midPos = new Vector3(-8.9f, 2.29f, -6.8f);
    private Quaternion midRot = Quaternion.Euler(-12.092f, -210f, -2.095f);

    // FINAL
    private Vector3 finalPos = new Vector3(-8.7f, 1.62f, -9.44f);
    private Quaternion finalRot = Quaternion.Euler(-12.902f, -181.315f, -2.095f);

    void Start()
    {
        transform.position = startPos;
        transform.rotation = startRot;

        if (globalVolume.profile.TryGet(out colorAdjustments))
        {
            // Post Exposure check
        }
        else
        {
            Debug.LogError("Color Adjustments not found in Volume!");
        }
    }

    public void StartSequence()
    {
        // --- NEW: Hide objects immediately ---
        SetObjectsActive(false); 
        
        StartCoroutine(MoveSequence());
        

    }

    // Helper method to loop through and disable objects
    private void SetObjectsActive(bool state)
    {
        foreach (GameObject obj in objectsToHide)
        {
            if (obj != null)
            {
                obj.SetActive(state);
            }
        }
    }

    IEnumerator MoveSequence()
    {
        yield return StartCoroutine(MoveLinear(startPos, midPos, startRot, midRot, startToMidDuration));
        yield return StartCoroutine(MoveSmooth(midPos, finalPos, midRot, finalRot, midToEndDuration));
    }

    IEnumerator MoveLinear(Vector3 fromPos, Vector3 toPos, Quaternion fromRot, Quaternion toRot, float duration)
    {
        float time = 0f;
        while (time < duration)
        {
            float t = time / duration;
            transform.position = Vector3.Lerp(fromPos, toPos, t);
            transform.rotation = Quaternion.Slerp(fromRot, toRot, t);
            time += Time.deltaTime;
            yield return null;
        }
        transform.position = toPos;
        transform.rotation = toRot;
    }

    IEnumerator MoveSmooth(Vector3 fromPos, Vector3 toPos, Quaternion fromRot, Quaternion toRot, float duration)
    {
        float time = 0f;
        float startExposure = colorAdjustments.postExposure.value;

        while (time < duration)
        {
            float t = time / duration;
            t = t * t * (3f - 2f * t); // Smooth ease

            transform.position = Vector3.Lerp(fromPos, toPos, t);
            transform.rotation = Quaternion.Slerp(fromRot, toRot, t);
            colorAdjustments.postExposure.value = Mathf.Lerp(startExposure, -10f, t);
            time += Time.deltaTime;
            yield return null;
        }

        transform.position = toPos;
        transform.rotation = toRot;
        SceneManager.LoadScene("DontLookBack");

    }
}