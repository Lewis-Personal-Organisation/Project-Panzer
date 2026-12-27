
using System;
using Sirenix.OdinInspector;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;
#if UNITY_EDITOR
using UnityEditor;
#endif
 
public class VehicleTurretRotator : VehicleComponent, IVehicleComponentToggleable
{
    [SerializeField] private new CameraController cameraController;
    [SerializeField, Required, PropertySpace(SpaceBefore = 0, SpaceAfter = 10)]private Transform turretTransform;
 
    private UnityAction OnProcessTurret;
    private Quaternion restRotation;
    private bool hasRestRotation;
    private float currentYaw;
    
    [BoxGroup("Pivot Limits")]
    [SerializeField, ToggleLeft] private bool limitYaw;
    
    [BoxGroup("Pivot Limits"), ShowIf(nameof(limitYaw))]
    [InfoBox("Degrees from the pivot's starting direction. Negative = left, positive = right.")]
    [SerializeField, MinMaxSlider(-180f, 180f, true), LabelText("Yaw Range")]
    private Vector2 yawLimits = new Vector2(-30f, 30f);
 
    [ShowInInspector, ReadOnly, BoxGroup("Pivot Limits"), ShowIf(nameof(limitYaw)), SuffixLabel("deg", true)]
    private float TotalArc => yawLimits.y - yawLimits.x;
 
    [BoxGroup("Pivot Limits"), ShowIf(nameof(limitYaw)), ButtonGroup("Pivot Limits/Presets"), Button("±15°")]
    private void Preset15() => SetPreset(15f);
 
    [ShowIf(nameof(limitYaw)), ButtonGroup("Pivot Limits/Presets"), Button("±45°")]
    private void Preset45() => SetPreset(45f);
 
    [ShowIf(nameof(limitYaw)), ButtonGroup("Pivot Limits/Presets"), Button("±90°")]
    private void Preset90() => SetPreset(90f);
    
    
    public void Setup(VehicleController vehicleController)
    {
        vehicle = vehicleController;
        cameraController = vehicle.cameraController;
        CacheRestRotation();
 
        if (!NetworkManager.Singleton)
            Enable();
    }
 
    private void LateUpdate()
    {
        cameraController?.OnProcessCamera?.Invoke();
        OnProcessTurret?.Invoke();
    }
 
    private void ProcessTurret()
    {
        // Aim direction, expressed relative to the pivot's rest pose on the hull
        Vector3 aim = cameraController.transform.forward;
        if (turretTransform.parent)
            aim = turretTransform.parent.InverseTransformDirection(aim);
        aim = Quaternion.Inverse(restRotation) * aim;
 
        float targetYaw = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
 
        float step = Time.deltaTime * vehicle.mobility.turretRotationSpeed;
 
        if (limitYaw)
        {
            targetYaw = ClampYaw(targetYaw);
            // MoveTowards (not MoveTowardsAngle) so it never swings through the blocked arc
            currentYaw = Mathf.MoveTowards(currentYaw, targetYaw, step);
        }
        else
        {
            currentYaw = Mathf.DeltaAngle(0f, Mathf.MoveTowardsAngle(currentYaw, targetYaw, step));
        }
 
        turretTransform.localRotation = restRotation * Quaternion.Euler(0f, currentYaw, 0f);
    }
 
    private float ClampYaw(float yaw)
    {
        if (yaw >= yawLimits.x && yaw <= yawLimits.y)
            return yaw;
 
        // Outside the arc: pick whichever edge is angularly closer
        float toMin = Mathf.Abs(Mathf.DeltaAngle(yaw, yawLimits.x));
        float toMax = Mathf.Abs(Mathf.DeltaAngle(yaw, yawLimits.y));
        return toMin < toMax ? yawLimits.x : yawLimits.y;
    }
 
    private void SetPreset(float angle)
    {
#if UNITY_EDITOR
        Undo.RecordObject(this, "Set Yaw Limits");
#endif
        yawLimits = new Vector2(-angle, angle);
#if UNITY_EDITOR
        EditorUtility.SetDirty(this);
#endif
    }
 
    private void CacheRestRotation()
    {
        if (hasRestRotation || !turretTransform)
            return;
 
        restRotation = turretTransform.localRotation;
        hasRestRotation = true;
    }
 
    public void Enable()
    {
        if (!cameraController)
            return;
 
        CacheRestRotation();
        OnProcessTurret -= ProcessTurret; // avoid double subscription
        OnProcessTurret += ProcessTurret;
    }
 
    public void Disable()
    {
        OnProcessTurret = null;
    }
 
#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (!limitYaw || !turretTransform)
            return;
 
        Quaternion rest = hasRestRotation ? restRotation : turretTransform.localRotation;
        if (turretTransform.parent)
            rest = turretTransform.parent.rotation * rest;
 
        Vector3 up = rest * Vector3.up;
        Vector3 from = rest * Quaternion.Euler(0f, yawLimits.x, 0f) * Vector3.forward;
 
        Handles.color = new Color(1f, 0.6f, 0f, 0.2f);
        Handles.DrawSolidArc(turretTransform.position, up, from, yawLimits.y - yawLimits.x, 3f);
    }
#endif
}