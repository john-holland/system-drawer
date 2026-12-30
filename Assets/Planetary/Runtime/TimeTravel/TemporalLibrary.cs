using System;
using System.Collections.Generic;

namespace Planetary.TimeTravel
{
    /// <summary>
    /// Predecessor search on a time-ordered chronicle. The frame type stays with the caller.
    /// </summary>
    public static class ChronicleIndex
    {
        public static TFrame NearestAtOrBefore<TFrame, TTime>(
            IReadOnlyList<TFrame> frames,
            TTime target,
            Func<TFrame, TTime> timeOf,
            IComparer<TTime> order,
            TFrame fallback)
            where TFrame : class
        {
            if (frames == null || timeOf == null)
                return fallback;
            order ??= Comparer<TTime>.Default;
            TFrame best = null;
            TTime bestTime = default;
            bool found = false;
            for (int i = 0; i < frames.Count; i++)
            {
                TFrame frame = frames[i];
                if (frame == null)
                    continue;
                TTime time = timeOf(frame);
                if (order.Compare(time, target) > 0)
                    continue;
                if (!found || order.Compare(time, bestTime) >= 0)
                {
                    found = true;
                    best = frame;
                    bestTime = time;
                }
            }
            return found ? best : fallback;
        }
    }

    /// <summary>Two stacks. Push clears the redo stack. Undo and redo exchange the current frame.</summary>
    public sealed class UndoRedoJournal<TFrame>
    {
        readonly Stack<TFrame> _undo = new Stack<TFrame>();
        readonly Stack<TFrame> _redo = new Stack<TFrame>();

        public int UndoCount => _undo.Count;
        public int RedoCount => _redo.Count;

        public void Push(TFrame frame)
        {
            _undo.Push(frame);
            _redo.Clear();
        }

        public bool TryUndo(TFrame current, out TFrame restored)
        {
            if (_undo.Count == 0)
            {
                restored = default;
                return false;
            }
            restored = _undo.Pop();
            _redo.Push(current);
            return true;
        }

        public bool TryRedo(TFrame current, out TFrame restored)
        {
            if (_redo.Count == 0)
            {
                restored = default;
                return false;
            }
            restored = _redo.Pop();
            _undo.Push(current);
            return true;
        }
    }

    /// <summary>Forward replay and inverse walk over events ordered by time.</summary>
    public static class TemporalFold
    {
        public static int ApplyInOrder<TEvent, TTime>(
            IList<TEvent> events,
            TTime target,
            Func<TEvent, TTime> timeOf,
            Func<TEvent, bool> apply,
            IComparer<TTime> order)
        {
            if (events == null || timeOf == null || apply == null)
                return 0;
            order ??= Comparer<TTime>.Default;
            var index = new int[events.Count];
            int n = 0;
            for (int i = 0; i < events.Count; i++)
            {
                if (order.Compare(timeOf(events[i]), target) <= 0)
                    index[n++] = i;
            }
            Array.Sort(index, 0, n, Comparer<int>.Create((a, b) => order.Compare(timeOf(events[a]), timeOf(events[b]))));
            int applied = 0;
            for (int i = 0; i < n; i++)
            {
                if (apply(events[index[i]]))
                    applied++;
            }
            return applied;
        }

        public static int InverseWhile<TEvent, TTime>(
            IList<TEvent> events,
            TTime target,
            Func<TEvent, TTime> timeOf,
            Action<TEvent> inverse,
            IComparer<TTime> order)
        {
            if (events == null || timeOf == null || inverse == null)
                return 0;
            order ??= Comparer<TTime>.Default;
            int undone = 0;
            for (int i = events.Count - 1; i >= 0; i--)
            {
                TEvent evt = events[i];
                if (order.Compare(timeOf(evt), target) <= 0)
                    break;
                inverse(evt);
                undone++;
            }
            return undone;
        }
    }
}
