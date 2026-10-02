using UnityEngine;

public interface IDebuggable
{
    [field: SerializeField] public bool DebugMode { get; set; }
}
