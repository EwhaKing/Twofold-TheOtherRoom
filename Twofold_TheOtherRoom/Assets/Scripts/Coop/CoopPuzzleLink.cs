using System;

/// <summary>연동 퍼즐 찾고, 캐시. 스폰 전엔 null, 디스폰되면 다시 찾음.</summary>
public sealed class CoopPuzzleLink<T> where T : CoopPuzzle
{
    readonly Action<T> _onBound;
    T _cached;

    /// onBound: 퍼즐을 처음 찾은 순간 한 번 실행할 함수. 재스폰되면 새 퍼즐로 다시 한 번 실행.
    public CoopPuzzleLink(Action<T> onBound = null)
    {
        _onBound = onBound;
    }

    /// 없으면 null
    public T Current
    {
        get
        {
            if (_cached != null) return _cached;

            _cached = CoopPuzzle.Find<T>();
            if (_cached != null) _onBound?.Invoke(_cached);

            return _cached;
        }
    }

    public bool TryGet(out T puzzle)
    {
        puzzle = Current;
        return puzzle != null;
    }
}
