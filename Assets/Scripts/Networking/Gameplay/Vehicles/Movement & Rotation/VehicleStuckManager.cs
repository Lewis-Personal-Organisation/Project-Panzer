

using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Events;
public class VehicleStuckManager : NetworkedVehicleComponent
{
    [SerializeField] private Collider sceneryCollider;
    [SerializeField] private LayerMask sceneryMask;
    
    public float minPos = 0;
    public bool isStuck = false;
    public bool isMoving = false;
    
    public Vector3 stuckSpacePadding;
    private Bounds bounds;
    private quaternion boundsRotation;
    private bool spaceBuilt;
    public float trappedTimer = 0;
    public float trappedTimerMax;
    
    public float stuckTimer = 0;
    public float stuckTimerMax = 4F;
    public float stuckTime;
    public float stuckHelperTime;

    private Vector3 safePosition;
    private Quaternion safeRotation;
    public float safePositionTimer = 0;
    public Transform safePosMarker;
    
    private HashSet<EntityId> sceneryTouchingIDs = new HashSet<EntityId>();
    public bool touchingScenery => sceneryTouchingIDs.Count > 0;
    
    private void OnCollisionEnter(Collision other) => OnCollisionEnterEvent?.Invoke(new OnCollisionDelegation(sceneryCollider, other));
    private void OnCollisionExit(Collision other) => OnCollisionExitEvent?.Invoke(new OnCollisionDelegation(sceneryCollider, other));
    
    [Tooltip("Which function should be called when Collision was entered.")]
    public UnityEvent<OnCollisionDelegation> OnCollisionEnterEvent;
    
    [Tooltip("Which function should be called when Collision was exited.")]
    public UnityEvent<OnCollisionDelegation> OnCollisionExitEvent;
    
    
    public void Setup(VehicleController vehicleController)
    {
        vehicle = vehicleController;
        safePosition = vehicle.transform.position;
        safeRotation = vehicle.transform.rotation;

#if UNITY_EDITOR
        GameObject safePosGO = GameObject.Find("Safe Pos DEBUG");
        if (safePosGO)
            safePosMarker = safePosGO.transform;
#endif
    }
    
    public void OnCustomCollisionEnter(OnCollisionDelegation collision)
    {
        if ((sceneryMask.value & 1 << collision.Collision.gameObject.layer) == 0)
            return;

        // Only register collidable IDs once
        if (sceneryTouchingIDs.Add(collision.Collision.gameObject.GetEntityId()))
        {
            // Debug.Log($"Added {collision.Collision.gameObject.name} to collision list", collision.Collision.gameObject);
        }
    }

    public void OnCustomCollisionExit(OnCollisionDelegation collision)
    {
        if ((sceneryMask.value & 1 << collision.Collision.gameObject.layer) == 0)
            return;

        // Only register collidable IDs once
        if (sceneryTouchingIDs.Remove(collision.Collision.gameObject.GetEntityId()))
        {
            // Debug.Log($"Removed {collision.Collision.gameObject.name} from collision list",
            //     collision.Collision.gameObject);
        }
    }
    
