/*  This script provides a convenient way to display Local or Networked on-screen
 *  Notifications for players. A message can be sent by any player, and is
 *  received by all players, including the server's client.
 */

using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;

#if UNITY_EDITOR
[ExecuteAlways]
#endif

[DisallowMultipleComponent]
public class GameplayNotifications : NetworkBehaviour
{
    [System.Serializable]
    public class TextElementController
    {
        public enum State
        {
            FadeIn,
            FadeOut
        }

        public TextElementController(TextMeshProUGUI textElementMeshElement, string text, float alpha, float fadeOutTime, Vector2 spawnPos)
        {
            this.textElement = textElementMeshElement;
            Set(text, alpha, fadeOutTime, spawnPos);
        }

        public void Set(string text, float alpha, float fadeOutTime, Vector2 spawnPos)
        {
            textElement.text = text;
            textElement.alpha = alpha;
            textElement.rectTransform.anchoredPosition = spawnPos;
            waitTimeForFadeOut = fadeOutTime;
            state = State.FadeIn;
        }

        public State state;
        public TextMeshProUGUI textElement;
        public float waitTimeForFadeOut;
        [SerializeField] private float alphaTarget;
    }

    [SerializeField] private Canvas canvas;
    public TextMeshProUGUI textElementPrefab;
    [SerializeField] public Vector2 spawnPos;
    [SerializeField] public Vector2 spawnSize;
    [SerializeField] private float moveSpeed = 1F;
    [SerializeField] private float messageMargin = 3F;
    [SerializeField] private float defaultExpiryTime = 1F;      // The default time before a text element begins to fade
    [SerializeField] private float fadeSpeed;
    
    [SerializeField] private List<TextElementController> queuedElements = new List<TextElementController>();
    [SerializeField] private List<TextElementController> activeElements = new List<TextElementController>();
    [SerializeField] private List<TextElementController> inactiveElements = new List<TextElementController>();

    private float lastElementDistance => Vector2.Distance(spawnPos, activeElements[^1].textElement.rectTransform.anchoredPosition);
    private bool clearToSpawn => lastElementDistance > activeElements[^1].textElement.rectTransform.sizeDelta.y + messageMargin;

    
    private void Awake()
    {
        Setup();
    }

    public void Setup()
    {
        inactiveElements.Clear();
        TextMeshProUGUI[] textItems = canvas.GetComponentsInChildren<TextMeshProUGUI>(true);
        spawnPos = textItems[0].rectTransform.anchoredPosition;
        for (int i = 0; i < textItems.Length; i++)
        {
            inactiveElements.Add(new TextElementController(textItems[i], "", 0, defaultExpiryTime, spawnPos));
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            NotifyPlayer("Test Message!", (ulong)GameplayNetworkManager.playerAvatars.RandomElementExcludingIndex(GameplayNetworkManager.localIndex).netIndex.Value);    
        }

        if (Input.GetKeyDown(KeyCode.Slash))
        {
            NotifyServer("To Server Message!");
        }
        
        if (Application.isPlaying)
        {
            // DEBUG
            if (Input.GetKey(KeyCode.LeftControl) && Input.GetKeyDown(KeyCode.M))
            {
                NotifyAllPlayers($"Debug Message | Time: {(int)Time.time}!");
            }
            
            // If we are waiting to spawn, try spawning if area is clear
            if (queuedElements.Count > 0)
            {
                if (activeElements.Count == 0 || (activeElements.Count > 0 && clearToSpawn))
                {
                    activeElements.Add(queuedElements[0]);
                    queuedElements.RemoveAt(0);
                    activeElements[^1].textElement.gameObject.SetActive(true);
                }
            }

            // Change state of each element
            for (int i = 0; i < activeElements.Count; i++)
            {
                // FADE IN
                if (activeElements[i].state == TextElementController.State.FadeIn)
                {
                    // Alpha up
                    if (activeElements[i].textElement.alpha < 255F)
                        activeElements[i].textElement.alpha = Mathf.Clamp(activeElements[i].textElement.alpha += Time.deltaTime * fadeSpeed, 0F, 1F);
                    
                    // On-screen time decrease
                    if ((activeElements[i].waitTimeForFadeOut -= Time.deltaTime) <= 0)
                        activeElements[i].state = TextElementController.State.FadeOut;
                    
                }
                // FADE OUT
                else
                {
                    // Decrease alpha
                    activeElements[i].textElement.alpha = Mathf.Clamp(activeElements[i].textElement.alpha -= Time.deltaTime * fadeSpeed, 0F, 1F);

                    if (activeElements[i].textElement.alpha <= 0)
                    {
                        Debug.Log($"Moving to inactive: {activeElements[i].textElement.gameObject.name}", activeElements[i].textElement.gameObject);
                        activeElements[i].textElement.alpha = 0;
                        activeElements[i].textElement.gameObject.SetActive(false);
                        inactiveElements.Add(activeElements[i]);
                        activeElements.RemoveAt(i);
                        continue; // Skip this items movement below, as it doesn't exist in List!
                    }
                }

                // MOVEMENT
                activeElements[i].textElement.rectTransform.anchoredPosition += Vector2.up * (moveSpeed * Time.deltaTime);
            }
        }
    }

