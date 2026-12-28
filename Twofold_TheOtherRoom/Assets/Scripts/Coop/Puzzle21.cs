using Fusion;
using UnityEngine;

/// <summary>단계 정답</summary>
[System.Serializable]
public struct DrawingStage
{
    [Tooltip("그림의 정답 칸 번호. 1~16")]
    [Range(1, Puzzle21.SquareCount)] public int answer;

    [Tooltip("눌러야 할 그림이 보이는 쪽. 칸은 반대쪽이 누름")]
    public PuzzleDimension hintSide;
}

/// <summary>
/// 조각 그림 16칸 연동 퍼즐 (2D-21 / 3D-21) 공유 상태.
/// 힌트 쪽에만 칠해진 칸을 반대쪽이 칠함.
/// </summary>
public class Puzzle21 : CoopPuzzle
{
    public const string Id2D = "2D-21";
    public const string Id3D = "3D-21";

    public override string PuzzleId => "coop-21";

    /// <summary>그림 칸 수</summary>
    public const int SquareCount = 16;

    #region 프리팹 설정값

    [Tooltip("단계별 정답")]
    [SerializeField]
    private DrawingStage[] stages =
    {
        new DrawingStage { answer = 4,  hintSide = PuzzleDimension.ThreeD },
        new DrawingStage { answer = 6,  hintSide = PuzzleDimension.TwoD   },
        new DrawingStage { answer = 14, hintSide = PuzzleDimension.ThreeD },
        new DrawingStage { answer = 11, hintSide = PuzzleDimension.TwoD   },
    };

    #endregion

    #region 공유 상태

    /// <summary>진행 중인 단계. 0부터. stages.Length면 완료</summary>
    [Networked, OnChangedRender(nameof(RaiseChanged))]
    public int Step { get; private set; }

    /// <summary>단계 진행</summary>
    public event System.Action Changed;

    private void RaiseChanged()
    {
        Changed?.Invoke();
    }

    #endregion

    #region 2D/3D가 매 프레임 읽는 값

    /// <summary>퍼즐 해결</summary>
    public bool Solved => Step >= stages.Length;

    /// <summary>전체 단계 수</summary>
    public int StageCount => stages.Length;

    /// <summary>이번 단계 정답 칸. 1부터</summary>
    public int AnswerSquare => Solved ? -1 : stages[Step].answer;

    /// <summary>이번 단계 정답 칸인지</summary>
    public bool IsAnswer(int square) => !Solved && square == AnswerSquare;

    /// <summary>이번 단계 칸 힌트 표시하는 쪽</summary>
    public PuzzleDimension HintSide =>
        stages.Length == 0
            ? PuzzleDimension.TwoD
            : stages[Mathf.Clamp(Step, 0, stages.Length - 1)].hintSide;

    /// <summary>이번 단계 칸 정답 맞추는 쪽</summary>
    public PuzzleDimension ActorSide =>
        HintSide == PuzzleDimension.TwoD ? PuzzleDimension.ThreeD : PuzzleDimension.TwoD;

    /// <summary>내 화면에서 칠해진 칸인지. 지난 단계 정답은 양쪽, 이번 단계 정답은 힌트 쪽만, 완료 후엔 전부</summary>
    public bool IsPainted(int square, PuzzleDimension me)
    {
        if (Solved) return true;

        for (int i = 0; i < stages.Length; i++)
        {
            if (stages[i].answer != square) continue;

            if (i < Step) return true;
            if (i == Step && stages[i].hintSide == me) return true;
        }
        return false;
    }

    #endregion

    #region 2D/3D가 부르는 API

    /// <summary>이번 단계 칸 입력. square는 1~16. 정답->다음단계, 오답->처음</summary>
    public void PressSquare(int square)
    {
        RpcPressSquare(Step, square);
    }

    #endregion

    #region Fusion RPC

    /// <summary>seenStep: 누른 쪽이 본 단계. 연타·늦게 온 입력 무시용</summary>
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RpcPressSquare(int seenStep, int square)
    {
        if (Solved) return;
        if (seenStep != Step) return;
        if (square < 1 || square > SquareCount) return;

        Step = IsAnswer(square) ? Step + 1 : 0;
    }

    /// <summary>디버그 전용 단계 대입. 스폰하지 않은 쪽도 쓰도록 RPC</summary>
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RpcDebugSetStep(int step)
    {
        Step = Mathf.Clamp(step, 0, stages.Length);
    }

    #endregion

    #region 한쪽 테스트 디버그 메뉴

    [ContextMenu("디버그: 현재 단계 정답")]
    private void DebugPressAnswer()
    {
        if (Solved) return;

        PressSquare(AnswerSquare);
    }

    [ContextMenu("디버그: 현재 단계 오답")]
    private void DebugPressWrong()
    {
        if (Solved) return;

        PressSquare(AnswerSquare == 1 ? 2 : 1);
    }

    [ContextMenu("디버그: 전부 통과")]
    private void DebugSolve()
    {
        RpcDebugSetStep(stages.Length);
    }

    [ContextMenu("디버그: 처음으로")]
    private void DebugReset()
    {
        RpcDebugSetStep(0);
    }

    /// <summary>정답표</summary>
    [ContextMenu("디버그: 정답표 로그")]
    private void DebugLogAnswers()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"[{nameof(Puzzle21)}] {SquareCount}칸 / {stages.Length}단계 / 현재 {Step}단계");

        for (int i = 0; i < stages.Length; i++)
        {
            DrawingStage s = stages[i];
            PuzzleDimension actor =
                s.hintSide == PuzzleDimension.TwoD
                    ? PuzzleDimension.ThreeD
                    : PuzzleDimension.TwoD;

            sb.AppendLine($"  {i + 1}단계  칸 {s.answer}  힌트 {NameOf(s.hintSide)}  칠하는 쪽 {NameOf(actor)}");
        }

        Debug.Log(sb.ToString());
    }

    private static string NameOf(PuzzleDimension dimension)
        => dimension == PuzzleDimension.TwoD ? "2D" : "3D";

    #endregion
}
