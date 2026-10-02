using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Events;

public class VehicleBodyMover : LocalVehicleComponent
{
    [SerializeField] private LayerMask sceneryMask;
    [SerializeField] private Collider sceneryCollider;
    public HashSet<int> sceneryTouchingIDs = new HashSet<int>();
    
    [SerializeField, Sirenix.OdinInspector.ReadOnly] private float inputSpeed;
    
    // external velocity
    private Vector3 externalVelocity;
    private float externalVelocityTimer;
    private float externalVelocityDuration;
    public bool hasExternalVelocity => externalVelocityTimer > 0;
    
    public float RetainedVelocity
    {
        get => velocityMultiplier;
        set
        {
            value = Mathf.Clamp(value, 0, 1);
            velocityMultiplier = Mathf.Lerp(1, 0.80F, value);       // 0.9714% at 0.143
        }
    }
    private float velocityMultiplier = 1;
    
    private float TargetInputSpeed => vehicle.inputManager.moveInput switch
    {
        1 => 1,
        -1 => -1,
        _ => 0
    };
    
    
    /// <summary>
    /// Moves the tank based on its grounded state, input values and gravity
    /// </summary>
    public void MoveTank(bool partiallyGrounded)
    {
        if (partiallyGrounded)
        {
            switch (vehicle.inputManager.vehicleState)
            {
                case VehicleInputManager.TraversalState.MovingBackward or VehicleInputManager.TraversalState.MovingBackwardAndRotating:

                    bool resetInputSpeed = vehicle.inputManager.lastTraversalState == VehicleInputManager.TraversalState.Rotating && vehicle.mobility.steerVelocity > 0 ||
                                           sceneryTouchingIDs.Count > 0 && inputSpeed > 0;

                    if (resetInputSpeed)
                    {
                        inputSpeed = 0;
                        break;
                    }
                    
                    // // Reset input speed, so we don't move forwards immediately (velocity would be positive when steer velocity is applied)
                    // if (vehicle.inputManager.lastTraversalState == VehicleInputManager.TraversalState.Rotating && vehicle.mobility.steerVelocity > 0)
                    // {
                    //     inputSpeed = 0;
                    //     break;
                    // }
                    
                    // inputSpeed = Mathf.MoveTowards(inputSpeed, TargetInputSpeed, vehicle.mobility.backwardSpeedDelta * Time.deltaTime);
                    inputSpeed = Mathf.MoveTowards(inputSpeed, TargetInputSpeed, vehicle.mobility.accelBackCurve.Evaluate(inputSpeed) * Time.deltaTime);
                    Debug.Log($"Val {vehicle.mobility.accelBackCurve.Evaluate(inputSpeed)}");
                    break;

                case VehicleInputManager.TraversalState.MovingForward or VehicleInputManager.TraversalState.MovingForwardAndRotating:
                    inputSpeed = Mathf.MoveTowards(inputSpeed, TargetInputSpeed, vehicle.mobility.accelCurve.Evaluate(inputSpeed) * Time.deltaTime);
                    Debug.Log($"Val {vehicle.mobility.accelCurve.Evaluate(inputSpeed)}");
                    break;

                case VehicleInputManager.TraversalState.Rotating:
                    inputSpeed = Mathf.MoveTowards(inputSpeed, 1, vehicle.mobility.accelCurve.Evaluate(inputSpeed) * Time.deltaTime);
                    break;

                case VehicleInputManager.TraversalState.None:
                    inputSpeed = Mathf.MoveTowards(inputSpeed, 0, vehicle.mobility.brakeDelta * Time.deltaTime);
                    break;
            }
        }
        else
        {
            inputSpeed = Mathf.MoveTowards(inputSpeed, 0, vehicle.mobility.accelCurve.Evaluate(inputSpeed) * Time.deltaTime);
        }

        // SceneData.Label("Input Speed: ", $"{inputSpeed}", 10, 40, 550, 25, Color.black);

        // If Rotating, target speed more than allowed and velocity is higher than allowed
        if (vehicle.inputManager.vehicleState != VehicleInputManager.TraversalState.Rotating || vehicle.velocityTracker.z.velocity <= vehicle.mobility.steerVelocity)
        {
            vehicle.hullRigidbody.AddRelativeForce(Vector3.forward * inputSpeed * vehicle.mobility.zForceMultiplier, ForceMode.Force);
        }

        // Add Gravity
        vehicle.hullRigidbody.AddForce(vehicle.gravitationalForce * vehicle.hullRigidbody.mass * Vector3.down);
        
        // Get Local velocity as vector
        Vector3 localVelocity = transform.InverseTransformDirection(vehicle.hullRigidbody.velocity);
        
        // Clamp Z velocity
        localVelocity.z = Mathf.Clamp(
            localVelocity.z,
            -vehicle.mobility.backwardSpeed,
            vehicle.mobility.forwardSpeed
        );
        // SceneData.Label("Velocity: ", $"{vehicle.velocityTracker.z.Clamped(-vehicle.mobility.backwardSpeed, vehicle.mobility.forwardSpeed)}", 10, 60, 550, 25, Color.black);
        
        // Set the local velocity multiplier
        localVelocity.x *= RetainedVelocity;
        SceneData.Label("Retained Sideways Velocity: ", $"{GetDriftPercentage():F1}%");
        
        // Write back the new velocity
        vehicle.hullRigidbody.velocity = transform.TransformDirection(localVelocity) + GetCurrentExternalVelocity();

        vehicle.inputManager.SetLastInputState();
    }

