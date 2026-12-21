using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

/// <summary>연동 퍼즐 공통 베이스. 스폰돼 있는 동안만 사는 방 공유 상태.</summary>
public abstract class CoopPuzzle : NetworkBehaviour
{
    public abstract string PuzzleId { get; }

    static readonly Dictionary<string, CoopPuzzle> _live = new();
    static readonly Dictionary<Type, CoopPuzzle> _byType = new();

    /// 어느 쪽에서 스폰했든 양쪽에서 뜸
    public static event Action<CoopPuzzle> OnRegistered;
    public static event Action<CoopPuzzle> OnUnregistered;

    public static T Find<T>(string id) where T : CoopPuzzle
        => _live.TryGetValue(id, out var p) ? p as T : null;

    /// 타입 기준 조회. 퍼즐 타입당 세션에 하나
    public static T Find<T>() where T : CoopPuzzle
        => Find(typeof(T)) as T;

    public static CoopPuzzle Find(Type type)
        => _byType.TryGetValue(type, out var p) && p != null ? p : null;

    public sealed override void Spawned()
    {
        Type type = GetType();
        CoopPuzzle existing = Find(type);
        if (existing != null && existing != this)
            Debug.LogWarning($"[{nameof(CoopPuzzle)}] {type.Name} 중복 스폰. 스포너가 양쪽 씬에 있는지 확인", this);

        _live[PuzzleId] = this;
        _byType[type] = this;
        OnSpawned();
        OnRegistered?.Invoke(this);
    }

    public sealed override void Despawned(NetworkRunner runner, bool hasState)
    {
        OnDespawned(runner, hasState);

        if (_live.TryGetValue(PuzzleId, out var p) && p == this) _live.Remove(PuzzleId);
        if (_byType.TryGetValue(GetType(), out var t) && t == this) _byType.Remove(GetType());
        OnUnregistered?.Invoke(this);
    }

    /// 자식 퍼즐용 Spawned. 명부 등록 직후
    protected virtual void OnSpawned() { }

    /// 자식 퍼즐용 Despawned. 명부 해제 직전
    protected virtual void OnDespawned(NetworkRunner runner, bool hasState) { }

    /// 그 tick 이후 흐른 시간. 양쪽이 같은 값을 봄
    protected float SecondsSince(int tick)
        => tick == 0 ? 0f : (Runner.Tick - tick) * Runner.DeltaTime;
}
