using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class RadioFrequencyPuzzle :
    MonoBehaviour,
    IPointerDownHandler,
    IDragHandler,
    IPointerUpHandler
{
    [Header("퍼즐 정보")]
    public string puzzleId = "2D-15";
    public PuzzleDimension dimension = PuzzleDimension.TwoD;

    [Header("UI 연결")]
    [SerializeField] private RectTransform dialRect;
    [SerializeField] private TMP_Text frequencyText;
    [SerializeField] private Button resetButton;

    [Header("주파수 설정")]
    [SerializeField] private float minimumFrequency = 160f;
    [SerializeField] private float maximumFrequency = 170f;

    [SerializeField] private float frequencyStep = 0.1f;

    [Header("다이얼 회전 설정")]
    [SerializeField] private float angleStep = 45f;
    [SerializeField] private float frequencyChangePerStep = 0.1f;
    [SerializeField] private float minimumDragAngle = 2f;

    [Header("정답 주파수")]
    [SerializeField] private float[] targetFrequencies =
    {
        163.5f,
        160.2f,
        168.7f,
        165.9f
    };

    private static readonly SFXType[] AlphabetSounds =
    {
        SFXType.AlphaS,
        SFXType.AlphaE,
        SFXType.AlphaL,
        SFXType.AlphaF
    };

    private float currentFrequency;
    private float previousMouseAngle;
    private float accumulatedAngle;
    private float startFrequency;
    private int currentTargetIndex;
    private bool isDragging;

    private void Start()
    {
        if (dialRect == null)
            dialRect = transform as RectTransform;

        if (resetButton != null)
            resetButton.onClick.AddListener(ResetPuzzle);

        ResetPuzzle();
    }

    private void OnDestroy()
    {
        if (resetButton != null)
            resetButton.onClick.RemoveListener(ResetPuzzle);
    }

    public void ResetPuzzle()
    {
        isDragging = false;
        currentTargetIndex = 0;
        currentFrequency = minimumFrequency;

        if (resetButton != null)
            resetButton.interactable = true;

        if (dialRect != null)
            dialRect.localEulerAngles = Vector3.zero;

        UpdateFrequencyText();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (dialRect == null || currentTargetIndex >= targetFrequencies.Length)
            return;

        isDragging = true;
        previousMouseAngle = GetMouseAngle(eventData);
        accumulatedAngle = 0f;
        startFrequency = currentFrequency;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging)
            return;

        float angle = GetMouseAngle(eventData);
        float delta = Mathf.DeltaAngle(previousMouseAngle, angle);
        previousMouseAngle = angle;

        // 시계 방향으로 돌리면 주파수가 증가한다.
        dialRect.Rotate(0f, 0f, delta);
        accumulatedAngle -= delta;

        float frequency = GetDialFrequency();
        if (Mathf.Approximately(currentFrequency, frequency))
            return;

        currentFrequency = frequency;
        UpdateFrequencyText();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isDragging)
            return;

        isDragging = false;
        if (Mathf.Abs(accumulatedAngle) >= minimumDragAngle)
            CheckCorrectFrequency();
    }

    private float GetMouseAngle(PointerEventData eventData)
    {
        RectTransform referenceRect = dialRect.parent as RectTransform ?? dialRect;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            referenceRect, eventData.position, eventData.pressEventCamera, out Vector2 position);

        Vector2 center = referenceRect.InverseTransformPoint(dialRect.TransformPoint(dialRect.rect.center));
        Vector2 direction = position - center;
        return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }

    private float GetDialFrequency()
    {
        float angle = Mathf.Abs(accumulatedAngle);
        if (angle < minimumDragAngle)
            return startFrequency;

        int steps = Mathf.CeilToInt(angle / Mathf.Max(angleStep, 0.01f));
        float change = steps * frequencyChangePerStep * Mathf.Sign(accumulatedAngle);
        float frequency = Mathf.Clamp(startFrequency + change, minimumFrequency, maximumFrequency);
        return RoundToOneDecimal(Mathf.Round(frequency / frequencyStep) * frequencyStep);
    }

    private void CheckCorrectFrequency()
    {
        float target = RoundToOneDecimal(targetFrequencies[currentTargetIndex]);
        if (!Mathf.Approximately(currentFrequency, target))
            return;

        if (SoundManager.Instance != null && currentTargetIndex < AlphabetSounds.Length)
            SoundManager.Instance.PlaySFX(AlphabetSounds[currentTargetIndex]);

        currentTargetIndex++;
        if (currentTargetIndex < targetFrequencies.Length)
            return;

        if (resetButton != null)
            resetButton.interactable = false;

        if (PuzzleManager.Instance != null)
            PuzzleManager.Instance.ReportSolved(puzzleId, dimension);
        else
            Debug.LogWarning("씬에서 PuzzleManager를 찾을 수 없습니다.");
    }

    private void UpdateFrequencyText()
    {
        if (frequencyText != null)
            frequencyText.text = $"{currentFrequency:F1} MHz";
    }

    private static float RoundToOneDecimal(float value)
    {
        return Mathf.Round(value * 10f) / 10f;
    }
}