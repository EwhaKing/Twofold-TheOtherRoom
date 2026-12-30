using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>화면 종류. 한 번에 하나만 켜짐.</summary>
public enum ScreenId
{
    Title,
    Setting,
    Menu,
    FindRoom,
    Lobby,
    MicInfo,      // 마이크 안내. 둘 다 봄
    ModeSelect,   // 방장만 봄
    Waiting,      // 게스트만 봄
    None,         // 게임플레이 중 — UI 전부 꺼짐
}

/// <summary>
/// 화면 흐름 담당. 어떤 화면을 켤지는 전부 여기서 결정한다.
/// View는 자기 위젯만 알고, 화면 전환은 GameFlow.Show()를 부른다.
/// </summary>
public class GameFlow : MonoBehaviour
{
    public static GameFlow Instance { get; private set; }

    [Header("스테이지 1 씬 (모드)")]
    [Tooltip("모드1-방장 / 모드2-일반 이 로드. Build Settings에 등록되어 있어야 함.")]
    [SerializeField] string sceneA = "2D";
    [Tooltip("모드1-일반 / 모드2-방장 이 로드. Build Settings에 등록되어 있어야 함.")]
    [SerializeField] string sceneB = "3D";

    [Header("탈출 실패 씬 (스테이지 1 뒤)")]
    [Tooltip("스테이지 1에서 sceneA(2D)를 받은 사람이 로드. 역할 유지")]
    [SerializeField] string escape1A = "2D_escape";
    [Tooltip("스테이지 1에서 sceneB(3D)를 받은 사람이 로드. 역할 유지")]
    [SerializeField] string escape1B = "3D_escape";

    [Header("스테이지 2 씬")]
    [Tooltip("스테이지 1에서 sceneA(2D)를 받은 사람이 로드.")]
    [SerializeField] string stage2A = "3D_2stage";
    [Tooltip("스테이지 1에서 sceneB(3D)를 받은 사람이 로드.")]
    [SerializeField] string stage2B = "2D_2stage";

    [Header("로비 카메라")]
    [Tooltip("게임플레이 씬 로드 후 끌 카메라. 비우면 시작 시점의 Camera.main")]
    [SerializeField] Camera lobbyCamera;

    public ScreenId Current { get; private set; } = ScreenId.Title;

    // Phase가 여러 번 감지돼도 씬은 한 번만 로드
    bool _gameplayStarted;

    // 지금 올라가 있는 씬의 구간. None이면 아직 없음
    GameStage _loadedStage;

    // 게임플레이 종료 횟수. 로드 도중 종료 판정용
    int _exitCount;

    // View의 ScreenId 넣음
    ScreenView[] _screens;

    string _loadedGamePlayScene;

    // 로비 카메라의 원래 태그. 로비로 돌아올 때 되돌림
    string _lobbyCameraTag;

    // 설정 화면을 닫을 때 돌아갈 화면
    ScreenId _settingReturn = ScreenId.Title;

    void Awake()
    {
        Instance = this;

        // 게임플레이 씬이 아직 없는 지금이라 MainCamera 태그가 하나뿐 — 여기서 잡아야 확실함
        if (lobbyCamera == null) lobbyCamera = Camera.main;
        if (lobbyCamera != null) _lobbyCameraTag = lobbyCamera.gameObject.tag;

        _screens = GetComponents<ScreenView>();
        if (_screens.Length == 0)
            Debug.LogError("[Flow] View가 하나도 없음 — GameFlow와 같은 오브젝트에 붙일 것");
    }

    void Start()
    {
        RoomService.Instance.RoomJoined += OnRoomJoined;
        RoomService.Instance.RoomLeft   += OnRoomLeft;

        Show(ScreenId.Title);
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;

        // 접속 중엔 뒤로가기도 잠겨 있음. 실패 문구를 놓치지 않게 Esc도 무시
        if (RoomService.Instance != null && RoomService.Instance.IsConnecting) return;

        if (Current == ScreenId.Setting)
            CloseSetting();
        else if (CanOpenSettingByEscape(Current))
            OpenSetting(Current);
    }

    void OnDestroy()
    {
        if (RoomService.Instance == null) return;
        RoomService.Instance.RoomJoined -= OnRoomJoined;
        RoomService.Instance.RoomLeft   -= OnRoomLeft;
    }

    // ---------- 화면 전환 ----------

    public void Show(ScreenId id)
    {
        Current = id;

        foreach (var screen in _screens)
            screen.SetVisible(screen.Id == id);
    }

    /// 설정 화면 열기. 닫으면 returnTo로 돌아감
    /// 열려 있는 동안 Phase가 바뀌면 ApplyPhase의 Show가 설정 화면을 그대로 덮어 닫음
    public void OpenSetting(ScreenId returnTo)
    {
        _settingReturn = returnTo;
        Show(ScreenId.Setting);
    }

    public void CloseSetting()
    {
        if (Current == ScreenId.Setting)
            Show(_settingReturn);
    }

