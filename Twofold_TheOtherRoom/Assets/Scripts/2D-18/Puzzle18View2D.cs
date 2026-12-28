using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Puzzle18View2D : MonoBehaviour
{
    [SerializeField] private RectTransform bars;
    [SerializeField] private TMP_Text boardText;
    [SerializeField] private GameObject mirrorPiece;
    [SerializeField] private GameObject actualMirrorPiece;

    [SerializeField] private Color idleColor = new Color32(125, 125, 125, 255);
    [SerializeField] private Color currentColor = Color.white;
    [SerializeField] private Color litColor = new Color32(153, 198, 77, 255);
    [SerializeField] private Color wrongColor = new Color32(200, 80, 80, 255);

    private readonly CoopPuzzleLink<Puzzle18> puzzle = new();

    private Button[] buttons;
    private Image[] fills;
    private int wrongBar = -1;
    private float wrongUntil;
    private bool mirrorRevealed;

    private void Awake()
    {
        if (bars == null || boardText == null || bars.childCount == 0)
        {
            Debug.LogError("2D-18: Bars와 Board Text를 연결해 주세요.", this);
            enabled = false;
            return;
        }

        buttons = new Button[bars.childCount];
        fills = new Image[bars.childCount];

        for (int i = 0; i < buttons.Length; i++)
        {
            Transform bar = bars.GetChild(i);
            Transform fill = bar.Find("Fill");

            buttons[i] = bar.GetComponent<Button>();
            fills[i] = fill != null ? fill.GetComponent<Image>() : null;

            if (bar.name != $"Bar_{i:00}" || buttons[i] == null || fills[i] == null)
            {
                Debug.LogError(
                    $"2D-18: Bar_{i:00}의 순서, Button, Fill을 확인해 주세요.",
                    this);
                enabled = false;
                return;
            }
        }

        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;
            buttons[i].interactable = false;
            fills[i].color = idleColor;
            buttons[i].onClick.AddListener(() => OnBarClicked(index));
        }

        boardText.text = "";

        if (mirrorPiece != null)
            mirrorPiece.SetActive(false);

        if (actualMirrorPiece != null)
            actualMirrorPiece.SetActive(false);
    }

    private void Update()
    {
        if (!puzzle.TryGet(out var p))
        {
            foreach (Button button in buttons)
                button.interactable = false;

            return;
        }

        if (buttons.Length != p.BarCount)
        {
            Debug.LogError(
                $"2D-18: 화면에 막대 {buttons.Length}개, 공유 퍼즐에 {p.BarCount}개가 있어요.",
                this);
            enabled = false;
            return;
        }

        bool solved = p.Solved;
        bool myTurn = !solved && p.ActorSide == PuzzleDimension.TwoD;

        boardText.text = solved && mirrorPiece != null
            ? ""
            : p.BoardTextFor(PuzzleDimension.TwoD);

        for (int i = 0; i < buttons.Length; i++)
        {
            bool canClick = myTurn && p.IsCurrentStageBar(i);
            bool flashingWrong = i == wrongBar && Time.unscaledTime < wrongUntil;

            buttons[i].interactable = canClick;

            if (flashingWrong)
                fills[i].color = wrongColor;
            else if (p.IsBarLit(i))
                fills[i].color = litColor;
            else
                fills[i].color = canClick ? currentColor : idleColor;
        }

        bool showMirrorPixel = solved && !mirrorRevealed;
        if (mirrorPiece != null && mirrorPiece.activeSelf != showMirrorPixel)
            mirrorPiece.SetActive(showMirrorPixel);

        PuzzleManager manager = PuzzleManager.Instance;
        if (solved && manager != null && !manager.IsSolved(Puzzle18.Id2D))
            manager.ReportSolved(Puzzle18.Id2D, PuzzleDimension.TwoD);
    }

    private void OnBarClicked(int index)
    {
        if (!isActiveAndEnabled ||
            !puzzle.TryGet(out var p) ||
            p.Solved ||
            p.ActorSide != PuzzleDimension.TwoD ||
            !p.IsCurrentStageBar(index))
        {
            return;
        }

        if (p.IsAnswer(index))
        {
            wrongBar = -1;
        }
        else
        {
            wrongBar = index;
            wrongUntil = Time.unscaledTime + 0.2f;
        }

        p.PressBar(index);
    }

    public void RevealMirror()
    {
        if (!isActiveAndEnabled ||
            mirrorRevealed ||
            mirrorPiece == null ||
            actualMirrorPiece == null ||
            !puzzle.TryGet(out var p) ||
            !p.Solved)
        {
            return;
        }

        mirrorRevealed = true;
        mirrorPiece.SetActive(false);
        actualMirrorPiece.SetActive(true);
    }
}