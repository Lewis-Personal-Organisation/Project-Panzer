using System.Collections;
using Sirenix.OdinInspector;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using Debug = UnityEngine.Debug;

[RequireComponent(typeof(Rigidbody))]
public class VehicleController : NetworkBehaviourExtended, IVehicleComponentToggleable
{
    public static VehicleController Instance { get; private set; }
    [SerializeField] private NetworkTransform netTransform;
    
    public VehicleWeaponController WeaponController => weaponController;

    public float currentRespawnTime = 3F;
    public float respawnTime = 3F;
    
    [Header("Core Components")]
    public VehicleMobility mobility;
    [field: SerializeField] public CameraController cameraController {get; private set;}
    [field: SerializeField] public VehicleInputManager inputManager {get; private set;}
    [field: SerializeField] public RigidBodyVelocityTracker velocityTracker {get; private set;}
    public VehicleGroundDetector groundDetector;
    public VehicleBodyMover bodyMover;
    [SerializeField] private VehicleBodyRotator bodyRotator;
    [SerializeField] private VehicleTurretRotator turretRotator;
    [SerializeField] private VehicleVFXController vfxController;
    [SerializeField] private VehicleTrackTextureScroller trackTextureScroller;
    [SerializeField] private VehicleWeaponController weaponController;
    public VehicleDefence defence;
    public VehicleStuckManager stuckManager;
    [SerializeField] private AudioListener audioListener;
    
    [Header("Transforms/Rigidbodies/Colliders")]
    public Rigidbody hullRigidbody;
    public BoxCollider triggerCollider;
    [field: SerializeField] public Transform hullBoneTransform {get; private set;}
    public Transform centerTransform;
    
    // [Header("Color offset")]
    // [Range(1, 12)]
    // private int teamColor = 1;
    
    internal float currentGravityForce;
    [SerializeField] private PhysicsMaterial physicsMaterial;
    
    [FormerlySerializedAs("bodyLean")] [Header("Lean Controllers")]
    public VehicleBodyLeanController bodyLeanController;
    [FormerlySerializedAs("weaponLean")] public VehicleWeaponLeanController weaponLeanController;
    
    [Header("Team Colour")]
    private Renderer[] paintMaterials;

    private readonly NetworkVariableAdv<int> netTeamColour = new(1);
    
    
    public static bool IsNetworked => NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
    
    public bool testing = false;

    private UnityAction OnFixedUpdate = null;

    [DisableIf("@!EditorApplication.isPlaying")]
    [Button(ButtonSizes.Medium), GUIColor(0.271F, 0.271F, 0.929F)]
    public void Revive()
    {
        inputManager.Reset();
        weaponController.Enable();
        turretRotator.Enable();
        defence.Enable();
        vfxController.aliveParticles.Value = true;
    }
    

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        
        // Shared!
        paintMaterials = transform.GetComponentsInChildren<Renderer>();
        netTeamColour.Bind((int oldVal, int newVal) =>
        {
            foreach (Renderer r in paintMaterials)
                r.material.SetFloat("_ColorOffset", newVal);
        });
        
