using Photon.Realtime;
using MyFirstGame.Config;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;
using Photon.Client;

namespace MyFirstGame.Networking;

public class PhotonManager : IConnectionCallbacks, IMatchmakingCallbacks, IInRoomCallbacks, ILobbyCallbacks
{
    private readonly RealtimeClient _client;


    public PhotonManager()
    {

        // create a realtime client
        _client = new RealtimeClient();


        // add all the callbacks initialize on it
        _client.AddCallbackTarget(this);
    }

    // defines configurations including APP ID and APPVersion
    public AppSettings CreateSettings()
    {
        return new AppSettings
        {
            AppIdRealtime = AppConfig.PhotonAppId,
            AppVersion = "1.0"
        };
    }


    // Called on main game loop for updating incomming messages and outgoing messagews
    public void Update()
    {

        while (_client.DispatchIncomingCommands())
        {

        }
        _client.SendOutgoingCommands();

        if (_client.IsConnectedAndReady)
        {
            // Console.WriteLine($"Photon RTT: {_client.RealtimePeer.Stats.RoundtripTime} ms");
        }
    }


    // connect to photon server
    public void ConnectPhotonServer()
    {

        AppSettings setttings = CreateSettings();
        bool started = _client.ConnectUsingSettings(setttings);

        Console.WriteLine(!started
            ? "Failed to start Photon connection."
            : "Successfully connected to Photon Cloud!");
    }



    // ROOM MANAGEMENTS ------------------------------------------

    public void CreateRoom(string roomName)
    {
        EnterRoomArgs room = new EnterRoomArgs
        {
            RoomName = roomName,
            RoomOptions = new RoomOptions { MaxPlayers = 4 }
        };
        _client.OpCreateRoom(room);
    }


    // PHOTON ENGINE EVEN CALLBACKS --------------------------------------------
    public void OnConnected()
    {
        Console.WriteLine("CONNECTED TO SERVER");
    }

    public void OnConnectedToMaster()
    {
        Console.WriteLine("CONNECTED TO MASTER");
        this.CreateRoom("MasterRoomSample");
    }

    public void OnDisconnected(DisconnectCause cause)
    {
        Console.WriteLine($"DISCONNECTED: {cause}");
    }

    public void OnRegionListReceived(RegionHandler regionHandler)
    {
    }

    public void OnCustomAuthenticationResponse(Dictionary<string, object> data)
    {
    }

    public void OnCustomAuthenticationFailed(string debugMessage)
    {
    }

    public void OnFriendListUpdate(List<FriendInfo> friendList)
    {
    }

    public void OnCreatedRoom()
    {

        Console.WriteLine("A PLAYER CREATED ROOM");
    }

    public void OnCreateRoomFailed(short returnCode, string message)
    {
        Console.WriteLine($"ROOM CREATION FAILED: {returnCode}, {message}");

    }

    public void OnJoinedRoom()
    {
        Console.WriteLine("A PLAYER JOINED ROOM");
    }

    public void OnJoinRoomFailed(short returnCode, string message)
    {
        Console.WriteLine($"FAILED TO JOIN THE ROON {returnCode}, {message}");

    }

    public void OnJoinRandomFailed(short returnCode, string message)
    {
        Console.WriteLine($"FAILED TO JOIN RANDOM ROOM {returnCode}, {message}");

    }

    public void OnLeftRoom()
    {
        Console.WriteLine($"THIS USER LEFT THE ROOM");
    }

    public void OnPlayerEnteredRoom(Player newPlayer)
    {
        Console.WriteLine($"A PLAYER JOINED THE ROOM :{newPlayer.ActorNumber}");
    }

    public void OnPlayerLeftRoom(Player otherPlayer)
    {
        Console.WriteLine($"A PLAYER JOINED THE ROOM :{otherPlayer.ActorNumber}");
    }

    public void OnRoomPropertiesUpdate(PhotonHashtable propertiesThatChanged)
    {
    }

    public void OnPlayerPropertiesUpdate(Player targetPlayer, PhotonHashtable changedProps)
    {
    }

    public void OnMasterClientSwitched(Player newMasterClient)
    {
    }

    public void OnJoinedLobby()
    {
    }

    public void OnLeftLobby()
    {
    }

    public void OnRoomListUpdate(List<RoomInfo> roomList)
    {
    }

    public void OnLobbyStatisticsUpdate(List<TypedLobbyInfo> lobbyStatistics)
    {
    }
}