using Fusion;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

public class FusionConnector : MonoBehaviour
{
    private string _sessionName = string.Empty;
    private string _pregameKey = string.Empty;
    public string LocalPlayerName { get; set; }

    public string LocalRoomName { get; set; }

    [SerializeField, Tooltip("The network runner prefab that will be instantiated when looking starting the game.")]
    private NetworkRunner _networkRunnerPrefab;

    [Tooltip("The canvas group that handles interactivity for the game.")]
    public CanvasGroup canvasGroup;

    [Tooltip("The GameObject that contains the main menu.")]
    public GameObject mainMenuObject;

    [Tooltip("The Game Object that handles the game itself")]
    public GameObject mainGameObject;

    [Tooltip("GameObject that appears if there is a network error when trying to join a room.")]
    public GameObject errorMessageObject;

    [Tooltip("The GameObject that displays the button to start the game.")]
    public GameObject showGameButton;

    [Tooltip("Text object that displays the room name.")]
    public TextMeshProUGUI roomName;

    [Tooltip("Prefab for the trivia game itself.")]
    public NetworkObject triviaGamePrefab;

    public Transform playerContainer;

    [Tooltip("The message shown before starting the game.")]
    public TextMeshProUGUI preGameMessage;

    public static FusionConnector Instance { get; private set; }

    private void Awake()
    {
        Application.targetFrameRate = 60;

        if (Instance != null)
        {
            Destroy(gameObject);
        }
        Instance = this;
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        Instance = null;
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
    }

    public async void StartGame(bool joinRandomRoom)
    {
        canvasGroup.interactable = false;

        StartGameArgs startGameArgs = new StartGameArgs()
        {
            GameMode = GameMode.Shared,
            SessionName = joinRandomRoom ? string.Empty : LocalRoomName,
            PlayerCount = 20,
        };

        NetworkRunner newRunner = Instantiate(_networkRunnerPrefab);

        StartGameResult result = await newRunner.StartGame(startGameArgs);

        if (result.Ok)
        {
            _sessionName = newRunner.SessionInfo.Name;
            roomName.text = Loc.Get(Loc.UI, "Game_Room", _sessionName);

            GoToGame();
        }
        else
        {
            _sessionName = string.Empty;
            roomName.text = string.Empty;

            GoToMainMenu();
            
            errorMessageObject.SetActive(true);
            TextMeshProUGUI gui = errorMessageObject.GetComponentInChildren<TextMeshProUGUI>();
            if (gui)
                gui.text = Loc.Get(Loc.UI, "Error_Generic", result.ErrorMessage);

            Debug.LogError(result.ErrorMessage);
        }

        canvasGroup.interactable = true;
    }

    public void GoToMainMenu()
    {
        mainMenuObject.SetActive(true);
        mainGameObject.SetActive(false);
    }

    public void GoToGame()
    {
        mainMenuObject.SetActive(false);
        mainGameObject.SetActive(true);
        
    }

    internal void OnPlayerJoin(NetworkRunner runner)
    {
        if (TriviaManager.TriviaManagerPresent) return;

        SetPregameKey(runner.IsSharedModeMasterClient ? "Game_ReadyToStart" : "Game_WaitingMaster");
    }

    public void SetPregameKey(string key)
    {
        _pregameKey = key;
        preGameMessage.text = string.IsNullOrEmpty(key) ? string.Empty : Loc.Get(Loc.UI, key);
    }

    public void SetPregameMessage(string message)   
    {
        _pregameKey = string.Empty;
        preGameMessage.text = message;
    }

    private void OnLocaleChanged(Locale locale)
    {
        if (!string.IsNullOrEmpty(_sessionName))
            roomName.text = Loc.Get(Loc.UI, "Game_Room", _sessionName);

        if (!string.IsNullOrEmpty(_pregameKey))
            preGameMessage.text = Loc.Get(Loc.UI, _pregameKey);
    }

    public void StartTriviaGame()
    {
        NetworkRunner runner = null;
        // If no runner has been assigned, we cannot start the game
        if (NetworkRunner.Instances.Count > 0)
        {
            runner = NetworkRunner.Instances[0];
        }

        if (runner == null)
        {
            Debug.Log("No runner found.");
            return;
        }



        // If no trivia manager has been made and we are the master mode client.
        // Redundant but being safe.
        if (runner.IsSharedModeMasterClient && !TriviaManager.TriviaManagerPresent)
        {
            runner.Spawn(triviaGamePrefab);
            showGameButton.SetActive(false);
        }
    }
}
