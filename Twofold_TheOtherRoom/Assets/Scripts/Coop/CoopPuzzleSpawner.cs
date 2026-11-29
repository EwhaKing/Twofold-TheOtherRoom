using System;
using Fusion;
using UnityEngine;

/// <summary>
/// 연동 퍼즐 스폰 담당. 게임 씬마다 하나, 그 씬이 스폰하는 퍼즐 프리팹 목록.
/// 러너 준비 후 항목마다 1회. 단독 씬은 DebugSoloSession 담당.
/// </summary>
public class CoopPuzzleSpawner : MonoBehaviour
{
    [Tooltip("이 씬이 스폰 담당인 연동 퍼즐 프리팹. 한 퍼즐은 한쪽 씬에만")]
    [SerializeField] private NetworkObject[] prefabs;

    private Type[] types;
    private bool[] done;
    private int remaining;
    private bool warnedNoRunner;

    private void Awake()
    {
        int count = prefabs?.Length ?? 0;
        types = new Type[count];
        done = new bool[count];
        remaining = count;

        for (int i = 0; i < count; i++)
        {
            types[i] = PuzzleTypeOf(prefabs[i]);
            if (types[i] != null) continue;

            Debug.LogError($"[{nameof(CoopPuzzleSpawner)}] {i}번 항목: 비었거나 {nameof(CoopPuzzle)} 없는 프리팹", this);
            MarkDone(i);
        }
    }

    private void Update()
    {
        if (remaining == 0)
        {
            enabled = false;
            return;
        }

        if (RoomService.Instance == null) return;

        NetworkRunner runner = RoomService.Instance.Runner;
        if (runner == null || !runner.IsRunning)
        {
            if (!warnedNoRunner)
            {
                warnedNoRunner = true;
                Debug.LogWarning($"[{nameof(CoopPuzzleSpawner)}] 러너가 아직 준비되지 않음. 접속 후 재시도", this);
            }
            return;
        }

        for (int i = 0; i < done.Length; i++)
        {
            if (done[i]) continue;

            SpawnEntry(runner, i);
        }
    }

    private void SpawnEntry(NetworkRunner runner, int i)
    {
        MarkDone(i);

        if (CoopPuzzle.Find(types[i]) != null) return;

        try
        {
            NetworkSpawnStatus status = runner.TrySpawn(prefabs[i], out _);
            if (status != NetworkSpawnStatus.Spawned)
                Debug.LogError($"[{nameof(CoopPuzzleSpawner)}] {types[i].Name} 스폰 실패: {status}", this);
        }
        catch (Exception e)
        {
            Debug.LogError($"[{nameof(CoopPuzzleSpawner)}] {types[i].Name} 스폰 실패. Fusion 프리팹 등록 확인", this);
            Debug.LogException(e, this);
        }
    }

    private void MarkDone(int i)
    {
        if (done[i]) return;

        done[i] = true;
        remaining--;
    }

    private static Type PuzzleTypeOf(NetworkObject prefab)
    {
        if (prefab == null) return null;

        CoopPuzzle puzzle = prefab.GetComponent<CoopPuzzle>();
        return puzzle != null ? puzzle.GetType() : null;
    }

#if UNITY_EDITOR
    // 인스펙터 검사. 설정 오류 알림
    private void OnValidate()
    {
        if (prefabs == null) return;

        for (int i = 0; i < prefabs.Length; i++)
        {
            if (prefabs[i] == null) continue;

            Type type = PuzzleTypeOf(prefabs[i]);
            if (type == null)
            {
                Debug.LogError($"[{nameof(CoopPuzzleSpawner)}] {i}번 '{prefabs[i].name}': {nameof(CoopPuzzle)} 없음", this);
                continue;
            }

            for (int j = 0; j < i; j++)
            {
                if (PuzzleTypeOf(prefabs[j]) != type) continue;

                Debug.LogError($"[{nameof(CoopPuzzleSpawner)}] {j}번과 {i}번이 같은 {type.Name}", this);
            }
        }
    }
#endif
}
