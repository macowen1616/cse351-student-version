
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

 namespace assignment11;

public class Assignment11
{
    private const long START_NUMBER = 10_000_000_000;
    private const int RANGE_COUNT = 1_000_000;
    private const int WORKER_COUNT = 10;

    private static bool IsPrime(long n)
    {
        if (n <= 3) return n > 1;
        if (n % 2 == 0 || n % 3 == 0) return false;

        for (long i = 5; i * i <= n; i = i + 6)
        {
            if (n % i == 0 || n % (i + 2) == 0)
                return false;
        }
        return true;
    }

    public static void Main(string[] args)
    {
        int numbersProcessed = 0;
        int primeCount = 0;

        // Allow a different number of workers through command-line arguments.
        int workerCount = WORKER_COUNT;

        if (args.Length > 0 &&
            int.TryParse(args[0], out int requestedWorkers) &&
            requestedWorkers > 0)
        {
            workerCount = requestedWorkers;
        }

        // Shared queue and locks.
        Queue<long> numberQueue = new Queue<long>();
        object queueLock = new object();
        object outputLock = new object();

        bool addingComplete = false;

        Console.WriteLine("Prime numbers found:");

        var stopwatch = Stopwatch.StartNew();

        // Worker method.
        void Worker()
        {
            while (true)
            {
                long number;

                lock (queueLock)
                {
                    // Wait if the queue is empty but numbers are still being added.
                    while (numberQueue.Count == 0 && !addingComplete)
                    {
                        Monitor.Wait(queueLock);
                    }

                    // Exit when all numbers have been added and processed.
                    if (numberQueue.Count == 0 && addingComplete)
                    {
                        return;
                    }

                    number = numberQueue.Dequeue();
                }

                // Check whether the number is prime.
                if (IsPrime(number))
                {
                    Interlocked.Increment(ref primeCount);

                    // Prevent workers from mixing their output.
                    lock (outputLock)
                    {
                        Console.Write($"{number}, ");
                    }
                }
            }
        }

        // Create and start worker threads.
        Thread[] workers = new Thread[workerCount];

        for (int i = 0; i < workerCount; i++)
        {
            workers[i] = new Thread(Worker);
            workers[i].Start();
        }

        // Main thread adds numbers to the shared queue.
        for (long i = START_NUMBER; i < START_NUMBER + RANGE_COUNT; i++)
        {
            lock (queueLock)
            {
                numberQueue.Enqueue(i);
                numbersProcessed++;

                Monitor.Pulse(queueLock);
            }
        }

        // Tell workers that no more numbers will be added.
        lock (queueLock)
        {
            addingComplete = true;
            Monitor.PulseAll(queueLock);
        }

        // Wait for all workers to finish.
        foreach (Thread worker in workers)
        {
            worker.Join();
        }

        stopwatch.Stop();

        Console.WriteLine();
        Console.WriteLine();

        Console.WriteLine($"Numbers processed = {numbersProcessed}");
        Console.WriteLine($"Primes found      = {primeCount}");
        Console.WriteLine($"Total time        = {stopwatch.Elapsed}");
    }
}
