using UnityEngine;
using System;

[Serializable]
public class Landmark { public float x; public float y; public float z; }

[Serializable]
public class HandData
{
    public string handedness;
    public Landmark[] landmarks;
}

public class WristTracker : MonoBehaviour
{
    [Header("Assign in Inspector")]
    public Transform wristPivot;
    public Camera mainCamera;

    [Header("Tuning")]
    public float distanceFromCamera = 5f;
    public float wristOffset = 0.05f;   // distance along arm
    public float skinOffset = 0.01f;    // lift above skin
    public float smoothSpeed = 15f;
    public float watchScaleMultiplier = 1.0f;

    private Vector3 targetPosition;
    private Quaternion targetRotation;
    private Vector3 targetScale = Vector3.one;

    void Start()
    {
        if (mainCamera == null) mainCamera = Camera.main;

        if (wristPivot != null)
        {
            targetPosition = wristPivot.position;
            targetRotation = wristPivot.rotation;
            targetScale = wristPivot.localScale;
        }
    }

    void Update()
    {
        if (wristPivot == null) return;

        wristPivot.position = Vector3.Lerp(wristPivot.position, targetPosition, Time.deltaTime * smoothSpeed);
        wristPivot.rotation = Quaternion.Slerp(wristPivot.rotation, targetRotation, Time.deltaTime * smoothSpeed);
        wristPivot.localScale = Vector3.Lerp(wristPivot.localScale, targetScale, Time.deltaTime * smoothSpeed);
    }

    public void OnLandmarks(string json)
    {
        if (string.IsNullOrEmpty(json) || wristPivot == null) return;

        HandData data = JsonUtility.FromJson<HandData>(json);

        if (data == null || data.landmarks == null || data.landmarks.Length < 21)
            return;

        Landmark wrist = data.landmarks[0];
        Landmark index = data.landmarks[5];
        Landmark middle = data.landmarks[9];
        Landmark pinky = data.landmarks[17];

        // === 1. WORLD POSITIONS ===
        Vector3 pWrist = GetWorldPosition(wrist);
        Vector3 pIndex = GetWorldPosition(index);
        Vector3 pMiddle = GetWorldPosition(middle);
        Vector3 pPinky = GetWorldPosition(pinky);

        // === 2. ARM DIRECTION ===
        Vector3 downArmDir = (pWrist - pMiddle).normalized;
        Vector3 acrossHandDir = (pPinky - pIndex).normalized;

        // Fix handedness (camera mirror compensation)
        if (data.handedness == "Left")
        {
            acrossHandDir = -acrossHandDir;
        }

        // === 3. SURFACE NORMAL ===
        Vector3 skinNormal = Vector3.Cross(downArmDir, acrossHandDir).normalized;

        // === 4. FINAL POSITION (PURE 3D) ===
        targetPosition =
            pWrist +
            (downArmDir * wristOffset) +     // move along arm
            (skinNormal * skinOffset);       // lift above skin

        // === 5. ROTATION ===
        if (downArmDir != Vector3.zero && skinNormal != Vector3.zero)
        {
            targetRotation = Quaternion.LookRotation(skinNormal, downArmDir);
        }

        // === 6. SCALE ===
        float handWidth = Vector3.Distance(pIndex, pPinky);
        targetScale = Vector3.one * (handWidth * watchScaleMultiplier);
    }

    private Vector3 GetWorldPosition(Landmark lm)
    {
        // IMPORTANT: do NOT double mirror
        float x = lm.x * Screen.width;
        float y = (1f - lm.y) * Screen.height;

        float z = Mathf.Clamp(lm.z, -0.5f, 0.5f);

        Vector3 screenPos = new Vector3(
            x,
            y,
            distanceFromCamera + (z * 1.5f)
        );

        return mainCamera.ScreenToWorldPoint(screenPos);
    }
}