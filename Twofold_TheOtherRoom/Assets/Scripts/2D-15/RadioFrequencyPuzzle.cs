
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
    [SerializeField] private float minimumFrequency = 0f;
    [SerializeField] private float maximumFrequency = 180f;

    [SerializeField] private float frequencyStep = 0.1f;

    [Header("다이얼 회전 설정")]

    // 주파수가 변경되는 각도 구간
    [SerializeField] private float angleStep = 45f;

    // 각도 구간마다 변경되는 주파수
    [SerializeField] private float frequencyChangePerStep = 0.1f;

    // 너무 작은 마우스 움직임은 무시
    [SerializeField] private float minimumDragAngle = 2f;

    [Header("정답 주파수")]
    [SerializeField]
    private float[] targetFrequencies =
    {
        171.2f,
        160.1f,
        163.8f,
        175.5f
    };

    [Header("알파벳 소리")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip[] alphabetSounds;

    private float currentFrequency;
    private float previousMouseAngle;
    private float visualDialAngle;

    // 드래그 중 누적된 회전 각도
    private float accumulatedAngle;

    // 드래그 시작 시점의 주파수
    private float startFrequency;

    private int currentTargetIndex;
    private bool isDragging;
    private bool isPuzzleComplete;

    private void Start()
    {
        if (dialRect == null)
        {
            dialRect = transform as RectTransform;
        }

        if (resetButton != null)
        {
            resetButton.onClick.AddListener(ResetPuzzle);
        }

        ResetPuzzle();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (isPuzzleComplete)
        {
            return;
        }

        isDragging = true;

        // 처음 잡은 위치를 기준으로 회전량 계산
        previousMouseAngle = GetMouseAngle(eventData);

        accumulatedAngle = 0f;
        startFrequency = currentFrequency;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || isPuzzleComplete)
        {
            return;
        }

        float currentMouseAngle = GetMouseAngle(eventData);

        float angleDifference = Mathf.DeltaAngle(
            previousMouseAngle,
            currentMouseAngle
        );

        previousMouseAngle = currentMouseAngle;

        // 시계 방향을 양수로 누적
        accumulatedAngle -= angleDifference;

        // 다이얼 이미지를 마우스 방향으로 회전
        visualDialAngle += angleDifference;

        if (dialRect != null)
        {
            dialRect.localEulerAngles = new Vector3(
                0f,
                0f,
                visualDialAngle
            );
        }

        // 회전 각도에 따른 주파수 미리보기
        UpdateFrequencyByAngle();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isDragging)
        {
            return;
        }

        isDragging = false;

        // 마우스를 놓으면 주파수 확정
        UpdateFrequencyByAngle();

        // 실제로 다이얼을 돌렸을 때만 정답 검사
        if (Mathf.Abs(accumulatedAngle) >= minimumDragAngle)
        {
            CheckCorrectFrequency();
        }

        accumulatedAngle = 0f;
    }

    private float GetMouseAngle(PointerEventData eventData)
    {
        Camera eventCamera = eventData.pressEventCamera;
        RectTransform referenceRect =
            dialRect.parent as RectTransform;

        if (referenceRect == null)
        {
            referenceRect = dialRect;
        }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            referenceRect,
            eventData.position,
            eventCamera,
            out Vector2 localMousePosition
        );

        Vector3 centerWorld =
            dialRect.TransformPoint(dialRect.rect.center);

        Vector2 dialCenter =
            referenceRect.InverseTransformPoint(centerWorld);

        Vector2 direction =
            localMousePosition - dialCenter;

        return Mathf.Atan2(
            direction.y,
            direction.x
        ) * Mathf.Rad2Deg;
    }

    private void UpdateFrequencyByAngle()
    {
        float absoluteAngle = Mathf.Abs(accumulatedAngle);

        // 클릭하거나 아주 조금 움직였을 때는 변경 X
        if (absoluteAngle < minimumDragAngle)
        {
            currentFrequency = startFrequency;

            UpdateFrequencyText();
            return;
        }

        // 0~45도: 1단계
        // 45~90도: 2단계
        // 90~135도: 3단계
        int steps = Mathf.CeilToInt(
            absoluteAngle / Mathf.Max(angleStep, 0.01f)
        );

        // 시계 방향: 증가, 반시계 방향: 감소
        float direction = Mathf.Sign(accumulatedAngle);

        float frequencyChange =
            steps * frequencyChangePerStep * direction;

        currentFrequency =
            startFrequency + frequencyChange;

        currentFrequency = Mathf.Clamp(
            currentFrequency,
            minimumFrequency,
            maximumFrequency
        );

        currentFrequency = Mathf.Round(
            currentFrequency / frequencyStep
        ) * frequencyStep;

        currentFrequency = RoundToOneDecimal(
            currentFrequency
        );

        UpdateFrequencyText();
    }

    private void CheckCorrectFrequency()
    {
        if (isPuzzleComplete)
        {
            return;
        }

        if (currentTargetIndex >= targetFrequencies.Length)
        {
            return;
        }

        float expectedFrequency =
            RoundToOneDecimal(
                targetFrequencies[currentTargetIndex]
            );

        if (Mathf.Approximately(
            currentFrequency,
            expectedFrequency
        ))
        {
            Debug.Log(
                $"{currentTargetIndex + 1}번째 주파수 정답: " +
                $"{expectedFrequency:F1} MHz"
            );

            PlayAlphabetSound(currentTargetIndex);

            currentTargetIndex++;

            if (currentTargetIndex >= targetFrequencies.Length)
            {
                CompletePuzzle();
            }
            else
            {
                Debug.Log(
                    $"다음 단계로 진행합니다. " +
                    $"현재 진행도: {currentTargetIndex} / " +
                    $"{targetFrequencies.Length}"
                );
            }
        }
        else
        {
            Debug.Log(
                $"현재 주파수 {currentFrequency:F1} MHz는 " +
                $"{currentTargetIndex + 1}번째 정답이 아닙니다."
            );
        }
    }

    private void PlayAlphabetSound(int soundIndex)
    {
        if (audioSource == null)
        {
            return;
        }

        if (alphabetSounds == null)
        {
            return;
        }

        if (
            soundIndex < 0 ||
            soundIndex >= alphabetSounds.Length
        )
        {
            return;
        }

        if (alphabetSounds[soundIndex] == null)
        {
            return;
        }

        audioSource.PlayOneShot(
            alphabetSounds[soundIndex]
        );
    }

    private void CompletePuzzle()
    {
        isPuzzleComplete = true;
        isDragging = false;

        if (PuzzleManager.Instance != null)
        {
            PuzzleManager.Instance.ReportSolved(
                puzzleId,
                dimension
            );
        }
        else
        {
            Debug.LogWarning(
                "씬에서 PuzzleManager를 찾을 수 없습니다."
            );
        }

        Debug.Log(
            "clear"
        );
    }

    public void ResetPuzzle()
    {
        currentFrequency = minimumFrequency;
        currentTargetIndex = 0;

        isDragging = false;
        isPuzzleComplete = false;

        visualDialAngle = 0f;
        accumulatedAngle = 0f;
        startFrequency = minimumFrequency;

        if (dialRect != null)
        {
            dialRect.localEulerAngles = Vector3.zero;
        }

        if (audioSource != null)
        {
            audioSource.Stop();
        }

        UpdateFrequencyText();

        Debug.Log(
            "주파수 퍼즐이 초기화되었습니다."
        );
    }

    private void UpdateFrequencyText()
    {
        if (frequencyText != null)
        {
            frequencyText.text =
                $"{currentFrequency:F1} MHz";
        }
    }

    private float RoundToOneDecimal(float value)
    {
        return Mathf.Round(value * 10f) / 10f;
    }

    private void OnDestroy()
    {
        if (resetButton != null)
        {
            resetButton.onClick.RemoveListener(
                ResetPuzzle
            );
        }
    }
}
