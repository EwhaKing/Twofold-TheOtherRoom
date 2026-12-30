using Fusion;
using UnityEngine;

/// <summary>방이 지금 어느 단계인지. 양쪽이 이 값으로 화면을 맞춘다.</summary>
public enum RoomPhase
{
    Lobby = 0,        // 대기방
    NoMicInfo = 1,      // 마이크 안내. 둘 다 같은 화면, 둘 다 "예"를 눌러야 넘어감
    ModeSelect = 2,   // 방장은 모드 선택, 게스트는 대기 화면
    Playing = 3,      // 게임플레이 씬 로드됨
}

/// <summary>게임 진행 구간. 순서대로 진행, 구간마다 씬 교체</summary>
public enum GameStage
{
    None    = 0,   // 시작 전
    Stage1  = 1,
    Escape1 = 2,   // 탈출 실패 방
    Stage2  = 3,   // 2D/3D 역할 교체
    Escape2 = 4,   // 타임어택 탈출 방
    Ending  = 5,
}

/// <summary>인트로 진행 단계. 시계로만 판정.</summary>
public enum IntroPhase
{
    Waiting = 0,   // 상대 로드 대기. 눈 감긴 채 정지
    Running = 1,   // 연출 재생
    Done    = 2,   // 연출 끝. 게임 진행
}

/// <summary>
/// 방 전체가 공유하는 네트워크 상태. 방장이 Spawn하고 방장만 씀.
/// 두 사람이 같은 값을 봐야 하는 것만 [Networked]로 둘 것.
/// </summary>
public class GameSession : NetworkBehaviour
{
    // Spawn된 뒤에만 유효. 항상 null 검사할 것
    public static GameSession Instance { get; private set; }

    /// 0 = 모드1, 1 = 모드2. 방장이 모드 선택 화면에서 확정
    [Networked] public int Mode { get; set; }

    /// 방 단계. 바뀌는 순간 양쪽 GameFlow가 화면을 바꿈
    [Networked] public RoomPhase Phase { get; set; }

    // 마이크 안내 확인. 둘 다 눌러야 모드 선택으로 넘어감
    [Networked] public bool P1MicConfirmed { get; set; }
    [Networked] public bool P2MicConfirmed { get; set; }

    /// 이 클라이언트가 이미 "예"를 눌렀는지
    public bool HasConfirmedMic(bool isHost) => isHost ? P1MicConfirmed : P2MicConfirmed;

    // 타이머 - 기본
    [Networked] public bool P1Loaded { get; set; }
    [Networked] public bool P2Loaded { get; set; }
    [Networked] public int StartedTick { get; set; }
    public const float TotalSeconds = 15f * 60f;

    // 인트로 길이. 실제 연출 소요와 무관한 고정 예산
    public const float Stage1IntroSeconds = 40f;
    public const float BlinkIntroSeconds = 7f;   // 나레이션 없이 눈뜨기만

    /// 이번 구간의 인트로 예산. 나레이션은 Stage1만
    public float IntroSeconds => Stage <= GameStage.Stage1 ? Stage1IntroSeconds : BlinkIntroSeconds;

    /// 로딩 완료 후 흐른 시간. 인트로 포함
    public float SinceStartSeconds // Timer가 부를 때마다 로컬마다 지난 시간 계산해서 보내줌
    {
        get
        {
            if (StartedTick == 0) return 0f;

            // 클리어 뒤에는 그 시점에서 멈춤.
            int now = ClearedTick != 0 ? ClearedTick
                : IsPaused ? PausedTick
                : Runner.Tick;

            return (now - StartedTick - TotalPausedTicks) * Runner.DeltaTime;
        }
    }

    /// 인트로 이후 흐른 시간. 제한시간 차감 기준
    public float ElapsedSeconds => Mathf.Max(0f, SinceStartSeconds - IntroSeconds);

    /// 인트로 단계. StartedTick 이 0이면 상대 대기 중
    public IntroPhase Intro
    {
        get
        {
            if (StartedTick == 0) return IntroPhase.Waiting;
            return SinceStartSeconds < IntroSeconds ? IntroPhase.Running : IntroPhase.Done;
        }
    }

    // 인트로 스킵. 둘 다 눌러야 넘어감
    [Networked] public bool P1SkipIntro { get; set; }
    [Networked] public bool P2SkipIntro { get; set; }

    /// 이 클라이언트가 이미 스킵을 눌렀는지
    public bool HasRequestedSkip(bool isHost) => isHost ? P1SkipIntro : P2SkipIntro;

    // 타이머 - 일시정지
    [Networked] public bool IsPaused { get; set; }
    [Networked] public int PausedTick { get; set; }
    [Networked] public int TotalPausedTicks { get; set; }
    [Networked] public PlayerRef PausedBy { get; set; }

    // 스테이지 관리 - 거울
    [Networked] public bool P1Cleared { get; set; }
    [Networked] public bool P2Cleared { get; set; }
    public bool BothCleared => P1Cleared && P2Cleared;