    public void AddExternalVelocity(Vector3 velocity, float duration)
    {
        externalVelocity = velocity;
        externalVelocityDuration = duration;
        externalVelocityTimer = duration;
    }


    public void OnCustomCollisionEnter(OnCollisionDelegation collision)
    {
        if ((sceneryMask.value & 1 << collision.Collision.gameObject.layer) == 0)
            return;

        // Only register collidable IDs once
        if (sceneryTouchingIDs.Add(collision.Collision.gameObject.GetInstanceID()))
        {
            Debug.Log($"Added {collision.Collision.gameObject.name} to collision list", collision.Collision.gameObject);
        }
    }

    public void OnCustomCollisionExit(OnCollisionDelegation collision)
    {
        if ((sceneryMask.value & 1 << collision.Collision.gameObject.layer) == 0)
            return;

        // Only register collidable IDs once
        if (sceneryTouchingIDs.Remove(collision.Collision.gameObject.GetInstanceID()))
        {
            Debug.Log($"Removed {collision.Collision.gameObject.name} from collision list", collision.Collision.gameObject);
        }
    }
    
    private void OnCollisionEnter(Collision other) => OnCollisionEnterEvent?.Invoke(new OnCollisionDelegation(sceneryCollider, other));
    private void OnCollisionExit(Collision other) => OnCollisionExitEvent?.Invoke(new OnCollisionDelegation(sceneryCollider, other));
    
    [Tooltip("Which function should be called when Collision was entered.")]
    public UnityEvent<OnCollisionDelegation> OnCollisionEnterEvent;
    
    [Tooltip("Which function should be called when Collision was exited.")]
    public UnityEvent<OnCollisionDelegation> OnCollisionExitEvent;
    
    private Vector3 GetCurrentExternalVelocity()
    {
        if (externalVelocityTimer <= 0f)
            return Vector3.zero;

        externalVelocityTimer -= Time.deltaTime;
        float t = Mathf.Clamp01(externalVelocityTimer / externalVelocityDuration);
        return externalVelocity * t;
    }
    
    /// <summary>
    /// Calculates what percentage of the vehicle's total movement is sliding sideways.
    /// </summary>
    public float GetDriftPercentage()
    {
        // 1. Get the local velocity vector
        Vector3 localVelocity = transform.InverseTransformDirection(vehicle.hullRigidbody.velocity);
    
        // 2. Isolate sideways (X) speed and forward (Z) speed magnitude
        float sidewaysSpeed = Mathf.Abs(localVelocity.x);
        float totalMoveSpeed = new Vector2(localVelocity.x, localVelocity.z).magnitude;

        // Prevent dividing by zero if the vehicle is standing still
        if (totalMoveSpeed < 0.1f) return 0f;

        // 3. Ratio of sideways speed out of total velocity mapped to 0-100%
        return (sidewaysSpeed / totalMoveSpeed) * 100f;
    }
}