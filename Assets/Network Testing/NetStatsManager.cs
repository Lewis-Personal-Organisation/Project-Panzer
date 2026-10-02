using System.Collections;
using System.Collections.Generic;
using Unity.Multiplayer.Tools.NetStatsMonitor;
using UnityEngine;

public class NetStatsManager : MonoBehaviour
{
    [SerializeField] RuntimeNetStatsMonitor statsMonitor;
    
    
    // Start is called before the first frame update
    void Start()
    {
        DontDestroyOnLoad(statsMonitor);
    }
}