    // 방 안 대기 화면에서만 Esc로 설정을 엶. 게임플레이 중 Esc는 PauseController 담당
    static bool CanOpenSettingByEscape(ScreenId id)
    {
        return id == ScreenId.Lobby
            || id == ScreenId.Menu
            || id == ScreenId.FindRoom
            || id == ScreenId.MicInfo
            || id == ScreenId.ModeSelect
            || id == ScreenId.Waiting;
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    #region RoomService Event

    void OnRoomJoined()
    {
        _gameplayStarted = false;
        _loadedStage = GameStage.None;
        Show(ScreenId.Lobby);
    }

    void OnRoomLeft()
    {
        bool wasPlaying = _gameplayStarted;
        ExitGameplay();

        Show(wasPlaying ? ScreenId.Title : ScreenId.Menu);
    }

    #endregion

    // ---------- 게임플레이 종료 ----------

    /// 종료 패널의 로비 버튼. 내 화면만 먼저 복귀
    public void ReturnToLobby()
    {
        var room = RoomService.Instance;
        var gs = GameSession.Instance;
        if (room == null || !room.IsInRoom || gs == null) return;
        if (!_gameplayStarted) return;   // 이미 돌아옴

        gs.RpcReportReturnLobby(room.IsHost);

        ExitGameplay();
        Show(ScreenId.Lobby);
    }

    /// 게임플레이 씬 언로드 + 로비 상태 복구
    void ExitGameplay()
    {
        bool wasPlaying = _gameplayStarted;
        _gameplayStarted = false;
        _loadedStage = GameStage.None;

        if (!wasPlaying) return;

        _exitCount++;

        string scene = _loadedGamePlayScene;
        _loadedGamePlayScene = null;

        StartCoroutine(UnloadGameplay(scene));
        RestoreLobbyCamera();
        SoundManager.Instance?.PlayBGM(BGMType.StartBGM);
        Time.timeScale = 1f;   // 일시정지 · 퍼즐 정지 해제
    }

    /// 언로드 완료 후 커서 해제. 언로드 중 3D 씬의 커서 재잠금 대비
    IEnumerator UnloadGameplay(string scene)
    {
        // 전환 도중이면 아직 안 올라온 씬 이름일 수 있음
        if (!string.IsNullOrEmpty(scene) && SceneManager.GetSceneByName(scene).isLoaded)
            yield return SceneManager.UnloadSceneAsync(scene);

        ReleaseCursor();
    }

    // ---------- Phase ----------

    /// <summary>
    /// GameSession의 Phase가 바뀔 때마다 호출. 방장/게스트가 여기서 갈라진다.
    /// </summary>
    public void ApplyPhase(RoomPhase phase)
    {
        var room = RoomService.Instance;
        if (room == null || !room.IsInRoom) return;

        switch (phase)
        {
            case RoomPhase.Lobby:
                ExitGameplay();   // 안전장치
                Show(ScreenId.Lobby);
                break;

            case RoomPhase.NoMicInfo:
                Show(ScreenId.MicInfo);
                break;

            case RoomPhase.ModeSelect:
                Show(room.IsHost ? ScreenId.ModeSelect : ScreenId.Waiting);
                break;

            case RoomPhase.Playing:
                var gs = GameSession.Instance;
                if (gs != null && gs.HasReturnedLobby(room.IsHost)) break;   // 게임 중에 들어온 게스트

                BeginGameplay(gs != null ? gs.Mode : 0);
                break;
        }
    }

    /// 이 클라이언트의 역할(방장/게스트) + 모드로 시작 씬을 정해 Additive 로드.
    void BeginGameplay(int mode)
    {
        if (_gameplayStarted) return;
        _gameplayStarted = true;

        // Stage가 아직 None인 스냅샷으로 읽힐 수 있음
        GameStage stage = GameSession.Instance != null ? GameSession.Instance.Stage : GameStage.None;
        if (stage == GameStage.None) stage = GameStage.Stage1;

        Show(ScreenId.None);
        LoadStage(stage, mode, replaceCurrent: false);
    }

    // ---------- Stage ----------

    /// <summary>GameSession의 Stage가 오르는 순간 호출. 지금 씬을 내리고 다음 스테이지 씬 올림.</summary>
    public void BeginStage(GameStage stage)
    {
        if (!_gameplayStarted) return;      // 첫 씬은 Phase 쪽이 올림
        if (_loadedStage == stage) return;  // 같은 값이 다시 감지됨

        int mode = GameSession.Instance != null ? GameSession.Instance.Mode : 0;

        LoadStage(stage, mode, replaceCurrent: true);
    }

    /// 두 진입점이 공유하는 실제 로드. 언제 올릴지는 호출자가 정함
    /// <param name="replaceCurrent">지금 올라가 있는 씬을 내리고 올릴지. 첫 로드면 false</param>
    void LoadStage(GameStage stage, int mode, bool replaceCurrent)
    {
        var room = RoomService.Instance;
        if (room == null || !room.IsInRoom) return;

        string next = SceneFor(stage, room.IsHost, mode);
        if (string.IsNullOrEmpty(next))
        {
            Debug.LogError($"[Flow] {stage} 구간의 씬이 지정되지 않음", this);
            return;
        }

        string previous = replaceCurrent ? _loadedGamePlayScene : null;

        _loadedStage = stage;
        _loadedGamePlayScene = next;

        Debug.Log($"[Flow] {(replaceCurrent ? "스테이지 전환" : "게임 시작")} — " +
                  $"mode: {mode}, host: {room.IsHost}, stage: {stage}, " +
                  $"scene: {(previous != null ? previous + " → " : "")}{_loadedGamePlayScene}");

        StartCoroutine(LoadAndReport(room.IsHost, _loadedGamePlayScene, previous));
    }

    /// 이 클라이언트가 이번 구간에 받을 씬 이름. 아직 씬이 없는 구간은 null
    string SceneFor(GameStage stage, bool isHost, int mode)
    {
        bool isMode1 = mode == 0;

        // 모드1-방장이 A, 일반이 B. 모드2는 반대로
        bool takesA = isHost == isMode1;

        switch (stage)
        {
            case GameStage.Stage1:  return takesA ? sceneA : sceneB;
            case GameStage.Escape1: return takesA ? escape1A : escape1B;
            case GameStage.Stage2:  return takesA ? stage2A : stage2B;
            default:                return null;   // TODO: Escape2 · Ending
        }
    }

    /// 로드 보고 전에 흘려보낼 프레임 수. 인트로 첫 렌더의 셰이더 · 렌더 그래프 컴파일용
    const int WarmupFrames = 3;

    // 씬 로딩 후 보고하기 위한 코루틴.
    // previousScene 은 반드시 로드보다 먼저 내릴 것 — 나중에 내리면 블링크가 안 보임
    // 도중에 게임플레이가 끝나면 올라온 씬을 내리고 중단
    IEnumerator LoadAndReport(bool isHost, string scene, string previousScene)
    {
        int exitCount = _exitCount;

        if (!string.IsNullOrEmpty(previousScene) &&
            SceneManager.GetSceneByName(previousScene).isLoaded)
        {
            yield return SceneManager.UnloadSceneAsync(previousScene);
        }

        if (exitCount != _exitCount)
        {
            ReleaseCursor();
            yield break;
        }

        // 로드 전에 떼야 함 — 로드된 씬의 Awake 가 그 시점에 이미 Camera.main 을 캐시함
        ReleaseLobbyCameraTag();

        var op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive);
        yield return op;

        var loaded = SceneManager.GetSceneByName(scene);

        if (exitCount != _exitCount)
        {
            if (loaded.isLoaded) yield return SceneManager.UnloadSceneAsync(loaded);
            ReleaseCursor();
            yield break;
        }

        // Additive 로드는 Active Scene 이 로비로 남음 — 조명(Ambient · Skybox · 반사)은 Active Scene 것만 쓰이므로 게임 씬으로 넘김
        if (loaded.isLoaded) SceneManager.SetActiveScene(loaded);

        DisableLobbyCamera();
        ReleaseCursor();

        // 첫 프레임 스톨을 보고 전에 흡수. StartedTick 이 양쪽 보고 뒤에 잡히므로
        // 여기서 멈추는 만큼은 인트로 연출에서 안 깎임
        for (int i = 0; i < WarmupFrames; i++)
            yield return null;

        if (exitCount != _exitCount) yield break;

        Debug.Log($"[Flow] 로드 완료 보고 | host:{isHost}");
        GameSession.Instance?.RpcReportLoaded(isHost);
    }

