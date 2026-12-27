using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Lobbies;
using UnityEditor.TerrainTools;
using UnityEngine;

public class GameplaySceneManager : Singleton<GameplaySceneManager>
{
    [SerializeField] private GameplayNetworkManager gameplayNetworkManagerPrefab;

    public bool didPlayerPressLeaveButton { get; private set; }
    
    [field: SerializeField] public Transform[] spawnPoints { get; private set; } = new Transform[4];
    [SerializeField] public TextMeshProUGUI timer;
    [SerializeField] List<Transform> rocketTargets = new List<Transform>();
    
    
    private new void Awake()
    {
        base.Awake();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
    }
    
    private void Start()
    {
        spawnPoints.Shuffle();

        if (!NetworkManager.Singleton)
        {
            // Local Testing
            #if UNITY_EDITOR
            GameplayUI.CountdownGroup.TogglePanels(false);
            #endif
            return;
        }
        
        // Null check for non-network testing
        if (NetworkManager.Singleton.IsServer)
        {
            GameplayNetworkManager.Instantiate(gameplayNetworkManagerPrefab);
        }
        
        // GameplayUI.Instance.UpdateScores();
    }

    public void SetCountdown(int seconds)
    {
        GameplayUI.CountdownGroup.SetCountdownTimer($"{seconds}");
    }
    
    public void ShowGameTimer(int seconds)
    {
        // sceneView.arenaUiOverlayPanelView.ShowGameTimer(seconds);
    }
    
    public void OnGameOver(DataStructs.GameResultsData results)
    {
        // Update player stats so they're available for the results Panel.
        // Note that we do not need to wait for async to finish writing as they won't be needed again until the
        // end of the next game anyway.
#pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
        CloudSaveManager.Instance.UpdatePlayerStats(results);
#pragma warning restore CS4014

        // Save off game results so they can be shown when we return to the main menu.
        // Note: This simplifies exiting the game since it can be gracefully-destructed right now without having
        // to worry about whether the host or client leaves first.
        UIManager.Instance.SetPreviousGameResults(results);
        // ServerlessMultiplayerGameSampleManager.instance.SetPreviousGameResults(results);
    }
    
    // private void OnServerStopped(bool wasHost)
    // {
    //     // This gets called on all clients when the server stops
    //     if (!NetworkManager.Singleton.IsServer)
    //     {
    //         Debug.Log("Server stopped - host quit!");
    //         HandleHostDisconnect();
    //     }
    // }

    private async void OnApplicationQuit()
    {
        // No shutdown if not networked
        if (LobbyManager.Instance == null || NetworkManager.Singleton == null)
            return;
        
        // Properly shutdown network if we are associating with other players
        await CleanupOnQuit();
    }

    private async Task CleanupOnQuit()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
            
            while (NetworkManager.Singleton.ShutdownInProgress)
                await Task.Yield();
        }
        
        if (LobbyManager.activeLobby != null && LobbyManager.activeLobby.HostId == AuthenticationService.Instance.PlayerId)
        {
            await LobbyService.Instance.DeleteLobbyAsync(LobbyManager.activeLobby.Id);
        }
        else if (LobbyManager.activeLobby != null)
        {
            await LobbyService.Instance.RemovePlayerAsync(LobbyManager.activeLobby.Id, AuthenticationService.Instance.PlayerId);
        }
    }

    /// <summary>
    /// Returns a random spawn Pos/Rot
    /// </summary>
    /// <returns></returns>
    public Pose GetRandomSpawnPose()
    {
        int rand = Random.Range(0, spawnPoints.Length);
        return new Pose(spawnPoints[rand].position, spawnPoints[rand].rotation);
    }

    public Pose GetSpawnPoint(int index)
    {
        return new Pose(spawnPoints[index].position, spawnPoints[index].rotation);
    }

    public Transform UnusedRocketTarget()
    {
        int rand =  Random.Range(0, rocketTargets.Count);
        Transform target = rocketTargets[rand];
        rocketTargets.RemoveAt(rand);
        return target;
    }
}