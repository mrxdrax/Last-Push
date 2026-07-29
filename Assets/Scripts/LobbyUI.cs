using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using LastPush.Networking;

public class LobbyUI : MonoBehaviour
{
    public TMP_Text player1Text;
    public TMP_Text roomNameText;
    public TMP_InputField roomInput;
    public TMP_Text statusText;
    public GameObject startButton; 

    public void CreateRoom()
    {
        RoomManager.GetInstance().CreateRoom(roomInput.text);
    }

    public void JoinRoom()
    {
        RoomManager.GetInstance().JoinRoom(roomInput.text);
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

    void RoomCreated(string room)
{
    roomNameText.text = "ROOM : " + room;

    player1Text.text = "Joined";

    startButton.SetActive(true);
}

    void RoomJoined(string room)
{
    statusText.text = "Joined Room";
}

    void JoinFailed(string reason)
    {
        statusText.text = reason;
    }
}