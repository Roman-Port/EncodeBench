using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;

namespace EncodeBench.Util
{
    class WorkerThreadQueue<T>
    {
        public delegate void ProcessItem(T item, int threadIndex);

        public WorkerThreadQueue(int threadCount)
        {
            threads = new Thread[threadCount];
        }

        private readonly Thread[] threads;
        private readonly Queue<T> queue = new Queue<T>();
        private readonly Stopwatch stopwatch = new Stopwatch();
        private int totalCount = 0;
        private volatile int processedCount = 0;

        public ProcessItem ProcessItemCallback { get; set; }

        public int RemainingItems => totalCount - processedCount;
        public int ProcessedItems => processedCount;

        public TimeSpan Eta => Utils.CalculateEta(ProcessedItems, totalCount, stopwatch.Elapsed);

        public bool Done => processedCount == totalCount;

        public void Add(T item)
        {
            lock (queue)
            {
                queue.Enqueue(item);
                totalCount++;
            }
        }

        public void AddRange(IEnumerable<T> items)
        {
            lock (queue)
            {
                foreach (var i in items)
                {
                    queue.Enqueue(i);
                    totalCount++;
                } 
            }
        }

        public void Start()
        {
            stopwatch.Start();
            for (int i = 0; i < threads.Length; i++)
            {
                threads[i] = new Thread(WorkerThread);
                threads[i].Start(i);
            }
        }

        public void Join()
        {
            foreach (var t in threads)
                t.Join();
        }

        private bool TryDequeueThreadSafe(out T item)
        {
            bool result;
            lock (queue)
                result = queue.TryDequeue(out item);
            return result;
        }

        private void WorkerThread(object state)
        {
            int threadIndex = (int)state;
            while (TryDequeueThreadSafe(out T item))
            {
                ProcessItemCallback(item, threadIndex);
                processedCount++;
            }
        }
    }
}
