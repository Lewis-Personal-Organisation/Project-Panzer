using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

[Serializable]
public class HitDebug
{
    public Vector3 point;
    public Vector3 fromPos;
    public Vector3 toPos;
    public bool didRotate;
    public Extensions.ReflectResult reflectResult;
    public float timer = 200F;
}

public class VehicleDefence : NetworkedVehicleComponent, IVehicleComponentToggleable
{
    [SerializeField] private VehicleArmour vehicleArmour;
    [SerializeField] private TriggerDelegator triggerDelegator;
    [SerializeField] private float health = 100;
    [SerializeField] private LayerMask shellMask;
    public float minAngleForRicochet = 0;
    private int hitsTaken = 0;

    public float debugRayDistance = 3;
    public float debugSphereSize;

    public List<HitDebug> hits = new List<HitDebug>();
    
    
    
    public void Enable()
    {
        triggerDelegator.enabled = true;
        health = 100;
    }

    public void Disable()
    {
        triggerDelegator.enabled = false;
    }
    
    public void Setup(VehicleController owner)
    {
        vehicle = owner;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha0))
        {
            vehicle.cameraController.Shake(vehicleArmour.OnHitEnemyShakeParams);
            TakeDamageLocal(Extensions.BoxColliderHitSide.Front, 55);
        }
    }
    
    private void OnDrawGizmos()
    {
        for (int i = 0; i < hits.Count; i++)
        {
            if (hits[i].timer > 0)
            {
                if (hits[i].point != Vector3.zero)
                {
                    Gizmos.color = hits[i].didRotate ? Color.magenta : Color.red;
                    Gizmos.DrawWireSphere(hits[i].point, .2F);
                }

                if (hits[i].didRotate)
                {
                    Gizmos.color = Color.yellow;
                    Gizmos.DrawLine(hits[i].fromPos, hits[i].toPos);
                    Gizmos.color = Color.red;
                    Gizmos.DrawRay(hits[i].toPos, hits[i].reflectResult.direction * debugRayDistance);
                }

                hits[i].timer -= EditorApplicationUpdater.DeltaTime;
            }
        }

        for (int i = hits.Count - 1; i > -1; i--)
        {
            if (hits[i].timer <= 0)
                hits.RemoveAt(i);
        }
    }

    public void CustomOnTriggerEnterLocalOnly(OnTriggerDelegation triggerEvent)
    {
        if ((shellMask.value & 1 << triggerEvent.Other.gameObject.layer) != 0)
        {
            Transform shellTransform = triggerEvent.Other.transform;
            Vector3 shellPosition = shellTransform.position;
            shellTransform.root.TryGetComponent(out WeaponAmmoBehaviour ammo);
            
            HitDebug hit = new HitDebug();
            hit.point = shellPosition;
            hit.fromPos = shellPosition + -shellTransform.forward * debugRayDistance;
            hit.toPos = shellPosition;
            
            // Reflect the target transform if its hits our Box Collider at or above ricochet angle
            Extensions.ReflectResult reflectResult = ((BoxCollider)triggerEvent.Caller).ReflectResultForDirection(shellPosition, shellTransform.forward, minAngleForRicochet);
            hit.reflectResult = reflectResult;
            
            // SceneData.Label("Last bullet Ricochet?: ", $"{reflectResult.didRicochet} - {reflectResult.direction}");

            if (reflectResult.ricochet)
            {
                // Check if not near 0
                if (reflectResult.direction.sqrMagnitude > 0.001f)
                {
                    ammo.RotateWithReflectionLocal(reflectResult.direction.normalized);
                    vehicle.cameraController.Shake(vehicleArmour.OnRicochetEnemyShakeParams);
                    Debug.Log($"Server :: Shell reflected - Direction: {reflectResult.direction.normalized}");
                    hit.didRotate = true;
                }
            }
            else
            {
                Debug.Log($"VehicleDefence :: We took a hit from {ammo.spawnData.Value.OwnerName}");
                
                if (TakeDamage(reflectResult.hitSide, ammo.baseDamage))
                {
                    vehicle.Destroy();
                }
                
                vehicle.cameraController.Shake(vehicleArmour.OnHitEnemyShakeParams);
                hit.didRotate = false;
            }
            
            hits.Add(hit);
        }
    }
    
    /// <summary>
    /// Called by the Trigger Delegator to handle the shell trigger event on both Shooter and Defender tanks
    /// </summary>
    /// <param name="hitEvent"></param>
    public void OnNetworkTriggerEnter(OnNetworkTriggerDelegation hitEvent)
    {
        // Return if not networked, non-matching layer, no ammo component, or a self-hit
        if (!VehicleController.IsNetworked ||
            (shellMask.value & 1 << hitEvent.Other.gameObject.layer) == 0 ||
            !hitEvent.Other.transform.root.TryGetComponent(out WeaponAmmoBehaviour ammo) || 
            ammo.OwnerClientId == hitEvent.OwnerNetObj.OwnerClientId)
            return;
        
        bool isLocalDefender = vehicle != null;           // Defender - the local defender vehicle being hit by a remote shell
        bool isLocalShooter = !vehicle && ammo.IsOwner;    // Shooter - the local shooters shell hitting a remote vehicle
        
        if (!isLocalDefender && !isLocalShooter)
            return;

        string x = isLocalDefender ? "Defender" : isLocalShooter ? "Shooter" : "";
        
        if (IsLocalPlayer)
            Debug.Log($"We are the local player ({x})");
        
        // Reflect the target transform if its hits our Box Collider at or above ricochet angle
        Extensions.ReflectResult hitResult = ((BoxCollider)hitEvent.Caller).ReflectResultForDirection(ammo.transform.position, 
            ammo.transform.forward, 
            minAngleForRicochet);
        
        Debug.Log($"We (Local {x}) processed hit: {(hitResult.ricochet ? "Deflected" : "Absorbed")} | Angle: {hitResult.hitAngle} | Side: {hitResult.hitSide}");
        
        if (isLocalShooter)
        {
            ShooterRotateAndDeflect(hitResult, hitEvent.OwnerNetObj, ammo);
        }
        else
        {
            DefenderTakeDamage(hitResult, ammo);
        }

        if (hitResult.ricochet)
            return;
        
        // Consume ammo if non-ricochet
        ammo.ToggleVisuals(false);
        ammo.IncreaseUseAmountServerRPC();
    }

    /// <summary>
    /// As the shooter, send a RPC to defending client to alert them of deflected hit.
    /// Also rotate the shell according to its new direction
    /// </summary>
    /// <param name="newDirection"></param>
    /// <param name="defenderNetObj"></param>
    /// <param name="ammo"></param>
    private void ShooterRotateAndDeflect(Extensions.ReflectResult result, NetworkObject defenderNetObj, WeaponAmmoBehaviour ammo)
    {
        if (!result.ricochet)
            return;
        
        // Verify the defender isn't the shooter
        if (defenderNetObj.OwnerClientId != ammo.OwnerClientId)
        {
            NotifyDeflectServerRpc(defenderNetObj.NetworkObjectId);
        }
                
        ammo.RotateWithOwner(result.direction.normalized);
    }

    /// <summary>
    /// As the defender, take a non-deflecting hit with damage and manage death
    /// </summary>
    /// <param name="ammo"></param>
    /// <param name="side"></param>
    private void DefenderTakeDamage(Extensions.ReflectResult result, WeaponAmmoBehaviour ammo)
    {
        if (result.ricochet && result.direction.sqrMagnitude > 0.001f)
            return;
        
        GameplayUI.Notifications.NotifySelf($"{ammo.spawnData.Value.OwnerName.Value} hit {GameplayNetworkManager.LocalPlayerNetworkAvatar.name}");
        vehicle.cameraController?.Shake(vehicleArmour.OnHitEnemyShakeParams);

        bool playerDied = TakeDamage(result.hitSide, ammo.baseDamage);
                
        if (playerDied)
            GameplayUI.Notifications.NotifyAllPlayers($"{ammo.spawnData.Value.OwnerName.Value} destroyed {GameplayNetworkManager.LocalPlayerNetworkAvatar.name}");
    }

    /// <summary>
    /// Verify the defender has a defence component and process actions for a deflected hit
    /// </summary>
    /// <param name="defenderNetObjectId"></param>
    [Rpc(SendTo.Server)]
    private void NotifyDeflectServerRpc(ulong defenderNetObjectId)
    {
        if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(defenderNetObjectId, out NetworkObject defenderNetObj))
            return;

        if (defenderNetObj.TryGetComponent(out VehicleDefence defence))
        {
            defence.DeflectOwnerRpc();
        }
        else
        {
            Debug.LogError($"{defenderNetObjectId} does not have a VehicleDefence component!");
        }
    }
    
    /// <summary>
    /// Processes actions for a deflected hit as a Defender
    /// </summary>
    [Rpc(SendTo.Owner)]
    private void DeflectOwnerRpc()
    {
        Debug.Log($"We deflected a shell as client!");
        vehicle?.cameraController?.Shake(vehicleArmour.OnRicochetEnemyShakeParams);
    }
    

    /// <summary>
    /// Causes this vehicle to take damage. Returns whether the damage destroyed this vehicle
    /// </summary>
    private bool TakeDamage(Extensions.BoxColliderHitSide side, float baseDamage)
    {
        // Get the thickness for the side of vehicle that was hit
        float thickness = vehicleArmour.GetThickness(side);
        float damage = baseDamage - thickness * 0.075F;         // base 25 dmg subtract (80 * 0.075) => 6 = 19
        health = Mathf.Clamp(health - damage, 0F, 100);
        
        // Activate FX
        // switch (side)
        // {
        //     case Extensions.TankSide.Front:
        //         break;
        //     case Extensions.TankSide.Right:
        //         break;
        //     case Extensions.TankSide.Back:
        //         break;
        //     case Extensions.TankSide.Left:
        //         break;
        // }
        
        Debug.Log($"Hit taken! => Side {side} | Damage: {damage} | New Health: {health}");

        if (!(health <= 0F)) 
            return false;
        
        vehicle.Destroy();
        return true;
    }

    private void TakeDamageLocal(Extensions.BoxColliderHitSide side, float baseDamage)
    {
        // Get the thickness for the side of vehicle that was hit
        float thickness = vehicleArmour.GetThickness(side);
        float damage = baseDamage - thickness * 0.075F;         // base 25 dmg subtract (80 * 0.075) => 6 = 19
        health = Mathf.Clamp(health - damage, 0F, 100);
        
        Debug.Log($"Hit taken! => Side hit: {side} | Damage: {damage} | New Health: {health}");

        if (health <= 0F)
        {
            vehicle.Destroy();
        }
    }
}