    /// <summary>
    /// Request a network notification message to all players. Fallback to local message
    /// </summary>
    public void NotifyAllPlayers(string message)
    {
        if (!IsSpawned || !NetworkManager.Singleton)
        {
            Debug.LogWarning($"We aren't spawned, or we aren't in a MP session");
            NotifyAllPlayersInternalServerRPC(message);
        }
        else
            NotifyLocalPlayer(message);
    }
    
    /// <summary>
    /// Notify a specific player with a message, from our Client
    /// </summary>
    public void NotifyPlayer(string message, ulong playerID)
    {
        SendMessageToClientsServerRPC(message, playerID);
    }

    public void NotifySelf(string message)
    {
        NotifyLocalPlayer(message);
    }

    /// <summary>
    /// Notify the server with a message
    /// </summary>
    /// <param name="message"></param>
    public void NotifyServer(string message)
    {
        SendMessageToServerRPC(message);
    }
    
    /// <summary>
    /// Logs the message the server recieved
    /// </summary>
    [Rpc(SendTo.Server)]
    public void SendMessageToServerRPC(string message, RpcParams rpcParams = default)
    {
        Debug.Log($"{rpcParams.Receive.SenderClientId} said '{message}'");
    }
    
    /// <summary>
    /// Notify the targeted client of the message passed to us (server) from sending client
    /// </summary>
    [Rpc(SendTo.Server)]
    public void SendMessageToClientsServerRPC(string message, ulong playerID, RpcParams rpcParams = default)
    {
        RpcParams sendParams = RpcTarget.Single(playerID, RpcTargetUse.Temp);
        DirectMessageRPC($"Client {rpcParams.Receive.SenderClientId}", message, sendParams);
    }
    
    /// <summary>
    /// Log the recieved message and client ID
    /// </summary>
    [Rpc(SendTo.SpecifiedInParams)]
    private void DirectMessageRPC(string senderLabel, string message, RpcParams rpcParams = default)
    {
        Debug.Log($"{senderLabel} said '{message}'");
    }
    
    /// <summary>
    /// Call to schedule a message popup
    /// </summary>
    private void NotifyLocalPlayer(string text)
    {
        // Re-use pooled elements
        if (inactiveElements.Count > 0)
        {
            inactiveElements[0].Set(text, 0, defaultExpiryTime, spawnPos);
            queuedElements.Add(inactiveElements[0]);
            inactiveElements.RemoveAt(0);
        }
        // Spawn an element
        else
        {
            TextMeshProUGUI textElement = Instantiate(textElementPrefab, canvas.transform);
            TextElementController controller = new TextElementController(textElement, text, 0, defaultExpiryTime, spawnPos);
            queuedElements.Add(controller);
        }
    }
    
    /// <summary>
    /// Queues a Gameplay Notification for the server. Alert clients to also Queue notifications
    /// </summary>
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void NotifyAllPlayersInternalServerRPC(string message)
    {
        NotifyLocalPlayer(message);
        SendNetworkNotifClientRPC(message);
    }

    /// <summary>
    /// Queues a Gameplay Notification for clients. Excludes the servers client
    /// </summary>
    [ClientRpc]
    private void SendNetworkNotifClientRPC(string message)
    {
        if (NetworkManager.Singleton.IsServer) return;
        NotifyLocalPlayer(message);
    }
}