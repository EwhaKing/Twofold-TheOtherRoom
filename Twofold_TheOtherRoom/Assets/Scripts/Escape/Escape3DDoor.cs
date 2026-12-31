using UnityEngine;

/// <summary>탈출 방 3D 문. 단계를 통과하면 두 문짝이 좌우로 열림</summary>
public class Escape3DDoor : MonoBehaviour
{
    [Tooltip("문 번호 (0~)")]
    [SerializeField, Min(0)] private int doorIndex;

    [Header("좌우 문짝")]
    [SerializeField] private Transform leftPanel;
    [SerializeField] private Transform rightPanel;

    [Header("열림")]
    [Tooltip("문짝 하나가 옆으로 밀리는 거리")]
    [SerializeField, Min(0f)] private float slideDistance = 1f;
    [SerializeField, Min(0.01f)] private float openDuration = 1.5f;

    private readonly CoopPuzzleLink<EscapePuzzle> _puzzle = new();

    private Vector3 _leftClosed;
    private Vector3 _rightClosed;
    private float _openAmount;

    private void Awake()
    {
        if (leftPanel == null || rightPanel == null)
        {
            Debug.LogError($"[{nameof(Escape3DDoor)}] 문짝 연결 안 됨", this);
            enabled = false;
            return;
        }

        _leftClosed = leftPanel.localPosition;
        _rightClosed = rightPanel.localPosition;
    }

    private void Update()
    {
        bool open = _puzzle.TryGet(out EscapePuzzle puzzle) && puzzle.IsDoorOpen(doorIndex);
        float target = open ? 1f : 0f;
        if (Mathf.Approximately(_openAmount, target)) return;

        _openAmount = Mathf.MoveTowards(_openAmount, target, Time.deltaTime / openDuration);

        Vector3 offset = Vector3.right * (slideDistance * Mathf.SmoothStep(0f, 1f, _openAmount));
        leftPanel.localPosition = _leftClosed - offset;
        rightPanel.localPosition = _rightClosed + offset;
    }
}
