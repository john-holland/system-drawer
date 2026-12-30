using System.Collections.Generic;
using NUnit.Framework;
using Planetary.TimeTravel;

namespace Planetary.Tests
{
    public sealed class TemporalLibraryTests
    {
        sealed class Mark
        {
            public float time;
            public string name;
        }

        [Test]
        public void Nearest_PicksTheLaterOfTwoEarlierFrames()
        {
            var frames = new List<Mark>
            {
                new Mark { time = 5f, name = "early" },
                new Mark { time = 20f, name = "late" },
                new Mark { time = 9f, name = "mid" }
            };
            Mark found = ChronicleIndex.NearestAtOrBefore(frames, 12f, frame => frame.time, Comparer<float>.Default, null);
            Assert.AreEqual("mid", found.name);
        }

        [Test]
        public void Journal_UndoRestoresPush_AndRedoReturns()
        {
            var journal = new UndoRedoJournal<string>();
            journal.Push("first");
            journal.Push("second");
            Assert.IsTrue(journal.TryUndo("current", out string restored));
            Assert.AreEqual("second", restored);
            Assert.IsTrue(journal.TryRedo("second", out string redone));
            Assert.AreEqual("current", redone);
        }

        [Test]
        public void ForwardFold_AppliesTwoAndSkipsOneAfterTarget()
        {
            var events = new List<Mark>
            {
                new Mark { time = 30f, name = "after" },
                new Mark { time = 4f, name = "first" },
                new Mark { time = 10f, name = "second" }
            };
            var applied = new List<string>();
            int count = TemporalFold.ApplyInOrder(
                events,
                12f,
                evt => evt.time,
                evt =>
                {
                    applied.Add(evt.name);
                    return true;
                },
                Comparer<float>.Default);
            Assert.AreEqual(2, count);
            Assert.AreEqual("first", applied[0]);
            Assert.AreEqual("second", applied[1]);
        }

        [Test]
        public void InverseFold_StopsOnTheFirstEventAtTheTarget()
        {
            var events = new List<Mark>
            {
                new Mark { time = 1f, name = "keep" },
                new Mark { time = 8f, name = "undo-a" },
                new Mark { time = 14f, name = "undo-b" }
            };
            var undone = new List<string>();
            int count = TemporalFold.InverseWhile(
                events,
                8f,
                evt => evt.time,
                evt => undone.Add(evt.name),
                Comparer<float>.Default);
            Assert.AreEqual(1, count);
            Assert.AreEqual("undo-b", undone[0]);
        }
    }
}
