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

    [Header("Sticks")]
    [SerializeField] private StickStage stage1;
    [SerializeField] private StickStage stage2;
    [SerializeField] private StickStage stage3;
    [SerializeField] private StickStage stage4;
    [SerializeField] private StickStage stage5;

    [Header("Board")]
    [SerializeField] private TMP_Text boardText;

    private stick3d18[] sticks;

    private Puzzle18 puzzle;
    private bool reportedSolved = false;

    private void Awake()
    {
        StickStage[] stages =
        {
            stage1, stage2, stage3, stage4, stage5
        };

        sticks = new stick3d18[20];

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

        UpdateBoard();
        UpdateSticks();
        CheckSolved();
    }

    // 막대 상호작용
    public void TryPressStick(stick3d18 stick)
    {
        if (puzzle == null || puzzle.Solved || stick == null)
            return;

        int index = stick.StickIndex;

        if (index < 0 || index >= puzzle.BarCount)
            return;

        if (puzzle.ActorSide != PuzzleDimension.ThreeD)
            return;

        if (!puzzle.IsCurrentStageBar(index))
            return;

        if (puzzle.IsAnswer(index))
        {
            Debug.Log($"[3D-18] 정답! Stick {index}");
        }
        else
        {
            stick.BlinkWrong();
            Debug.Log($"[3D-18] 오답! Stick {index}");
        }

        // 정답: 다음 단계 / 오답: 첫 번째 단계
        puzzle.PressBar(index);
    }

    // 전광판 갱신
    private void UpdateBoard()
    {
        if (boardText == null) return;

        boardText.text =
            puzzle.BoardTextFor(PuzzleDimension.ThreeD);
    }

    // 막대 불빛 갱신
    private void UpdateSticks()
    {
        if (sticks == null) return;

        foreach (var stick in sticks)
        {
            if (stick == null) continue;

            stick.SetLit(puzzle.IsBarLit(stick.StickIndex));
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