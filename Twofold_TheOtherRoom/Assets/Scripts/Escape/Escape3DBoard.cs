using TMPro;
using UnityEngine;

/// <summary>탈출 방 3D 문 위 전광판. 2D 입력 결과 표시</summary>
public class Escape3DBoard : MonoBehaviour
{
    [Tooltip("문 번호. 0부터. 아래 문의 Door Index와 같게")]
    [SerializeField, Min(0)] private int doorIndex;
    [SerializeField] private TMP_Text boardText;

    [Header("문구")]
    [SerializeField] private string idleMessage = "INPUT: 2D";
    [SerializeField] private string correctMessage = "CORRECT";
    [SerializeField] private string wrongMessage = "WRONG";

    [Header("색")]
    [SerializeField] private Color idleColor = Color.white;
    [SerializeField] private Color correctColor = new Color32(93, 220, 90, 255);
    [SerializeField] private Color wrongColor = new Color32(230, 60, 60, 255);

    private readonly CoopPuzzleLink<EscapePuzzle> _puzzle = new();

    private void Awake()
    {
        if (boardText == null)
        {
            Debug.LogError($"[{nameof(Escape3DBoard)}] 글자 연결 안 됨", this);
            enabled = false;
            return;
        }

        Show(idleMessage, idleColor);
    }

    private void Update()
    {
        if (!_puzzle.TryGet(out EscapePuzzle puzzle)) return;

        if (puzzle.IsDoorOpen(doorIndex)) Show(correctMessage, correctColor);
        else if (puzzle.IsWrong(doorIndex)) Show(wrongMessage, wrongColor);
        else Show(idleMessage, idleColor);
    }

    private void Show(string message, Color color)
    {
        boardText.text = message;
        boardText.color = color;
    }
}
