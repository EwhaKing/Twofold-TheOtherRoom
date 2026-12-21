using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Linq;

public class GameManager2D10 : MonoBehaviour
{
    public Tube2D10[] tube;

    public Tube2D10 currentTube;
    public Tube2D10 nextTube;
    public Ball2D10 currentball;
    public Ball2D10 beforeball;

    private Image LightImage;

    public bool isSelected;
    public bool isAnimating;

    [SerializeField] private float liftHeight = 400f;
    [SerializeField] private float ballMoveSpeed = 1900f;

    // 리셋 버튼과 클리어 여부
    [SerializeField] private GameObject resetButton;
    private bool isSolved = false;

    // 진행 중 공 이동
    private enum BallMotion { None, Lift, Drop }

    private BallMotion motion;
    private Vector2 motionEnd;

    void Start()
    {
        isSelected = false;
        isAnimating = false;
    }

    private void OnEnable()
    {
        // 닫힘으로 끊긴 공 이동의 마무리
        if (motion == BallMotion.None) return;

        currentball.GetComponent<RectTransform>().anchoredPosition = motionEnd;

        if (motion == BallMotion.Lift) FinishLift();
        else FinishDrop();
    }

    public void CheckAnswer()
    {
        if (tube[0].solve == true &&
            tube[1].solve == true &&
            tube[2].solve == true)
        {
            isSolved = true;

            if (resetButton != null)
            {
                resetButton.SetActive(false);
            }

            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlaySFX(SFXType.CompleteCorrectBtn);
            }

            PuzzleManager.Instance.ReportSolved(
                "2D-10",
                PuzzleDimension.TwoD
            );
        }
    }

    public void GoUp()
    {
        StartCoroutine(GoUpRoutine());
    }

    public void GoMove()
    {
        StartCoroutine(GoMoveRoutine());
    }

    private IEnumerator GoUpRoutine()
    {
        BeginMotion(BallMotion.Lift, LiftPosition(currentTube));

        yield return StartCoroutine(MoveBall(currentball, motionEnd));

        FinishLift();
    }

    private IEnumerator GoMoveRoutine()
    {
        BeginMotion(BallMotion.Drop, nextTube.GetNextBallPosition(currentball));

        yield return StartCoroutine(MoveBall(currentball, LiftPosition(nextTube)));
        yield return StartCoroutine(MoveBall(currentball, motionEnd));

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(SFXType.GlassBallDrop);
        }

        FinishDrop();
    }

    private void BeginMotion(BallMotion next, Vector2 end)
    {
        isAnimating = true;
        motion = next;
        motionEnd = end;
    }

    private void FinishLift()
    {
        currentTube.Pop();

        motion = BallMotion.None;
        isAnimating = false;
    }

    private void FinishDrop()
    {
        nextTube.Push(currentball);
        currentTube = null;
        nextTube.Answer(nextTube.GetColor());
        nextTube = null;
        currentball = null;
        beforeball = null;

        motion = BallMotion.None;
        isAnimating = false;

        CheckAnswer();
    }

    private Vector2 LiftPosition(Tube2D10 tube)
    {
        Vector2 position = tube.GetPositionForBall(currentball);
        position.y += liftHeight;
        return position;
    }

    private IEnumerator MoveBall(Ball2D10 ball, Vector2 targetPos)
    {
        RectTransform ballRect = ball.GetComponent<RectTransform>();

        while (Vector2.Distance(ballRect.anchoredPosition, targetPos) > 0.1f)
        {
            ballRect.anchoredPosition = Vector2.MoveTowards(
                ballRect.anchoredPosition,
                targetPos,
                ballMoveSpeed * Time.deltaTime
            );

            yield return null;
        }

        ballRect.anchoredPosition = targetPos;
    }

    public bool CanMove()
    {
        if (beforeball == null)
        {
            return true;
        }
        // else if(beforeball.GetColor()!=currentball.GetColor() || nextTube.ball[3]!=null)
        else if (nextTube.ball[3] != null)
        {
            return false;
        }
        else
        {
            return true;
        }
    }

    public void RestartGame()
    {
        // 애니메이션 중이거나 이미 풀었으면 초기화하지 않음
        if (isAnimating || isSolved)
        {
            return;
        }

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(SFXType.DefaultClick);
        }

        foreach (Tube2D10 currentTube in tube)
        {
            currentTube.ResetTube();
        }

        currentTube = null;
        nextTube = null;
        currentball = null;
        beforeball = null;

        isSelected = false;
        isAnimating = false;
    }
}