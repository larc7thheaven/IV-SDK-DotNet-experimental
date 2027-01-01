using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Manager.Extensions;
using Xunit;

namespace Manager.Tests
{
    public class ConcurrentQueueExtensionsTests
    {

        [Fact]
        public void DrainPending_NullQueue_ReturnsZero()
        {
            ConcurrentQueue<int> queue = null;
            Assert.Equal(0, queue.DrainPending(i => { }, null));
        }

        [Fact]
        public void DrainPending_RunsQueuedItemsInOrder()
        {
            ConcurrentQueue<int> queue = new ConcurrentQueue<int>(new[] { 1, 2, 3 });
            List<int> seen = new List<int>();

            Assert.Equal(3, queue.DrainPending(seen.Add, null));
            Assert.Equal(new[] { 1, 2, 3 }, seen);
            Assert.True(queue.IsEmpty);
        }

        [Fact]
        public void DrainPending_ItemsQueuedDuringTheRunAreLeftForTheNextCall()
        {
            ConcurrentQueue<int> queue = new ConcurrentQueue<int>(new[] { 1, 2 });

            // Re-queueing every item would loop forever if the drain did not stop at the initial count
            int taken = queue.DrainPending(i => queue.Enqueue(i + 10), null);

            Assert.Equal(2, taken);
            Assert.Equal(new[] { 11, 12 }, queue.ToArray());
        }

        [Fact]
        public void DrainPending_ExceptionGoesToOnErrorAndTheRestStillRun()
        {
            ConcurrentQueue<int> queue = new ConcurrentQueue<int>(new[] { 1, 2, 3 });
            List<int> seen = new List<int>();
            List<Exception> errors = new List<Exception>();

            int taken = queue.DrainPending(i =>
            {
                if (i == 2)
                    throw new InvalidOperationException("boom");
                seen.Add(i);
            }, errors.Add);

            Assert.Equal(3, taken);
            Assert.Equal(new[] { 1, 3 }, seen);
            Assert.Single(errors);
        }

        [Fact]
        public void DrainPending_ExceptionWithoutOnErrorIsSwallowed()
        {
            ConcurrentQueue<int> queue = new ConcurrentQueue<int>(new[] { 1 });
            Assert.Equal(1, queue.DrainPending(i => throw new InvalidOperationException(), null));
        }

        [Fact]
        public async Task DrainPending_WithConcurrentProducers_RunsEveryItemExactlyOnce()
        {
            const int producers = 4;
            const int perProducer = 5000;

            ConcurrentQueue<int> queue = new ConcurrentQueue<int>();
            int[] runCounts = new int[producers * perProducer];
            int finishedProducers = 0;

            Task[] tasks = new Task[producers];
            for (int p = 0; p < producers; p++)
            {
                int start = p * perProducer;
                tasks[p] = Task.Run(() =>
                {
                    for (int i = 0; i < perProducer; i++)
                        queue.Enqueue(start + i);
                    Interlocked.Increment(ref finishedProducers);
                });
            }

            // Consume like a thread loop does until every producer is done and the queue is empty
            while (Volatile.Read(ref finishedProducers) < producers || !queue.IsEmpty)
                queue.DrainPending(i => Interlocked.Increment(ref runCounts[i]), null);

            await Task.WhenAll(tasks);
            Assert.All(runCounts, count => Assert.Equal(1, count));
        }

    }
}
