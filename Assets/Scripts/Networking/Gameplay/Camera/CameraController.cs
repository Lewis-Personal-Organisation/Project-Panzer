using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using MilkShake;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.ProBuilder;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Serialization;
using Debug = UnityEngine.Debug;

public class CameraController : VehicleComponent, IVehicleComponentToggleable
{
    [SerializeField] private new Camera camera;
    public Shaker shaker;
    private ShakeInstance shakeInstance;
    [SerializeField] private IShakeParameters shakeData;
    [SerializeField] private Transform targetTransform;
    [SerializeField] private float yOffset;
    public UnityAction OnProcessCamera;
    
    [FormerlySerializedAs("camShiftRadius")]
    [SerializeField] private float lookAheadMax = 5F;
    [SerializeField] private float lookAheadDistance;
    [SerializeField] private bool hideCursor;

    public bool takeOrbitInput = true;
    private Vector3 orbitOffset;
    
    [SerializeField] private Volume volume;
    [SerializeField] private float fadeDuration = 1.5f;
    [SerializeField] private Color deathTint = new Color(1f, 0.94f, 0.65f, 1f); // Subtle warm yellow

    private ColorAdjustments colorAdjustments;
    private Coroutine deathFadeRoutine;


    public void TriggerDeathTint()
    {
        if (colorAdjustments == null) return;

        colorAdjustments.colorFilter.overrideState = true;

        if (deathFadeRoutine != null)
        {
            StopCoroutine(deathFadeRoutine);
        }

        deathFadeRoutine = StartCoroutine(FadeColorFilter(colorAdjustments.colorFilter.value, deathTint, fadeDuration));
    }

    public void ResetDeathTint()
    {
        if (colorAdjustments == null) return;

        if (deathFadeRoutine != null)
        {
            StopCoroutine(deathFadeRoutine);
        }

        colorAdjustments.colorFilter.value = Color.white;
    }

    private IEnumerator FadeColorFilter(Color startColor, Color targetColor, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            colorAdjustments.colorFilter.value = Color.Lerp(startColor, targetColor, t);
            yield return null;
        }

        colorAdjustments.colorFilter.value = targetColor;
        deathFadeRoutine = null;
    }
    
    
    /// <summary>
    /// Sets up this camera for a players vehicle during gameplay
    /// </summary>
    /// <param name="vehicleController"></param>
    public void Setup(VehicleController vehicleController)
    {
        if (!camera && !this.transform.GetChild(0).TryGetComponent(out camera))
            Debug.LogError("CameraController :: Awake :: Camera Component not set or found!", this.gameObject);

        vehicle = vehicleController;
        targetTransform = vehicle.transform;
        
        this.transform.position = targetTransform.position + Vector3.up * yOffset + -targetTransform.forward * lookAheadMax;
        orbitOffset = transform.position - vehicle.hullBoneTransform.position;
        Cursor.lockState = hideCursor ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = hideCursor;
        
        if (volume != null && volume.profile != null)
        {
            volume.profile.TryGet(out colorAdjustments);
        }
        
        // Enable Camera functionality
        Enable();
    }
    
    /// <summary>
    /// The Method which process the cameras functionality
    /// </summary>
    private void ProcessCamera()
    {
        // Orbit this transform around the Y axis of the target
        if (takeOrbitInput)
            orbitOffset = Quaternion.AngleAxis(vehicle.inputManager.MouseXDelta, Vector3.up) * orbitOffset;
        
        transform.position = vehicle.hullBoneTransform.position + orbitOffset;
        
        // Get the Camera Direction
        Vector3 dirToCamera = new Vector3(orbitOffset.x, 0, orbitOffset.z).normalized;
        
        // Set look ahead Dist based on Mouse Y delta, clamped
        lookAheadDistance = Mathf.Clamp(lookAheadDistance + (takeOrbitInput ? vehicle.inputManager.MouseYDelta : 0), 0, lookAheadMax);
        
        // Set position for camera to look at 
        Vector3 lookPoint = vehicle.hullBoneTransform.position + -dirToCamera * lookAheadDistance;
        transform.LookAt(lookPoint);
    }

    /// <summary>
    /// Shakes the camera with specified parameters
    /// </summary>
    public void Shake(ShakeParameters shakeParams)
    {
        if (shakeInstance != null && !shakeInstance.IsFinished)
            return;
        
        shakeInstance = shaker.Shake(shakeParams, UnityEngine.Random.Range(-10000, 10000));
    }

    // private void OnDrawGizmosSelected()
    // {
    //     Gizmos.color = Color.red;
    //     Gizmos.DrawLine(this.transform.position, this.transform.position + this.transform.forward * 100F);
    //
    //     if (targetTransform == null)
    //         return;
    //     
    //     if (offset.x is > 0 or < 0)
    //     {
    //         Gizmos.color = Color.red;
    //         Gizmos.DrawLine(targetTransform.position, targetTransform.position + targetTransform.right * offset.x);
    //     }
    //
    //     if (offset.y is > 0 or < 0)
    //     {
    //         Gizmos.color = Color.green;
    //         Gizmos.DrawLine(targetTransform.position, targetTransform.position + targetTransform.up * offset.y);
    //     }
    //
    //     if (offset.z is > 0 or < 0)
    //     {
    //         Gizmos.color = Color.blue;
    //         Gizmos.DrawLine(targetTransform.position, targetTransform.position + targetTransform.forward * offset.z);
    //     }
    // }
    
    public void Enable()
    {
        OnProcessCamera += ProcessCamera;
    }
    
    public void Disable()
    {
        OnProcessCamera -= ProcessCamera;
    }
}