        if (IsOwner)
        {
            OwnerSetup();
            // Debug.Log($"Player Object is {NetworkManager.Singleton.LocalClient.PlayerObject.gameObject.name}", gameObject);
            // Debug.Log($"VehicleController :: OnNetworkSpawn() :: IsLocalPlayer => {playerAvatar.IsLocalPlayer} (playerAvatar)", this.gameObject);
        }
        else
        {
            NonOwnerSetup();
        }
    }

    private void Awake()
    {
        if (testing && !IsNetworked)
        {
            OwnerSetup();
            inputManager.enabled = true;
        }
    }
    
    // [BurstCompile]
    private void FixedUpdate()
    {
        OnFixedUpdate?.Invoke();
    }

    /// <summary>
    /// The setup called on only the owning players client
    /// </summary>
    private void OwnerSetup()
    {
        Instance = this;
        
        Debug.Log($"VehicleController :: Setup :: Called! We are the owner", this.gameObject);

        if (!mobility)
        {
            Debug.LogError("VehicleController :: Setup :: Mobility field not set", this.gameObject);
        }
        
        cameraController = FindObjectOfType<CameraController>();
        
        if (cameraController)
            cameraController.Setup(this);
        
        weaponController.Setup(this);
        turretRotator.Setup(this);
        
        defence.Setup(this);
        
        if (vfxController)
            vfxController.Setup(this);
        
        stuckManager.Setup(this);

        audioListener.enabled = true;
        
        currentGravityForce = mobility.localGravity;
        physicsMaterial = Instantiate(mobility.physicsMaterial);

        OnFixedUpdate += Simulate;
    }

    private void NonOwnerSetup()
    {
        inputManager.enabled = false;
        velocityTracker.enabled = false;
        weaponController.enabled = false;
        turretRotator.enabled = false;
        stuckManager.enabled = false;
    }
    
    

    /// <summary>
    /// Process Vehicle components
    /// </summary>
    private void Simulate()
    {
        if (NetworkManager == null && !testing)
            Debug.LogError("VehicleController :: NetworkManager not set!");
        
        if (!IsOwner && !testing)
            return;
        
        // FIX FOR KINEMATIC BEING SET TRUE BY UNITY NETWORK
        // Should be optimized
        if (hullRigidbody.isKinematic)
        {
            hullRigidbody.isKinematic = false;
            Debug.Log("VehicleController :: hullRigidbody.isKinematic corrected!");
        }
        
        SceneData.Label($"Vehicle Stats", options:new SceneData.Args{ colour = new Color32(30, 41, 59, 255)});
        
        if (Input.GetKeyDown(KeyCode.Alpha9))
        {
            Instance.stuckManager.UnstickPlayerDebug();
        }
        
        velocityTracker.UpdateState();
        groundDetector.UpdateState();
        stuckManager.UpdateState();
        
        UpdateGravityState();
        
        // SceneData.Label("Can Rotate? ", $"{groundDetector.FullyGrounded}");
        if (groundDetector.state == Grounded.Full)
            bodyRotator.RotateTank();
        
        bodyMover.MoveTank();
        
        trackTextureScroller.ApplyTrackScroll();
        
        bodyLeanController.UpdateState();
        
        hullBoneTransform.localRotation = Quaternion.Euler(bodyLeanController.LeanX + weaponLeanController.LeanX, 0, bodyLeanController.LeanZ + weaponLeanController.LeanZ);;

        // Lifetime based on speed
        if (vfxController)
        {
            float speedAsT = Mathf.InverseLerp(mobility.forwardSpeed, 0, velocityTracker.z.velocity);
            vfxController.LerpLifetimeOptions(speedAsT, 0.2f);
        }
        
        // SceneData.Label("Vehicle Movement State: ", $"{inputManager.vehicleState}", 10, 550, 550, 25, Color.black);
        // SceneData.Label("Vehicle Tilt: ", $"{bodyLean.tilt}", 10, 575, 550, 25, Color.black);
    }
    
    public void PauseMenuDisable()
    {
        inputManager.enabled = false;
        weaponController.Disable();
        cameraController.takeOrbitInput = false;
    }
    
    public void PauseMenuEnable()
    {
        inputManager.enabled = true;
        weaponController.Enable();
        cameraController.takeOrbitInput = true;
    }

    /// <summary>
    /// Called when the player dies - stop systems
    /// </summary>
    public void Disable()
    {
        inputManager.enabled = false;
        weaponController.Disable();
        turretRotator.Disable();
        defence.Disable();
    }
    
    public void Destroy()
    {
        Debug.Log("PLAYER DESTROYED");
        Disable();
        vfxController.aliveParticles.Value = false;
        
        Instance.cameraController.TriggerDeathTint();
        
        StartCoroutine(RespawnCountdown());
    }

    public void Respawn()
    {
        Debug.Log("PLAYER RESPAWNED");
        vfxController.OnRespawn();
    }

    // Called when the player respawns. Reactivates systems
    public void Enable()
    {
        Debug.Log("PLAYER ENABLED");
        inputManager.enabled = true;
        weaponController.Enable();
        turretRotator.Enable();
        defence.Enable();
    }

    /// <summary>
    /// Enable core systems when countdown finishes
    /// </summary>
    public void OnGameStartEnable()
    {
        inputManager.enabled = true;
        turretRotator.Enable();
    }

    private IEnumerator RespawnCountdown()
    {
        while (currentRespawnTime > 0)
        {
            currentRespawnTime -= Time.deltaTime;
            yield return null;
        }
        currentRespawnTime = respawnTime;
        
        Pose pose = GameplaySceneManager.Instance.GetRandomSpawnPose();
        GameplayUI.RepositionUI.RepositionPlayer(pose, RepositionContext.Death);
        Debug.Log("PLAYER RESPAWNED");
    }

    private void UpdateGravityState()
    {
        if (groundDetector.state == Grounded.Full)
        {
            currentGravityForce = mobility.globalGravity;
            physicsMaterial.bounciness = mobility.physicsBounciness;
        }
        else if (groundDetector.state == Grounded.None)
        {
            if (!stuckManager.isStuck)
            {
                currentGravityForce = mobility.localGravity;
            }
            
            physicsMaterial.bounciness = 0;
        }
    }

    public void ResetAndReposition(Pose newPose)
    {
        inputManager.Reset();
        bodyMover.Reset();
        
        hullRigidbody.linearVelocity = Vector3.zero;        
        hullRigidbody.angularVelocity = Vector3.zero;
        hullRigidbody.ResetInertiaTensor();                 
        hullRigidbody.Sleep();
        
        netTransform.Teleport(newPose.position, newPose.rotation, netTransform.transform.localScale);
        // NOTE: MAY NEED TO CALL TELEPORT FOR SNAPPING TO NEW POSITION FOR NETWORK
        
        Physics.SyncTransforms();
        
        stuckManager.Reset();
    }

    public void SetTeamColour(int colourIndex)
    {
        if (IsServer) netTeamColour.Value = colourIndex;
    }
}