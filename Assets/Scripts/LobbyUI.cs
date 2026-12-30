using System.Collections.Generic;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using LastPush.Networking;

public class LobbyUI : MonoBehaviour
{
    public TMP_Text player1Text;
    public TMP_Text player2Text;
    public TMP_Text player3Text;
    public TMP_Text player4Text;
    public TMP_Text roomNameText;
    public TMP_InputField roomInput;
    public TMP_Text statusText;
    public GameObject startButton;

    private TMP_Text[] playerSlots;
    private Button startButtonComponent;
    private readonly List<PlayerRef> players = new List<PlayerRef>();
    private string emptyRoomLabel;
    private bool wasConnected;

    private void Awake()
    {
        playerSlots = new[] { player1Text, player2Text, player3Text, player4Text };
        startButtonComponent = startButton.GetComponent<Button>();
        emptyRoomLabel = roomNameText.text;
        Refresh();
    }

    // Reading the runner every frame covers join, leave, failed join and host disconnect.
    private void Update()
    {
        Refresh();
    }

    public void CreateRoom()
    {
        if (RoomManager.GetInstance().IsBusy()) return;

        statusText.text = "Creating room...";
        RoomManager.GetInstance().CreateRoom(roomInput.text);
    }

    public void JoinRoom()
    {
        if (RoomManager.GetInstance().IsBusy()) return;

        statusText.text = "Joining...";
        RoomManager.GetInstance().JoinRoom(roomInput.text);
    }

    public void StartGame()
    {
        RoomManager.GetInstance().StartGame();
    }

    private void OnEnable()
    {
        RoomManager.OnRoomCreated += RoomCreated;
        RoomManager.OnRoomJoined += RoomJoined;
        RoomManager.OnJoinFailed += JoinFailed;
    }

    private void OnDisable()
    {
        RoomManager.OnRoomCreated -= RoomCreated;
        RoomManager.OnRoomJoined -= RoomJoined;
        RoomManager.OnJoinFailed -= JoinFailed;
    }

    private void RoomCreated(string room)
    {
        statusText.text = "Room Created";
    }

    private void RoomJoined(string room)
    {
        statusText.text = "Joined Room";
    }

    private void JoinFailed(string reason)
    {
        statusText.text = reason;
    }

    private void Refresh()
    {
        RoomManager room = RoomManager.GetInstance();
        NetworkRunner runner = room.GetConnectedRunner();
        bool connected = runner != null;

        players.Clear();

        if (connected)
        {
            players.AddRange(runner.ActivePlayers);
            players.Sort((a, b) => a.PlayerId.CompareTo(b.PlayerId));
        }
        else if (wasConnected)
        {
            statusText.text = "Disconnected from room.";
        }

        wasConnected = connected;

        // The host is always first: it joins its own room before anyone else
        // and keeps that PlayerId for as long as the room exists.
        for (int i = 0; i < playerSlots.Length; i++)
        {
            string state = "waiting";

            if (i < players.Count)
                state = i == 0 ? "Joined (Host)" : "Joined";

            playerSlots[i].text = $"Player{i + 1} : {state}";
        }

        roomNameText.text = connected ? "ROOM : " + room.GetCurrentRoomName() : emptyRoomLabel;

        bool isHost = connected && runner.IsServer;
        startButton.SetActive(isHost);
        startButtonComponent.interactable = isHost && players.Count >= room.GetMinPlayersToStart();
    }
}
