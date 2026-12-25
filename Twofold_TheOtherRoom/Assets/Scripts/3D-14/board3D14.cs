using UnityEngine;
using System.Collections;

public class board3D14 : MonoBehaviour, IInteractable, ICloseInspection
{
    [System.Serializable]
    public class FigureAnswer
    {
        public figure3D14 figure;
        public FigurePositionName correctPosition;
    }
    
    [Header("Figures & Answers")]
    [SerializeField] private FigureAnswer[] figureAnswers;

    [Header("Clear Animation")]
    [SerializeField] private Transform shelf;
    [SerializeField] private float shelfMoveDistance = 1f;
    [SerializeField] private float shelfMoveDuration = 1f;
    // shelf와 같은 만큼 따라 움직이는 오브젝트
    [SerializeField] private Transform[] shelfFollowers;

    [Header("Inspection Camera")]
    [SerializeField] private InspectionCameraRig cameraRig;

    // 이 퍼즐의 보기 카메라 rig
    public InspectionCameraRig CameraRig => cameraRig;

    private bool shelfMoved = false;
    private Transform[] followerParents;
    private RigidbodyInterpolation[] followerInterpolations;

    private bool _isSolved = false;
    public bool IsSolved => _isSolved;

    public void CloseInspection()
    {
        EndInspection();
    }

    public void EndInspection()
    {
        if (InspectionUIController.Instance != null)
            InspectionUIController.Instance.Hide(this);

        if (cameraRig != null)
            cameraRig.ExitView();

        // 해결 후 재진입 차단
        if (_isSolved && TryGetComponent(out Collider interactCollider))
            interactCollider.enabled = false;
    }

    public void Interact()
    {
        if (_isSolved) return;

        if (cameraRig == null)
        {
            Debug.LogWarning(
                "[board3D14] InspectionCameraRig가 연결되지 않았습니다."
            );

            return;
        }
        
        if (InspectionUIController.Instance != null)
            InspectionUIController.Instance.Show(this);

        cameraRig.StartView();
    }

    public bool CanMoveToPosition(
        figure3D14 movingFigure,
        FigurePositionName targetPosition)

    {
        foreach (FigureAnswer answer in figureAnswers)
        {
            if (answer == null || answer.figure == null)
                continue;

            if (answer.figure == movingFigure)
                continue;

            if (answer.figure.GetCurrentPositionName() == targetPosition)
            {
                return false;
            }
        }
        return true;
    }

    private IEnumerator MoveShelf()
    {
        shelfMoved = true;

        Vector3 startPosition = shelf.localPosition;
        Vector3 targetPosition = startPosition + Vector3.forward * shelfMoveDistance;
        AttachFollowers();

        float elapsed = 0f;

        while (elapsed < shelfMoveDuration)
        {
            elapsed += Time.deltaTime;

            float t = elapsed / shelfMoveDuration;

            // 부드럽게 움직이기
            t = Mathf.SmoothStep(0f, 1f, t);

            shelf.localPosition =
                Vector3.Lerp(startPosition, targetPosition, t);

            yield return null;
        }

        shelf.localPosition = targetPosition;
        DetachFollowers();
    }

    // shelf에 임시 부착, 부모 이동과 충돌하는 보간 해제
    private void AttachFollowers()
    {
        if (shelfFollowers == null) return;

        followerParents = new Transform[shelfFollowers.Length];
        followerInterpolations = new RigidbodyInterpolation[shelfFollowers.Length];

        for (int i = 0; i < shelfFollowers.Length; i++)
        {
            Transform follower = shelfFollowers[i];
            if (follower == null) continue;

            followerParents[i] = follower.parent;

            if (follower.TryGetComponent(out Rigidbody body))
            {
                followerInterpolations[i] = body.interpolation;
                body.interpolation = RigidbodyInterpolation.None;
            }

            follower.SetParent(shelf, true);
        }
    }

    // 원래 부모로 복귀, 거울 스냅이 부모 기준 localPosition
    private void DetachFollowers()
    {
        if (shelfFollowers == null) return;

        for (int i = 0; i < shelfFollowers.Length; i++)
        {
            Transform follower = shelfFollowers[i];
            if (follower == null) continue;

            follower.SetParent(followerParents[i], true);

            if (follower.TryGetComponent(out Rigidbody body))
            {
                body.position = follower.position;
                body.rotation = follower.rotation;
                body.interpolation = followerInterpolations[i];
            }
        }
    }
    public void CheckPuzzleSolved()
    {
        if (figureAnswers == null || figureAnswers.Length == 0)
            return;

        foreach (FigureAnswer answer in figureAnswers)
        {
            if (answer == null || answer.figure == null)
                return;

            if (answer.figure.GetCurrentPositionName() != answer.correctPosition)
            {
                return;
            }
        }

        Debug.Log("[FigureBoardPuzzle] ★ 퍼즐 성공 ★");
        _isSolved = true;

        if (shelf != null && !shelfMoved)
        {
            StartCoroutine(MoveShelf());
        }

        PuzzleManager.Instance.ReportSolved
        (
            "3D-14", PuzzleDimension.ThreeD
        );
    }
}
    