    public void UpdateState()
    {
        // Don't manage non-owner objects or if the Player has external velocity applied
        if (!IsOwner || VehicleController.Instance.bodyMover.hasExternalVelocity)
            return;
        
        // Safe Position Caching - Cache a safe position only when we are moving, aren't stuck and a sweeptest is made

        if (isMoving && !isStuck)
        {
            if (safePositionTimer < stuckTimerMax)
            {
                safePositionTimer += Time.fixedDeltaTime;
            }
            else
            {
                BoxCollider collider = vehicle.triggerCollider;
                Vector3 halfExtents = Vector3.Scale(collider.size * 0.5f, collider.transform.lossyScale);

                bool overlap = Physics.CheckBox(collider.transform.TransformPoint(collider.center), halfExtents * 1.5F,
                    collider.transform.rotation, sceneryMask, QueryTriggerInteraction.Ignore);

                // DEBUG
                // Collider[] hits = Physics.OverlapBox(
                //     collider.transform.TransformPoint(collider.center),
                //     halfExtents * 1.5F,
                //     collider.transform.rotation,
                //     sceneryMask,
                //     QueryTriggerInteraction.Ignore
                // );
                //
                // for (int i = 0; i < hits.Length; i++)
                // {
                //     Debug.Log(hits[i].gameObject.name, hits[i].gameObject);
                // }

                // Debug.Log(overlap);

                if (!overlap)
                {
                    safePosition = vehicle.transform.position;
                    safeRotation = vehicle.transform.rotation;

                    if (safePosMarker != null)
                        safePosMarker.position = safePosition;

                    safePositionTimer = 0;
                }
            }
        }


        // Stuck Detection
        // 1. Pinned - Stuck in position but trying to move
        // 2. Trapped - Stuck within confines of a small space over time
        isMoving = vehicle.velocityTracker.x.absVelocity >= minPos || 
                   vehicle.velocityTracker.y.absVelocity >= minPos || 
                   vehicle.velocityTracker.z.absVelocity >= minPos;
        
        isStuck = IsPinned() || IsTrapped();

        Color displayColour = isStuck ? new Color32(153, 27, 27, 255) : new Color32(20, 83, 45, 255);
        SceneData.Label($"Stuck: ", isStuck ? $"True - {(IsPinned() ? "Pinned" : "Trapped")} Angle: {Vector3.SignedAngle(transform.forward, Vector3.forward, Vector3.up):F2}" : "False", new SceneData.Args { colour = displayColour });
        
        // If stuck, increase timer. Once met, allow reposition timer in menu
        if (isStuck)
        {
            stuckTimer = Mathf.Clamp(stuckTimer + Time.fixedDeltaTime, 0 , stuckTimerMax);
            stuckTime = Time.time;

            if (stuckTimer >= stuckTimerMax && !GameplayUI.PauseMenu.showRepositionOption)
            {
                GameplayUI.PauseMenu.showRepositionOption = true;
                Debug.Log("Showing Repos option");
                return;
            }
        }
        else
        {
            stuckTimer = 0;
        }
        
        // Disbale Pause Menu reposition option after time limit
        if (GameplayUI.PauseMenu.showRepositionOption && Time.time > stuckTime + stuckHelperTime)
        {
            GameplayUI.PauseMenu.showRepositionOption = false;
            Debug.Log("Hiding Repos option");
        }
    }

    public void UnstickPlayer()
    {
        GameplayUI.RepositionUI.RepositionPlayer(new Pose(safePosition, safeRotation), RepositionContext.Stuck);
    }

    public void UnstickPlayerDebug()
    {
        Pose pose = GameplaySceneManager.Instance.GetSpawnPoint(0);
        GameplayUI.RepositionUI.RepositionPlayer(pose, RepositionContext.Stuck);
    }

    private void OnDrawGizmos()
    {
        if (spaceBuilt && Application.isPlaying)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(bounds.center, bounds.size);
            
            Gizmos.color = Color.cyan;
            BoxCollider collider = vehicle.triggerCollider;
            Matrix4x4 prevMatrix = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(
                collider.transform.position,
                collider.transform.rotation,
                collider.transform.lossyScale
            );
            
            Gizmos.DrawWireCube(collider.center, collider.size * 1.5F);
            Gizmos.matrix = prevMatrix;
        }
    }

    /// <summary>
    /// Return whether the player is pinned in place, against scenery
    /// </summary>
    /// <returns></returns>
    private bool IsPinned()
    {
        return !isMoving && touchingScenery && vehicle.inputManager.vehicleState != VehicleState.None;
    }

    /// <summary>
    /// Calculates whether the player is trapped
    /// </summary>
    /// <returns></returns>
    private bool IsTrapped()
    {
        if (!isMoving)
        {
            trappedTimer = 0;
            spaceBuilt = false;
            return false;
        }
        
        if (!spaceBuilt)
            BuildTrapSpace();

        // Check if the build space contains the player pos
        if (bounds.Contains(vehicle.centerTransform.position))
        {
            trappedTimer += Time.fixedDeltaTime;
            return trappedTimer >= trappedTimerMax;
        }
        else
        {
            trappedTimer = 0;
            spaceBuilt = false;
            return false;
        }
    }

    
    /// <summary>
    /// Builds the space the player is trapped in, with padding
    /// </summary>
    private void BuildTrapSpace()
    {
        bounds = new Bounds(vehicle.centerTransform.position, stuckSpacePadding * 2);
        boundsRotation = vehicle.centerTransform.rotation;
        spaceBuilt = true;
    }

    /// <summary>
    /// Resets our state to freshly-spawned state
    /// </summary>
    public void Reset()
    {
        safePosition = vehicle.transform.position;
        safeRotation = vehicle.transform.rotation;
        sceneryTouchingIDs.Clear();
        isMoving = false;
        isStuck = false;
        stuckTimer = 0;
        safePositionTimer = 0;
        trappedTimer = 0;
        spaceBuilt = false;
    }
}
