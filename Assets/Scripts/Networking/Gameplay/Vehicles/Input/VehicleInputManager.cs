using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Serialization;

public enum VehicleState
{
    None,
    Forward,
    Backward,
    BackAndRotating,
    ForAndRotating,
    Rotating,
};

public class VehicleInputManager : MonoBehaviour
{
    public float moveInput { get; private set; } = 0F;
    public float turnInputValue { get; private set; } = 0.0f;
    
    public int rotationInput => turnInputValue > 0 ? 1 : turnInputValue < 0 ? -1 : 0;
    public bool rotatingAndMoving => vehicleState is VehicleState.BackAndRotating or VehicleState.ForAndRotating;
    public bool isMovingBackward => vehicleState is VehicleState.Backward or VehicleState.BackAndRotating;
    public VehicleState vehicleState => (rotationInput, moveInput) switch
    {
        (0, 0) => VehicleState.None,
        (0, -1) => VehicleState.Backward,
        (-1 or 1, -1) => VehicleState.BackAndRotating,
        (0, 1) => VehicleState.Forward,
        (-1 or 1, 1) => VehicleState.ForAndRotating,
        (-1 or 1, 0) => VehicleState.Rotating,
        _ => VehicleState.None
    };
    public void SetLastInputState() => lastInputVehicleState = vehicleState;
    public VehicleState lastInputVehicleState;
    public float MouseXDelta => Input.GetAxis("Mouse X");
    public float MouseYDelta => Input.GetAxis("Mouse Y");
    public bool lmbPressed = false;
    
    
    private void Update()
    {
        moveInput = Input.GetAxisRaw("Vertical");
        turnInputValue = Input.GetAxis("Horizontal");
        lmbPressed = Input.GetMouseButtonDown(0);
    }

    private void OnDisable()
    {
        moveInput = 0;
        turnInputValue = 0;
        lmbPressed = false;
    }

    public void Reset()
    {
        moveInput = 0;
        turnInputValue = 0;
        enabled = true;
    }
}