using Fusion;
using UnityEngine;

/// <summary>한 회차의 단계별 정답</summary>
[System.Serializable]
public struct EscapeRound
{
    [Tooltip("단계별 정답. 영문 대문자와 숫자")]
    public string[] answers;
}

/// <summary>
/// 탈출 방(2D_escape / 3D_escape) 공유 상태.
/// 3D가 읽어 준 바닥 글자를 2D가 입력하면 3D 문이 열림. 문을 다 열면 양쪽 스위치 동시 입력.
/// </summary>
public class EscapePuzzle : CoopPuzzle
{
    public override string PuzzleId => "coop-escape";

    #region 프리팹 설정값

    [Tooltip("회차별 정답. 0번 = Escape1, 1번 = Escape2")]
    [SerializeField]
    private EscapeRound[] rounds =
    {
        new EscapeRound { answers = new[] { "7RY", "4G41N", "H3R3" } },
        new EscapeRound { answers = new[] { "G3T", "0U7", "7W0F01D" } },
    };

    [Tooltip("양쪽 스위치를 동시에 누른 것으로 볼 간격(초). 누른 스위치가 켜져 있는 시간")]
    [SerializeField, Min(0.1f)] private float switchWindowSeconds = 1f;

    [Tooltip("오답 표시 시간(초)")]
    [SerializeField, Min(0.1f)] private float wrongShowSeconds = 2.5f;

    [Tooltip("단독 씬 테스트용 회차. GameSession이 있으면 무시")]
    [SerializeField, Min(0)] private int debugRound = 0;

    #endregion

    #region 공유 상태

    /// <summary>회차. 0 = Escape1, 1 = Escape2</summary>
    [Networked] public int Round { get; private set; }

    /// <summary>통과한 단계 수. 0~3. 3이면 문 전부 열림, 스위치 가능</summary>
    [Networked] public int Step { get; private set; }

    /// <summary>마지막으로 틀린 시각. 0이면 없음</summary>
    [Networked] private int WrongTick { get; set; }

    /// <summary>스위치를 마지막으로 누른 시각. 0이면 아직</summary>
    [Networked] private int SwitchTick2D { get; set; }
    [Networked] private int SwitchTick3D { get; set; }

    /// <summary>동시 입력 성공</summary>
    [Networked] public bool SwitchDone { get; private set; }

    #endregion

    protected override void OnSpawned()
    {
        if (!Object.HasStateAuthority) return;

        GameSession session = GameSession.Instance;
        int round = session == null
            ? debugRound
            : session.Stage == GameStage.Escape2 ? 1 : 0;

        Round = Mathf.Clamp(round, 0, rounds.Length - 1);
    }

    #region 2D/3D가 매 프레임 읽는 값

    /// <summary>전체 단계 수. (=문 개수)</summary>
    public int StepCount => rounds[Round].answers.Length;

    /// <summary>단계 정답. 범위 밖이면 빈 문자열</summary>
    public string AnswerOf(int step)
    {
        string[] answers = rounds[Round].answers;
        return step >= 0 && step < answers.Length ? answers[step] : string.Empty;
    }

    /// <summary>문 열림 여부. door는 0부터</summary>
    public bool IsDoorOpen(int door) => Step > door;

    /// <summary>오답 표시 여부. 지금 푸는 문만, 틀린 뒤 잠깐</summary>
    public bool IsWrong(int door) => door == Step && IsRecent(WrongTick, wrongShowSeconds);

    /// <summary>스위치 표시 여부. 문이 전부 열린 뒤</summary>
    public bool SwitchesVisible => Step >= StepCount;

    /// <summary>스위치 켜짐 여부. 누른 뒤 잠깐, 성공 후 계속</summary>
    public bool IsSwitchOn(PuzzleDimension side)
        => SwitchDone || IsRecent(side == PuzzleDimension.TwoD ? SwitchTick2D : SwitchTick3D, switchWindowSeconds);

    private bool IsRecent(int tick, float seconds)
        => tick != 0 && SecondsSince(tick) <= seconds;

    #endregion

    #region 2D/3D가 부르는 API

    /// <summary>2D: 정답 입력. 오답이면 false, 단계 유지</summary>
    public bool Submit(string text)
    {
        if (SwitchesVisible || string.IsNullOrWhiteSpace(text)) return false;

        if (text.Trim().ToUpperInvariant() != AnswerOf(Step))
        {
            RpcReportWrong(Step);
            return false;
        }

        RpcSolveStep(Step);
        return true;
    }

    /// <summary>자기 쪽 스위치 누르기</summary>
    public void PressSwitch(PuzzleDimension side)
    {
        RpcPressSwitch(side);
    }

    #endregion

    #region Fusion RPC

    /// <summary>seenStep: 입력한 쪽이 본 단계. 연타, 늦게 온 입력 무시용</summary>
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RpcSolveStep(int seenStep)
    {
        if (SwitchesVisible) return;
        if (seenStep != Step) return;

        Step++;
        WrongTick = 0;
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RpcReportWrong(int seenStep)
    {
        if (seenStep != Step) return;

        WrongTick = Runner.Tick;
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RpcPressSwitch(PuzzleDimension side)
    {
        if (!SwitchesVisible || SwitchDone) return;

        if (side == PuzzleDimension.TwoD) SwitchTick2D = Runner.Tick;
        else SwitchTick3D = Runner.Tick;

        if (IsSwitchOn(PuzzleDimension.TwoD) && IsSwitchOn(PuzzleDimension.ThreeD)) SwitchDone = true;
    }

    /// <summary>디버그 전용 초기화. 스폰하지 않은 쪽도 쓰도록 RPC</summary>
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RpcDebugReset()
    {
        Step = 0;
        WrongTick = 0;
        SwitchTick2D = 0;
        SwitchTick3D = 0;
        SwitchDone = false;
    }

    #endregion

    #region 한쪽 테스트 디버그 메뉴

    [ContextMenu("디버그: 현재 단계 정답")]
    private void DebugSubmitAnswer() => Submit(AnswerOf(Step));

    [ContextMenu("디버그: 오답")]
    private void DebugSubmitWrong() => Submit("WRONG");

    [ContextMenu("디버그: 2D 스위치")]
    private void DebugPressSwitch2D() => PressSwitch(PuzzleDimension.TwoD);

    [ContextMenu("디버그: 3D 스위치")]
    private void DebugPressSwitch3D() => PressSwitch(PuzzleDimension.ThreeD);

    [ContextMenu("디버그: 처음으로")]
    private void DebugReset() => RpcDebugReset();

    [ContextMenu("디버그: 상태 로그")]
    private void DebugLogState()
    {
        Debug.Log($"[{nameof(EscapePuzzle)}] {Round + 1}회차 / {Step}/{StepCount}단계 / 정답 '{AnswerOf(Step)}' / " +
                  $"스위치 2D {IsSwitchOn(PuzzleDimension.TwoD)}, 3D {IsSwitchOn(PuzzleDimension.ThreeD)} / 성공 {SwitchDone}");
    }

    #endregion
}
