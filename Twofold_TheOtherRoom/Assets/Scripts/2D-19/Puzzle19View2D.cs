using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Puzzle19View2D : MonoBehaviour
{
    [Header("운전석 화면")]
    [SerializeField] private RectTransform shakeRoot;
    [SerializeField] private Image cockpit;
    [SerializeField] private Sprite unbrokenSprite;
    [SerializeField] private Sprite brokenSprite;

    [Header("계기판")]
    [SerializeField] private RectTransform needlePivot;
    [SerializeField] private RectTransform targetRange;
    [SerializeField] private Image[] gaugeFills = new Image[3];

    [Tooltip("각 속도 눈금에 바늘을 손으로 맞췄을 때의 Rotation Z")]
    [SerializeField] private float angleAtZero = 120f;
    [SerializeField] private float angleAt240 = -120f;

    [SerializeField] private Color progressColor = new Color32(242, 191, 54, 255);
    [SerializeField] private Color completedColor = new Color32(93, 194, 90, 255);

    [Header("획득용 거울조각")]
    [SerializeField] private GameObject actualMirrorPiece;

    private readonly CoopPuzzleLink<Puzzle19> puzzle = new();

    private Vector2 restPosition;
    private float firstRangeRotation;
    private bool hasSeenUnsolvedState;
    private bool cleared;
    private bool mirrorRevealed;
    private Coroutine impactAnimation;

    private void Awake()
    {
        if (shakeRoot == null || cockpit == null ||
            unbrokenSprite == null || brokenSprite == null ||
            needlePivot == null || targetRange == null ||
            actualMirrorPiece == null || gaugeFills == null ||
            gaugeFills.Length != 3)
        {
            Debug.LogError("2D-19: Inspector 연결을 확인해 주세요.", this);
            enabled = false;
            return;
        }

        foreach (Image fill in gaugeFills)
        {
            if (fill == null)
            {
                Debug.LogError("2D-19: Gauge Fills에 Fill 세 개를 연결해 주세요.", this);
                enabled = false;
                return;
            }

            fill.fillAmount = 0f;
        }

        restPosition = shakeRoot.anchoredPosition;
        firstRangeRotation = targetRange.localEulerAngles.z;
        cockpit.sprite = unbrokenSprite;
        actualMirrorPiece.SetActive(false);
        needlePivot.localRotation = Quaternion.Euler(0f, 0f, angleAtZero);
    }

    private void Update()
    {
        if (cleared)
        {
            if (impactAnimation == null)
                RevealMirrorOnce();

            ReportSolved();
            return;
        }

        if (!puzzle.TryGet(out var p) || p.StageCount == 0)
            return;

        needlePivot.localRotation = Quaternion.Euler(0f, 0f, AngleForSpeed(p.Speed));

        for (int i = 0; i < gaugeFills.Length; i++)
        {
            Image fill = gaugeFills[i];

            if (p.Solved || i < p.CurrentStage)
            {
                fill.color = completedColor;
                fill.fillAmount = 1f;
            }
            else
            {
                fill.color = progressColor;
                fill.fillAmount = i == p.CurrentStage ? p.GaugeFill : 0f;
            }
        }

        if (p.Solved)
        {
            cleared = true;
            cockpit.sprite = brokenSprite;
            targetRange.gameObject.SetActive(false);

            if (hasSeenUnsolvedState)
                impactAnimation = StartCoroutine(PlayImpact());
            else
                RevealMirrorOnce();

            ReportSolved();
            return;
        }

        hasSeenUnsolvedState = true;

        VehicleSpeedStage stage = p.ActiveStage;
        VehicleSpeedStage firstStage = p.GetStage(0);
        float center = (stage.targetMin + stage.targetMax) * 0.5f;
        float firstCenter = (firstStage.targetMin + firstStage.targetMax) * 0.5f;
        float rangeRotation = firstRangeRotation + AngleForSpeed(center) - AngleForSpeed(firstCenter);

        targetRange.localRotation = Quaternion.Euler(0f, 0f, rangeRotation);
    }

    private float AngleForSpeed(float speed)
    {
        return Mathf.Lerp(angleAtZero, angleAt240, Mathf.Clamp01(speed / 240f));
    }

    private IEnumerator PlayImpact()
    {
        const float duration = 0.25f;
        const float amplitude = 16f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float progress = elapsed / duration;
            float offset = Mathf.Sin(progress * Mathf.PI * 6f) * amplitude * (1f - progress);

            shakeRoot.anchoredPosition = restPosition + Vector2.right * offset;

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        shakeRoot.anchoredPosition = restPosition;
        impactAnimation = null;
        RevealMirrorOnce();
    }

    private void OnDisable()
    {
        if (impactAnimation == null)
            return;

        StopCoroutine(impactAnimation);
        impactAnimation = null;
        shakeRoot.anchoredPosition = restPosition;
    }

    private void RevealMirrorOnce()
    {
        if (mirrorRevealed)
            return;

        mirrorRevealed = true;
        actualMirrorPiece.SetActive(true);
    }

    private void ReportSolved()
    {
        PuzzleManager manager = PuzzleManager.Instance;
        if (manager != null && !manager.IsSolved(Puzzle19.Id2D))
            manager.ReportSolved(Puzzle19.Id2D, PuzzleDimension.TwoD);
    }
}