    /// 양쪽 클리어 시각. 0이면 아직. 이 값이 잡히면 타이머가 여기서 멈춤
    [Networked] public int ClearedTick { get; set; }
    
    // 스테이지 관리 - 전환 컷씬. Requested = 시작 요청, Finished = 암전까지 끝남
    [Networked] public GameStage Stage { get; set; }
    [Networked] public bool P1CutsceneRequested { get; set; }
    [Networked] public bool P2CutsceneRequested { get; set; }
    [Networked] public bool P1CutsceneFinished { get; set; }
    [Networked] public bool P2CutsceneFinished { get; set; }
    public bool BothCutsceneRequested => P1CutsceneRequested && P2CutsceneRequested;
    public bool HasRequestedCutscene(bool isHost) => isHost ? P1CutsceneRequested : P2CutsceneRequested;

    // 스테이지 관리 - 종료 후 로비 복귀
    [Networked] public bool P1ReturnLobby { get; set; }
    [Networked] public bool P2ReturnLobby { get; set; }
    public bool HasReturnedLobby(bool isHost) => isHost ? P1ReturnLobby : P2ReturnLobby;

    // 스테이지 관리 - 3D 지하실
    [Networked] public bool BasementOpen { get; set; }

    // 스테이지 관리 - 지하실(개구멍) 확대창에 표시할 3D 퍼즐 클리어. 비트 n = "3D-n"
    [Networked] public int BasementPuzzleMask { get; set; }

    /// BasementPuzzleMask가 바뀔 때 호출. 나중에 생성되는 UI도 있으니 구독 시 Is3DSolved로 현재 상태를 먼저 맞출 것
    public static event System.Action On3DSolvedChanged;

    /// "3D-6" 같은 3D 퍼즐이 풀렸는지
    public bool Is3DSolved(string puzzleId)
        => TryGet3DNumber(puzzleId, out int n) && (BasementPuzzleMask & (1 << n)) != 0;

    /// "3D-6" → 6. 비트 범위(0~31) 밖이거나 형식이 다르면 false
    public static bool TryGet3DNumber(string puzzleId, out int number)
    {
        number = -1;
        if (string.IsNullOrEmpty(puzzleId)) return false;

        string id = puzzleId.Trim();
        if (!id.StartsWith("3D-", System.StringComparison.OrdinalIgnoreCase)) return false;

        return int.TryParse(id.Substring(3), out number) && number >= 0 && number < 32;
    }

    ChangeDetector _changes;