    /// 3D 씬은 커서가 잠긴 채로 내려감. 2D 로 넘어가면 풀어줄 주체가 없어 클릭이 죽음.
    /// 새 씬이 3D 면 PlayerController 가 다음 프레임에 다시 잠금
    static void ReleaseCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    /// 게임플레이 씬은 Additive 로드라 로비 씬이 그대로 남는다.
    /// MainCamera 태그가 둘이 되면 퍼즐들의 Camera.main 폴백이 로비 카메라를 잡아 확대 · 상호작용이 죽음.
    /// 로딩 중 화면이 까매지지 않게 렌더링은 그대로 두고 태그만 뗌
    void ReleaseLobbyCameraTag()
    {
        if (lobbyCamera != null) lobbyCamera.gameObject.tag = "Untagged";
    }

    /// 로드가 끝나면 렌더링도 멈춤. 중복 AudioListener 경고도 같이 사라짐
    void DisableLobbyCamera()
    {
        if (lobbyCamera != null) lobbyCamera.gameObject.SetActive(false);
    }

    /// 로비로 돌아올 때 원상복구
    void RestoreLobbyCamera()
    {
        if (lobbyCamera == null) return;

        lobbyCamera.gameObject.SetActive(true);
        if (!string.IsNullOrEmpty(_lobbyCameraTag)) lobbyCamera.gameObject.tag = _lobbyCameraTag;
    }
}
