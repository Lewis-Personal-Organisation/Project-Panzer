using System;
using Unity.Netcode;

/*  Author: Lewis Dawson
 *  Description: Provides a self-contained binding functionality so all bindings can be contained
 *  within a single method call (no Apply or Bind methods outside of this class)
 */

[Serializable, GenerateSerializationForGenericParameter(0)]
public class NetworkVariableAdv<T> : NetworkVariable<T>
{
    /// Tracks the handlers bound to OnValueChanged, so we can unbind if needed
    private OnValueChangedDelegate bound;

    public NetworkVariableAdv(T value = default,
        NetworkVariableReadPermission readPerm = NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission writePerm = NetworkVariableWritePermission.Server) : base(value, readPerm, writePerm) { }

    /// <summary>
    /// Bind functionality to this NetworkVariable's OnValueChanged event
    /// </summary>
    /// <param name="handler"></param>
    public void Bind(OnValueChangedDelegate handler)
    {
        OnValueChanged += handler;
        bound += handler;
        handler(Value, Value);
    }

    /// <summary>
    /// Unbind all functionality assigned to the OnValueChanged event
    /// </summary>
    public void Unbind()
    {
        if (bound == null) return;
        
        foreach (OnValueChangedDelegate handler in bound.GetInvocationList())
            OnValueChanged -= handler;
        
        bound = null;
    }
}