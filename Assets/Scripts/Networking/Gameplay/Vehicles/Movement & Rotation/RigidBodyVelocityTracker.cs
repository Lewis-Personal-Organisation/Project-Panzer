using System;
using UnityEngine;
using UnityEngine.Serialization;

public class RigidBodyVelocityTracker : LocalVehicleComponent
{
    [System.Serializable]
    public class VelocityAxisData
    {
        public bool trackValue = false;
        [SerializeField] float deadZone = 0.01F;
        [field: SerializeField] public float velocity { get; private set; }
        [field: SerializeField] public float absVelocity => Mathf.Abs(velocity);
        
        
        [field: SerializeField] public float delta { get; private set; }
        [field: SerializeField] public float absoluteDelta { get; private set; }
        [field: SerializeField] public float normalisedDelta { get; private set; }
        
        [field: SerializeField] public float deltaWithDeadzone { get; private set; }
        [field: SerializeField] public float absoluteDeltaWithDeadzone { get; private set; }
        [field: SerializeField] public float normalisedDeltaWithDeadzone { get; private set; }
        
        [field: SerializeField] public float lastVelocity { get; private set; }
        
        public float Clamped(float min, float max) => Mathf.Clamp(velocity, min, max);
        
        internal void Update(float newVelocity)
        {
            velocity = newVelocity;
            
            // Calculate the change since last frame
            delta = velocity - lastVelocity;
            absoluteDelta = Mathf.Abs(delta);
            normalisedDelta = delta > 0 ? 1 : delta < 0 ? -1 : 0;

            if (absoluteDelta < Mathf.Abs(deadZone))
            {
                deltaWithDeadzone = 0f;
                absoluteDeltaWithDeadzone = 0f;
                normalisedDeltaWithDeadzone = 0f;
            }
            else
            {
                deltaWithDeadzone = delta;
                absoluteDeltaWithDeadzone = absoluteDelta;
                normalisedDeltaWithDeadzone = normalisedDelta;
            }
        
            // Store current for next frame
            lastVelocity = velocity;
        }
    }
    
    [field: SerializeField] public Rigidbody rb { get; private set; }

    [field: SerializeField] public Vector3 Velocity
    {
        get
        {
            if (!(x.trackValue && y.trackValue && z.trackValue))
                Debug.LogWarning("RigidBodyVelocityTracker :: All values are used but not tracked!");
            
            return new Vector3(x.velocity, y.velocity, z.velocity);
        }
    }

    [field: SerializeField] public Vector3 AbsoluteVelocity => Velocity.Abs();

    public VelocityAxisData x = new VelocityAxisData();
    public VelocityAxisData y = new VelocityAxisData();
    public VelocityAxisData z = new VelocityAxisData();
    

    private new void Awake()
    {
        base.Awake();
    }

    public void UpdateState()
    {
        if (!enabled) return;
        if (!x.trackValue && !y.trackValue && !z.trackValue) return;

        Vector3 velocity = rb.linearVelocity;
        
        if (x.trackValue)
        {
            x.Update(Vector3.Dot(velocity, transform.right));
        }

        if (y.trackValue)
        {
            y.Update(Vector3.Dot(velocity, transform.up));
        }

        if (z.trackValue)
        {
            z.Update(Vector3.Dot(velocity, transform.forward));
        }
    }
}