    public override void Spawned()
    {
        Instance = this;
        _changes = GetChangeDetector(ChangeDetector.Source.SnapshotFrom);

        if (Object.HasStateAuthority)
            Phase = RoomPhase.Lobby;
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>
    /// 값이 바뀌는 순간 한 번만 해야 할 일만 여기 둠.
    /// Mode나 이름처럼 매 프레임 읽어도 되는 값은 View가 직접 가져옴.
    /// </summary>
    public override void Render()
    {
        foreach (var change in _changes.DetectChanges(this))
        {
            switch (change)
            {
                case nameof(Phase):
                    GameFlow.Instance?.ApplyPhase(Phase);
                    break;

                case nameof(Stage):
                    GameFlow.Instance?.BeginStage(Stage);
                    break;

                case nameof(BasementOpen):
                    FloorHole2D.Instance?.SetOpen(BasementOpen);
                    break;

                case nameof(BasementPuzzleMask):
                    On3DSolvedChanged?.Invoke();
                    break;
            }
        }
    }

    // ---------- 방장만 호출 ----------
    // 게스트가 불러도 아무 일 없음

    /// 로비의 "게임 시작" — 둘 다 마이크 안내 화면으로
    public void RequestMicInfo()
    {
        if (!Object.HasStateAuthority) return;
        P1MicConfirmed = false;
        P2MicConfirmed = false;
        Phase = RoomPhase.NoMicInfo;
    }

    /// 알림창에서 "예" — 모드를 확정하고 바로 게임 시작
    public void ConfirmMode(int mode)
    {
        if (!Object.HasStateAuthority) return;
        ResetStageState();
        Stage = GameStage.Stage1;
        Mode  = mode;
        Phase = RoomPhase.Playing;
    }

    /// 게스트가 나갔을 때. 모드 선택 중이었다면 방장을 로비로 되돌림
    /// 게임 중이면 빈자리를 로비 복귀로 처리. 새 게스트가 이어받음
    public void HandleGuestLeft()
    {
        if (!Object.HasStateAuthority) return;

        if (Phase == RoomPhase.Playing)
        {
            P2ReturnLobby = true;
            if (P1ReturnLobby) Phase = RoomPhase.Lobby;
            return;
        }

        Phase = RoomPhase.Lobby;
    }

    // 마이크 안내 "예" RPC. 양쪽 다 들어와야 모드 선택으로 넘어감. 취소 없음
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RpcConfirmMic(bool isHost)
    {
        if (Phase != RoomPhase.NoMicInfo) return;   // 이미 넘어갔거나 로비로 돌아간 뒤 늦게 온 요청

        if (isHost) P1MicConfirmed = true;
        else P2MicConfirmed = true;

        if (P1MicConfirmed && P2MicConfirmed) Phase = RoomPhase.ModeSelect;
    }

    // 마이크 안내 "뒤로가기" RPC. 누가 누르든 둘 다 로비로. 방은 그대로 유지
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RpcBackToLobby()
    {
        if (Phase != RoomPhase.NoMicInfo) return;
        Phase = RoomPhase.Lobby;
    }

    // 씬 로드 완료 시 호출하는 RPC
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RpcReportLoaded(bool isHost)
    {
        if(isHost) P1Loaded = true;
        else P2Loaded = true;

        if(P1Loaded && P2Loaded && StartedTick == 0) StartedTick = Runner.Tick;
    }

    // 인트로 스킵 요청 RPC. 양쪽 다 들어와야 실제로 넘어감
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RpcRequestSkipIntro(bool isHost)
    {
        if (Intro != IntroPhase.Running) return;   // 상대 로드 대기 중이거나 이미 끝났으면 무시

        if (isHost) P1SkipIntro = true;
        else P2SkipIntro = true;

        if (P1SkipIntro && P2SkipIntro) SkipIntro();
    }

    /// 시계를 인트로 끝 시점으로 앞당김. 타이머는 여기서부터 흐르기 시작
    private void SkipIntro()
    {
        int now = IsPaused ? PausedTick : Runner.Tick;
        int shifted = now - TotalPausedTicks - Mathf.CeilToInt(IntroSeconds / Runner.DeltaTime);

        StartedTick = shifted != 0 ? shifted : -1;   // 0 은 "상대 로드 대기" 표식이라 피함
    }

    // 초기화
    private void ResetStageState()
    {
        P1Loaded = false;
        P2Loaded = false;
        P1SkipIntro = false;
        P2SkipIntro = false;
        BasementOpen = false;
        BasementPuzzleMask = 0;
        P1Cleared = false;
        P2Cleared = false;
        P1CutsceneRequested = false;
        P2CutsceneRequested = false;
        P1CutsceneFinished = false;
        P2CutsceneFinished = false;
        P1ReturnLobby = false;
        P2ReturnLobby = false;
        ClearedTick = 0;
        StartedTick = 0;
        IsPaused = false;
        PausedTick = 0;
        TotalPausedTicks = 0;
        PausedBy = PlayerRef.None;
    }

    // 일시정지 시 호출하는 RPC
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RpcRequestPause(RpcInfo info = default)
    {
        if(IsPaused != false) return;
        PausedTick = Runner.Tick;
        IsPaused = true;
        PausedBy = info.Source;
    }

    // 재개 시 호출하는 RPC
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RpcRequestResume(RpcInfo info = default)
    {
        if(info.Source != PausedBy || IsPaused != true) return; // 멈춘 플레이어만 재개 가능
        IsPaused = false;
        TotalPausedTicks += Runner.Tick - PausedTick;
    }

    // 플레이어마다 클리어 시 호출하는 RPC
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RpcReportCleared(bool isHost)
    {
        if(isHost) P1Cleared = true;
        else P2Cleared = true;

        if (BothCleared && ClearedTick == 0) ClearedTick = Runner.Tick;
    }

    // 전환 컷씬 시작 요청 RPC
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RpcRequestCutscene(bool isHost)
    {
        if(!BothCleared) return;
        if(isHost) P1CutsceneRequested = true;
        else P2CutsceneRequested = true;
    }

    // 전환 컷씬 종료 보고 RPC
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RpcReportCutsceneFinished(bool isHost)
    {
        if(!BothCutsceneRequested) return;
        if(isHost) P1CutsceneFinished = true;
        else P2CutsceneFinished = true;

        if(P1CutsceneFinished && P2CutsceneFinished) AdvanceStage();
    }

    private void AdvanceStage()
    {
        ResetStageState();
        Stage++;
    }

    // 로비 복귀 보고 RPC. 둘 다 복귀하면 Lobby. 나간 게스트 자리는 HandleGuestLeft 가 채움
    // 리셋 · Stage 는 다음 ConfirmMode 담당
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RpcReportReturnLobby(bool isHost)
    {
        if (Phase != RoomPhase.Playing) return;   // 이미 넘어간 뒤 늦게 온 보고

        if (isHost) P1ReturnLobby = true;
        else P2ReturnLobby = true;

        if (P1ReturnLobby && P2ReturnLobby) Phase = RoomPhase.Lobby;
    }

    // 3d 지하실 열림 보고 RPC
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RpcReportBasementOpen()
    {
        if (BasementOpen) return;
        BasementOpen = true;
    }

    // 3D 퍼즐 클리어 보고 RPC. number는 "3D-n"의 n
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RpcReport3DSolved(int number)
    {
        if (number < 0 || number >= 32) return;
        BasementPuzzleMask |= 1 << number;
    }

}
