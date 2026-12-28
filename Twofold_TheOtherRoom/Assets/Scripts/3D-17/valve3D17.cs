using Fusion;
using System.Collections;
using UnityEngine;

public class valve3D17 : MonoBehaviour, IInteractable
{
    [SerializeField] private NetworkObject puzzle17Prefab;
    
    [Header("밸브 회전 설정")]
    [SerializeField] private float rotationAngle = 270f;
    [Min(0f), SerializeField] private float rotationDuration = 3f;
    
    [Header("물 오브젝트 설정")]
    [SerializeField] private Transform waterObject;
    [SerializeField] private float targetWaterY = 5f;
    [Min(0f), SerializeField] private float waterMoveDuration = 5f;

    private Puzzle17 puzzle;
    private bool locked, waterStarted;
    private Coroutine rotation;
    private Collider valveCollider;
    private bool wasActivated;

    
    private void Awake()
    {
        valveCollider = GetComponent<Collider>();
    }

    private void SetLocked(bool value)
    {
        locked = value;
        valveCollider.enabled = !value;
    }

    private bool HasPuzzle()
    {
        if (puzzle == null || puzzle.Object == null || !puzzle.Object.IsValid)
            puzzle = CoopPuzzle.Find<Puzzle17>(Puzzle17.Key);

        return puzzle != null && puzzle.Object != null && puzzle.Object.IsValid
            && puzzle.Runner != null && puzzle.Runner.IsRunning;
    }

    public void Interact()
    {
        if (!isActiveAndEnabled || locked || valveCollider == null || !valveCollider.enabled) return;

        if (!HasPuzzle())
        {
            NetworkRunner runner = FindAnyObjectByType<NetworkRunner>();
            if (runner == null || !runner.IsRunning || puzzle17Prefab == null ||
                puzzle17Prefab.GetComponent<Puzzle17>() == null)
            {
                Debug.LogWarning("실행 중인 Runner와 Puzzle17 프리팹을 확인하세요.", this);
                return;
            }
            NetworkObject spawned = runner.Spawn(puzzle17Prefab);
            if (spawned == null) return;
            puzzle = spawned.GetComponent<Puzzle17>();
            if (!HasPuzzle()) return;
        }

        if (puzzle.Failed)
        {
            Debug.LogWarning("시간 초과. 기존 Puzzle17이 초기화되어야 재시도할 수 있습니다.", this);
            return;
        }
        if (puzzle.Activated || puzzle.Solved) return;

        puzzle.OpenValve();
        SetLocked(true);
        rotation = StartCoroutine(RotateValve());
    }

    private void Update()
    {
        if (!HasPuzzle()) return;

        if (puzzle.Solved)
        {
            if (!locked) SetLocked(true);

            if (!waterStarted && waterObject != null)
            {
                waterStarted = true;
                StartCoroutine(MoveWater());

                PuzzleManager.Instance.ReportSolved(
                    "3D-17", PuzzleDimension.ThreeD
                );
            }
        }
        else if (wasActivated && !puzzle.Activated)
        {
            if (rotation != null) StopCoroutine(rotation);

            SetLocked(false);
        }

        wasActivated = puzzle.Activated;
    }

    private IEnumerator RotateValve()
    {
        Quaternion startRotation = transform.localRotation;
        for (float t = 0f; t < rotationDuration; t += Time.deltaTime)
        {
            float angle = rotationAngle * Mathf.SmoothStep(0f, 1f, t / rotationDuration);
            transform.localRotation = startRotation * Quaternion.Euler(0f, angle, 0f);
            yield return null;
        }
        transform.localRotation = startRotation * Quaternion.Euler(0f, rotationAngle, 0f);
    }

    private IEnumerator MoveWater()
    {
        Vector3 start = waterObject.position;
        Vector3 end = new Vector3(start.x, targetWaterY, start.z);
        for (float t = 0f; t < waterMoveDuration; t += Time.deltaTime)
        {
            if (waterObject == null) yield break;
            waterObject.position = Vector3.Lerp(start, end,
                Mathf.SmoothStep(0f, 1f, t / waterMoveDuration));
            yield return null;
        }
        if (waterObject != null) waterObject.position = end;
        
    }
}


