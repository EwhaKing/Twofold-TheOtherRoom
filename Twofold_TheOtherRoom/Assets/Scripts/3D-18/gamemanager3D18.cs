using UnityEngine;
using TMPro;

public class gamemanager3D18 : MonoBehaviour
{
    [System.Serializable]
    public class StickStage
    {
        public stick3d18 stick1;
        public stick3d18 stick2;
        public stick3d18 stick3;
        public stick3d18 stick4;

        public stick3d18[] GetSticks()
        {
            return new stick3d18[]
            {
                stick1, stick2, stick3, stick4
            };
        }
    }

    private enum StickState
    {
        None,
        Inactive,
        Active,
        Correct,
        Wrong
    }

    [Header("Sticks")]
    [SerializeField] private StickStage stage1;
    [SerializeField] private StickStage stage2;
    [SerializeField] private StickStage stage3;
    [SerializeField] private StickStage stage4;
    [SerializeField] private StickStage stage5;

    [Header("Board")]
    [SerializeField] private TMP_Text boardText;

    [Header("Wrong")]
    [SerializeField, Min(0f)] private float wrongDuration = 0.5f;

    private stick3d18[] sticks;
    private StickState[] stickStates;

    private Puzzle18 puzzle;

    private bool reportedSolved = false;
    private int wrongIndex = -1;
    private float wrongUntil;

    private void Awake()
    {
        StickStage[] stages =
        {
            stage1, stage2, stage3, stage4, stage5
        };

        sticks = new stick3d18[20];
        stickStates = new StickState[20];

        for (int i = 0; i < stages.Length; i++)
        {
            stick3d18[] stageSticks = stages[i].GetSticks();

            for (int j = 0; j < stageSticks.Length; j++)
            {
                stick3d18 stick = stageSticks[j];

                if (stick == null) continue;

                stick.Setup(this, i + 1, j + 1);

                sticks[stick.StickIndex] = stick;
            }
        }
    }

    private void Update()
    {
        if (puzzle == null)
        {
            puzzle = CoopPuzzle.Find<Puzzle18>(Puzzle18.Key);

            if (puzzle == null) return;
        }

        if (wrongIndex >= 0 && Time.time >= wrongUntil)
            wrongIndex = -1;

        UpdateBoard();
        UpdateSticks();
        CheckSolved();
    }

    // 막대 상호작용 가능 여부
    public bool CanPressStick(stick3d18 stick)
    {
        if (!isActiveAndEnabled)
            return false;

        if (puzzle == null || puzzle.Solved || stick == null)
            return false;

        // 오답 연출 중 상호작용 차단
        if (wrongIndex >= 0)
            return false;

        int index = stick.StickIndex;

        if (index < 0 || index >= puzzle.BarCount)
            return false;

        // 3D가 누르는 차례인지 확인
        if (puzzle.ActorSide != PuzzleDimension.ThreeD)
            return false;

        // 현재 단계의 막대인지 확인
        if (!puzzle.IsCurrentStageBar(index))
            return false;

        return true;
    }

    // 막대 상호작용
    public void TryPressStick(stick3d18 stick)
    {
        if (!CanPressStick(stick))
            return;

        int index = stick.StickIndex;

        // PressBar 호출 후 단계가 바뀌므로 연출용 판정은 먼저 확인
        bool correct = puzzle.IsAnswer(index);

        if (!correct)
        {
            wrongIndex = index;
            wrongUntil = Time.time + wrongDuration;
        }

        puzzle.PressBar(index);

        Debug.Log($"[3D-18] {(correct ? "정답" : "오답")}! Stick {index}");

        if (puzzle != null)
        {
            UpdateBoard();
            UpdateSticks();
        }
    }

    private void OnDisable()
    {
        wrongIndex = -1;
    }

    private void UpdateBoard()
    {
        if (boardText == null) return;

        boardText.text =
            puzzle.BoardTextFor(PuzzleDimension.ThreeD);
    }

    private void UpdateSticks()
    {
        if (sticks == null) return;

        foreach (var stick in sticks)
        {
            if (stick == null) continue;

            int index = stick.StickIndex;

            if (index == wrongIndex && !puzzle.Solved)
            {
                SetStickState(stick, StickState.Wrong);
                continue;
            }

            if (puzzle.IsBarLit(index))
            {
                SetStickState(stick, StickState.Correct);
            }

            else if (CanPressStick(stick))
            {
                SetStickState(stick, StickState.Active);
            }

            else
            {
                SetStickState(stick, StickState.Inactive);
            }
        }
    }

    // 막대 상태별 불빛 변경
    private void SetStickState(
        stick3d18 stick,
        StickState state)
    {
        int index = stick.StickIndex;

        // 상태가 동일하면 갱신하지 않음
        if (stickStates[index] == state)
            return;

        stickStates[index] = state;

        switch (state)
        {
            case StickState.Inactive:
                stick.TurnOff();
                break;

            case StickState.Active:
                stick.SetActiveLight();
                break;

            case StickState.Correct:
                stick.SetCorrectLight();
                break;

            case StickState.Wrong:
                stick.SetWrongLight();
                break;
        }
    }

    // 퍼즐 완료 확인
    private void CheckSolved()
    {
        if (!puzzle.Solved)
        {
            reportedSolved = false;
            return;
        }

        if (reportedSolved)
            return;

        if (PuzzleManager.Instance == null)
            return;

        PuzzleManager.Instance.ReportSolved(
            Puzzle18.Id3D,
            PuzzleDimension.ThreeD
        );

        reportedSolved = true;

        Debug.Log("[3D-18] 퍼즐 완료!");
    }
}
