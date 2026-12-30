using System;
using System.Collections.Generic;
using System.Net;
using Sirenix.OdinInspector;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

public class VehicleBodyMover : LocalVehicleComponent
{
    [SerializeField] private Collider sceneryCollider;
    [SerializeField] private LayerMask sceneryMask;
    
    [SerializeField, Sirenix.OdinInspector.ReadOnly] private float throttle;
    
    // external velocity
    private Vector3 externalVelocity;
    private float externalVelocityTimer;
    private float externalVelocityDuration;
    public bool hasExternalVelocity => externalVelocityTimer > 0;
    private AnimationCurve GetAccelCurve(bool isBackward) => isBackward ? vehicle.mobility.accelBackCurve : vehicle.mobility.accelCurve;
    
    
    /// <summary>
    /// Moves the tank based on its grounded state, input values and gravity
    /// </summary>
    public void MoveTank()
    {
        VehicleInputManager input = vehicle.inputManager;
        VehicleState state = input.vehicleState;
        VehicleState lastState = input.lastInputVehicleState;
        bool somewhatGrounded = vehicle.groundDetector.somewhatGrounded;
        float dt = Time.fixedDeltaTime;

        Vector3 localVel = vehicle.velocityTracker.Velocity;

        if (ShouldResetInputSpeed(input, state, lastState))
            throttle = 0f;
        
        ComputeThrottle(input, state, somewhatGrounded, out float targetSpeed, out float rate);
        throttle = Mathf.MoveTowards(throttle, targetSpeed, rate * dt);

        bool applyForwardForce = somewhatGrounded && state is not (VehicleState.Rotating or VehicleState.None) || localVel.z <= vehicle.mobility.steerVelocity;

        if (applyForwardForce)
        {
            float forwardForce = throttle * vehicle.mobility.zForceMultiplier;
            vehicle.hullRigidbody.AddRelativeForce(Vector3.forward * forwardForce, ForceMode.Force);
        }
        
        bool isMoving = state is not VehicleState.None;
        if (!somewhatGrounded || !isMoving)
        {
            localVel.z = Mathf.MoveTowards(localVel.z, 0f, vehicle.mobility.brakeDelta * dt);
        }
        
        vehicle.hullRigidbody.AddForce(vehicle.currentGravityForce * vehicle.hullRigidbody.mass * Vector3.down);

        localVel.z = Mathf.Clamp(localVel.z, -vehicle.mobility.backwardSpeed, vehicle.mobility.forwardSpeed);
        localVel.x *= Mathf.Exp(-vehicle.mobility.traction * dt);

        vehicle.hullRigidbody.linearVelocity = transform.TransformDirection(localVel) + GetCurrentExternalVelocity();
        input.SetLastInputState();

        SceneData.Label($"Input State: ", $"{state.ToString()}");
        SceneData.Label($"Target Speed: ", $"{targetSpeed}");
        float dv = GetDriftPercentage_DEBUG();
        SceneData.Label("Drift Velocity: ", $"{dv:F2}% | {(Mathf.Abs(localVel.x) < 1e-4f ? 0f : localVel.x):F2}");
    }
    
    /// Reset speed to stop sudden speed inversion or delay, and idle rotating push effect
    private bool ShouldResetInputSpeed(VehicleInputManager input, VehicleState state, VehicleState lastState)
    {
        // If moving backwards and was steering only (therefore moving forwards) last frame
        // If moving backwards and colliding with scenery (stops inputSpeed holding at -1 which causes delay when player when to move forward
        // If vehicle is rotating, but we are not trying to steer
        bool wasSteeringLastFrame = lastState == VehicleState.Rotating && vehicle.mobility.steerVelocity > 0f;
        bool escapingScenery = vehicle.stuckManager.touchingScenery && throttle > 0f;
        bool idlePivot = state == VehicleState.Rotating && input.moveInput == 0f;

        return (input.isMovingBackward && (wasSteeringLastFrame || escapingScenery)) || idlePivot;
    }
    
    /// <summary>
    /// Determine the throttle input value
    /// </summary>
    private void ComputeThrottle(VehicleInputManager input, VehicleState state, bool isGrounded, out float targetSpeed, out float rate)
    {
        AnimationCurve curve = GetAccelCurve(input.isMovingBackward);

        if (!isGrounded || state == VehicleState.None)
        {
            targetSpeed = 0f;
            rate = curve.Evaluate(throttle);
        }
        else if (state == VehicleState.Rotating)
        {
            targetSpeed = 1f;
            rate = vehicle.mobility.accelCurve.Evaluate(throttle);
        }
        else
        {
            targetSpeed = input.moveInput;
            rate = curve.Evaluate(throttle);
        }
    }

    public void AddExternalVelocity(Vector3 velocity, float duration)
    {
        externalVelocity = velocity;
        externalVelocityDuration = duration;
        externalVelocityTimer = duration;
    }
    
    private Vector3 GetCurrentExternalVelocity()
    {
        if (externalVelocityTimer <= 0f)
            return Vector3.zero;

        externalVelocityTimer -= Time.fixedDeltaTime;
        float t = Mathf.Clamp01(externalVelocityTimer / externalVelocityDuration);
        return externalVelocity * t;
    }
    
    /// <summary>
    /// Calculates what percentage of the vehicle's total movement is sliding sideways.
    /// </summary>
    public float GetDriftPercentage_DEBUG()
    {
        // 1. Get the local velocity vector
        Vector3 localVelocity = transform.InverseTransformDirection(vehicle.hullRigidbody.linearVelocity);
    
        // 2. Isolate sideways (X) speed and forward (Z) speed magnitude
        float sidewaysSpeed = Mathf.Abs(localVelocity.x);
        float totalMoveSpeed = new Vector2(localVelocity.x, localVelocity.z).magnitude;

        // Prevent dividing by zero if the vehicle is standing still
        if (totalMoveSpeed < 0.1f) return 0f;

        // 3. Ratio of sideways speed out of total velocity mapped to 0-100%
        return (sidewaysSpeed / totalMoveSpeed) * 100f;
    }

    public void Reset()
    {
        externalVelocity = Vector3.zero;
        externalVelocityDuration = 0;
        externalVelocityTimer = 0;
        
        throttle = 0F;
    }
}