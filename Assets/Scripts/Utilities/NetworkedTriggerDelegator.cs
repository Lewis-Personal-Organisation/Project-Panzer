using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;

public class NetworkedTriggerDelegator : VehicleComponent
{
    public NetworkObject netObj;
    [SerializeField] private Collider caller;

    private void Awake()
    {
        if (!caller)
            caller = GetComponent<Collider>();
    }

    public void Disable()
    {
        OnTriggerEnterEvent = null;
        OnTriggerExitEvent = null;
        OnCollisionEnterEvent = null;
        OnCollisionExitEvent = null;
    }

    private void Start()
    {
        // HERE SO WE HAVE THE ENABLE/DISABLE INSPECTOR TICK BOX
    }

    // TRIGGER DELEGATION
    private void OnTriggerEnter(Collider other) => OnTriggerEnterEvent?.Invoke(new OnNetworkTriggerDelegation(netObj, caller, other));
    private void OnTriggerExit(Collider other) => OnTriggerExitEvent?.Invoke(new OnNetworkTriggerDelegation(netObj, caller, other));
    
    [Space(10)]
    [Tooltip("Which function should be called when trigger was entered.")]
    public UnityEvent<OnNetworkTriggerDelegation> OnTriggerEnterEvent;

    [Tooltip("Which function should be called when trigger was exited.")]
    public UnityEvent<OnNetworkTriggerDelegation> OnTriggerExitEvent;
    
    // COLLISION DELEGATION
    private void OnCollisionEnter(Collision other) => OnCollisionEnterEvent?.Invoke(new OnNetworkCollisionDelegation(netObj, caller, other));
    private void OnCollisionExit(Collision other) => OnCollisionExitEvent?.Invoke(new OnNetworkCollisionDelegation(netObj, caller, other));
    
    [Tooltip("Which function should be called when Collision was entered.")]
    public UnityEvent<OnNetworkCollisionDelegation> OnCollisionEnterEvent;
    
    [Tooltip("Which function should be called when Collision was exited.")]
    public UnityEvent<OnNetworkCollisionDelegation> OnCollisionExitEvent;
}

/// <summary>
/// Stores which collider triggered this call and which collider belongs to the other object.
/// </summary>
public struct OnNetworkCollisionDelegation
{
    /// <summary>
    /// Creates an OnTriggerDelegation struct.
    /// Stores which collider triggered this call and which collider belongs to the other object.
    /// </summary>
    /// <param name="owner">The Owning Network Object.</param>
    /// <param name="caller">The trigger collider which triggered the call.</param>
    /// <param name="collision">The Collision.</param>
    public OnNetworkCollisionDelegation(NetworkObject owner, Collider caller, Collision collision)
    {
        OwnerNetObj = owner;
        Caller = caller;
        Collision = collision;
    }

    /// <summary>
    /// The owning Network Object
    /// </summary>
    public NetworkObject OwnerNetObj { get; private set; }
    
    /// <summary>
    /// The trigger collider which triggered the call.
    /// </summary>
    public Collider Caller { get; private set; }

    /// <summary>
    /// The other collider.
    /// </summary>
    public Collision Collision { get; private set; }
}

/// <summary>
/// Stores which collider triggered this call and which collider belongs to the other object.
/// </summary>
public struct OnNetworkTriggerDelegation
{
    /// <summary>
    /// Creates an OnTriggerDelegation struct.
    /// Stores which collider triggered this call and which collider belongs to the other object.
    /// </summary>
    /// <param name="owner">The Owning Network Object of the Collider.</param>
    /// <param name="caller">The trigger collider which triggered the call.</param>
    /// <param name="other">The collider which belongs to the other object.</param>
    public OnNetworkTriggerDelegation(NetworkObject owner, Collider caller, Collider other)
    {
        OwnerNetObj = owner;
        Caller = caller;
        Other = other;
    }

    /// <summary>
    /// The owning Network Object
    /// </summary>
    public NetworkObject OwnerNetObj { get; private set; }
    
    /// <summary>
    /// The trigger collider which triggered the call.
    /// </summary>
    public Collider Caller { get; private set; }

    /// <summary>
    /// The other collider.
    /// </summary>
    public Collider Other { get; private set; }
}
