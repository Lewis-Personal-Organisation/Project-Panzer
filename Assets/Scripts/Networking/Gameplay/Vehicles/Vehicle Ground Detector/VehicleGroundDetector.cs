using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Serialization;

public enum Grounded
{
    Full,
    Partial,
    None
}

public class VehicleGroundDetector : LocalVehicleComponent
{
    [SerializeField] private Transform leftCastPoint;
    [SerializeField] private Transform rightCastPoint;
    [SerializeField] private float castDistance = 0.03F;
    public bool leftSideIsGrounded { get; private set; } = false;
    public bool rightSideIsGrounded { get; private set; } = false;
    private Vector3 lastFramePos;
    [SerializeField] private PhysicsMaterial physicsMaterial;

    public string left, right;
    [FormerlySerializedAs("groundedState")] public Grounded state;
    public bool somewhatGrounded => state is Grounded.Partial or Grounded.Full;
    

    public Color colour;
    public float x, y, w, h;
    public ScaleMode scaleMode;
    
    public void UpdateState()
    {
        // Check ground casts
        bool leftGroundedThisFrame = Physics.Raycast(leftCastPoint.position, leftCastPoint.forward, castDistance, LayerMask.GetMask("Ground", "PlayerAimDetectable"));
        bool rightGroundedThisFrame = Physics.Raycast(rightCastPoint.position, rightCastPoint.forward, castDistance, LayerMask.GetMask("Ground", "PlayerAimDetectable"));
        
        SceneData.Label($"Left Grounded: ", leftSideIsGrounded.ToString(), new SceneData.Args{colour = leftGroundedThisFrame ? new Color32(20, 83, 45, 255) : new Color32(153, 27, 27, 255)});
        SceneData.Label($"Right Grounded: ", rightSideIsGrounded.ToString(), new SceneData.Args{colour = rightGroundedThisFrame ? new Color32(20, 83, 45, 255) : new Color32(153, 27, 27, 255)});
        SceneData.Label($"Applied Gravity: ", vehicle.currentGravityForce.ToString(CultureInfo.CurrentCulture));
        
        
        // If state has not changed, return
        if (leftGroundedThisFrame == leftSideIsGrounded && rightGroundedThisFrame == rightSideIsGrounded) return;

        leftSideIsGrounded = leftGroundedThisFrame;
        rightSideIsGrounded = rightGroundedThisFrame;
        
        state = (leftSideIsGrounded, rightSideIsGrounded) switch
        {
            (true, true) => Grounded.Full,
            (true, false) or (false, true) => Grounded.Partial,
            (false, false) => Grounded.None,
        };

        physicsMaterial.bounciness = somewhatGrounded ? vehicle.mobility.physicsBounciness : 0;
    }
    
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawRay(leftCastPoint.position, leftCastPoint.forward * castDistance);
        Gizmos.DrawRay(rightCastPoint.position, rightCastPoint.forward * castDistance);
    }
}
