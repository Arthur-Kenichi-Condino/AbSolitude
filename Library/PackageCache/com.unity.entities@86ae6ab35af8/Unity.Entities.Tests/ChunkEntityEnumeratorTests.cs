using NUnit.Framework;
using Unity.Burst.Intrinsics;

namespace Unity.Entities.Tests
{
    internal class ChunkEntityEnumeratorTests
    {
        [Test]
        [Description("IsSparse is true only when the available slots are not the contiguous run [0, count).")]
        public void IsSparse_ReturnsTrueOnlyWhenSlotsHaveGaps()
        {
            Assert.IsFalse(new ChunkEntityEnumerator(true, new v128(0, 0), 128).IsSparse());              // no slots
            Assert.IsFalse(new ChunkEntityEnumerator(true, new v128(1, 0), 128).IsSparse());              // {0}
            Assert.IsFalse(new ChunkEntityEnumerator(true, new v128(0b111, 0), 128).IsSparse());          // {0,1,2}
            Assert.IsFalse(new ChunkEntityEnumerator(true, new v128(~0ul, ~0ul), 128).IsSparse());        // all 128
            Assert.IsTrue(new ChunkEntityEnumerator(true, new v128(0, 1), 128).IsSparse());               // {64}
            Assert.IsTrue(new ChunkEntityEnumerator(true, new v128(0, 2), 128).IsSparse());               // {65}
            Assert.IsTrue(new ChunkEntityEnumerator(true, new v128(0, 1ul << 63), 128).IsSparse());       // {127}
            Assert.IsTrue(new ChunkEntityEnumerator(true, new v128(0b101, 0), 128).IsSparse());           // {0,2}
            Assert.IsTrue(new ChunkEntityEnumerator(true, new v128(1, 1), 128).IsSparse());               // {0,64}
            Assert.IsTrue(new ChunkEntityEnumerator(true, new v128(1ul << 63, 1), 128).IsSparse());       // {63,64}
        }

        [Test]
        [Description("NextEntityIndexBatch yields each contiguous run of available slots as (startIndex, count), then false.")]
        public void NextEntityIndexBatch_YieldsEachContiguousRun()
        {
            AssertRuns(new ChunkEntityEnumerator(true, new v128(0, 0), 128));                                  // no slots
            AssertRuns(new ChunkEntityEnumerator(true, new v128(0b111, 0), 128), (0, 3));                     // {0,1,2}
            AssertRuns(new ChunkEntityEnumerator(true, new v128(0b101010, 0), 128), (1, 1), (3, 1), (5, 1)); // {1,3,5}
            AssertRuns(new ChunkEntityEnumerator(true, new v128(~0ul, ~0ul), 128), (0, 128));                 // all 128
            AssertRuns(new ChunkEntityEnumerator(true, new v128(1, 1), 128), (0, 1), (64, 1));                // {0,64}
            AssertRuns(new ChunkEntityEnumerator(true, new v128(1ul << 63, 1), 128), (63, 2));               // {63,64} spans words
            AssertRuns(new ChunkEntityEnumerator(true, new v128(0xC000000000000000, 3), 128), (62, 4));      // {62,63,64,65}
            AssertRuns(new ChunkEntityEnumerator(true, new v128(0, 1ul << 63), 128), (127, 1));              // {127}
            AssertRuns(new ChunkEntityEnumerator(true, new v128(~0ul, ~0ul), 3), (0, 3));                     // mask full, only 3 slots
            AssertRuns(new ChunkEntityEnumerator(false, default, 5), (0, 5));                                 // useEnabledMask false = all 5
        }

        [Test]
        [Description("NextEntityIndex yields each available slot index one at a time, ascending, then false.")]
        public void NextEntityIndex_YieldsEachAvailableSlot()
        {
            AssertIndices(new ChunkEntityEnumerator(true, new v128(0, 0), 128));                              // no slots
            AssertIndices(new ChunkEntityEnumerator(true, new v128(0b111, 0), 128), 0, 1, 2);                // {0,1,2}
            AssertIndices(new ChunkEntityEnumerator(true, new v128(0b101010, 0), 128), 1, 3, 5);            // {1,3,5}
            AssertIndices(new ChunkEntityEnumerator(true, new v128(1, 1), 128), 0, 64);                      // {0,64}
            AssertIndices(new ChunkEntityEnumerator(true, new v128(1ul << 63, 1), 128), 63, 64);            // {63,64} spans words
            AssertIndices(new ChunkEntityEnumerator(true, new v128(0xC000000000000000, 3), 128), 62, 63, 64, 65); // {62,63,64,65}
            AssertIndices(new ChunkEntityEnumerator(true, new v128(0, 1ul << 63), 128), 127);               // {127}
            AssertIndices(new ChunkEntityEnumerator(false, default, 5), 0, 1, 2, 3, 4);                      // useEnabledMask false = all 5
        }

        // Drains the enumerator and asserts it produced exactly the expected runs, then reports no more.
        static void AssertRuns(ChunkEntityEnumerator e, params (int start, int count)[] expected)
        {
            foreach (var (start, count) in expected)
            {
                Assert.IsTrue(e.NextEntityIndexBatch(out var s, out var c));
                Assert.AreEqual((start, count), (s, c));
            }
            Assert.IsFalse(e.NextEntityIndexBatch(out var end, out var zero));
            Assert.AreEqual((-1, 0), (end, zero));
        }

        // Drains the enumerator and asserts it produced exactly the expected indices, then reports no more.
        static void AssertIndices(ChunkEntityEnumerator e, params int[] expected)
        {
            foreach (var i in expected)
            {
                Assert.IsTrue(e.NextEntityIndex(out var idx));
                Assert.AreEqual(i, idx);
            }
            Assert.IsFalse(e.NextEntityIndex(out var end));
            Assert.AreEqual(-1, end);
        }
    }
}
