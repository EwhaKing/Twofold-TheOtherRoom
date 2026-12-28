using TMPro;
using UnityEngine;

public class NumberAlphabetPuzzle : MonoBehaviour
{
    private enum PuzzleStep
    {
        Number,
        Alphabet
    }

    [Header("Puzzle 정보")]
    [SerializeField] private string puzzleId = "2D-12";
    [SerializeField] private PuzzleDimension dimension = PuzzleDimension.TwoD;

    [Header("UI")]
    [SerializeField] private GameObject numberPanel;
    [SerializeField] private GameObject alphabetPanel;

    [Header("잠금 UI")]
    [SerializeField] private CanvasGroup puzzleCanvasGroup;
    [SerializeField] private GameObject lockPanel;
    [SerializeField] private TMP_Text lockTimerText;
    [SerializeField] private GameObject numberQuestion;
    [SerializeField] private GameObject alphabetQuestion;

    [Header("정답")]
    [SerializeField] private int correctNumber = 4;
    [SerializeField] private string correctAlphabet = "H";

    [Header("오답 설정")]
    [SerializeField] private int maxWrongAnswers = 3;
    [SerializeField] private float lockTime = 5f;
    private const float MaxLockTime = 15f;
    private float lockDuration;
    private int displayedSeconds;

    private PuzzleStep currentStep;
    private int wrongCount;

    private bool isLocked;
    private bool isSolved;

    // 잠금 해제 시각 (unscaledTime 기준)
    private float lockEndTime;

    private void Start()
    {
        ResetPuzzle();
    }

    private void Update()
    {
        if (isLocked) RefreshLock();
    }

    public void SelectNumber(int number)
    {
        if (!CanInput()) return;
        if (currentStep != PuzzleStep.Number) return;

        if (number == correctNumber)
        {
            wrongCount = 0;
            ShowQuestion(PuzzleStep.Alphabet);
        }
        else
        {
            WrongAnswer();
        }
    }

    public void SelectAlphabet(string alphabet)
    {
        if (!CanInput()) return;
        if (currentStep != PuzzleStep.Alphabet) return;

        if (alphabet.Trim().ToUpper() == correctAlphabet.Trim().ToUpper())
        {
            PuzzleClear();
        }
        else
        {
            WrongAnswer();
        }
    }

    private bool CanInput()
    {
        return !isLocked && !isSolved;
    }

    private void WrongAnswer()
    {
        wrongCount++;

        if (wrongCount >= maxWrongAnswers)
            Lock();
    }

    private void Lock()
    {
        isLocked = true;
        lockDuration = Mathf.Min(lockDuration + lockTime, MaxLockTime);
        lockEndTime = Time.unscaledTime + lockDuration;
        displayedSeconds = -1;
        SetInput(false);

        RefreshLock();
    }

    private void RefreshLock()
    {
        float remaining = lockEndTime - Time.unscaledTime;

        if (remaining <= 0f)
        {
            Unlock();
            return;
        }

        int seconds = Mathf.CeilToInt(remaining);
        if (lockTimerText != null && seconds != displayedSeconds)
        {
            displayedSeconds = seconds;
            lockTimerText.text = $"{maxWrongAnswers}번 연속 오류 - {seconds:00}초 후 다시 시도";
        }
    }

    private void Unlock()
    {
        isLocked = false;
        wrongCount = 0;

        SetInput(true);
    }

    private void ShowQuestion(PuzzleStep step)
    {
        currentStep = step;
        if (numberPanel != null) numberPanel.SetActive(step == PuzzleStep.Number);
        if (alphabetPanel != null) alphabetPanel.SetActive(step == PuzzleStep.Alphabet);
    }

    private void PuzzleClear()
    {
        isSolved = true;

        SetInput(false);

        if (lockTimerText != null)
            lockTimerText.text = "정답";

        if (PuzzleManager.Instance != null)
        {
            PuzzleManager.Instance.ReportSolved(puzzleId, dimension);
        }
        else
        {
            Debug.LogError("PuzzleManager를 찾을 수 없습니다.");
        }
    }

    private void SetInput(bool enable)
    {
        if (puzzleCanvasGroup != null)
        {
            puzzleCanvasGroup.interactable = enable;
            puzzleCanvasGroup.blocksRaycasts = true;
        }

        if (numberQuestion != null) numberQuestion.SetActive(enable);
        if (alphabetQuestion != null) alphabetQuestion.SetActive(enable);
        if (lockPanel != null) lockPanel.SetActive(!enable);
    }

    [ContextMenu("Reset Puzzle")]
    public void ResetPuzzle()
    {
        isSolved = false;
        lockDuration = 0f;
        isLocked = false;
        wrongCount = 0;

        SetInput(true);

        ShowQuestion(PuzzleStep.Number);
    }
}