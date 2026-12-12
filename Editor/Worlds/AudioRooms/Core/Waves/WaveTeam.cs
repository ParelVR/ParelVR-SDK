using System;
using System.Threading;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Background threads that each run one piece of the work per call, in lockstep with the caller, which runs piece 0.
    /// Threads wait by spinning (yielding the core when others want it), as a time step is far shorter than a thread
    /// wake-up. Unlike Parallel.For, a call allocates nothing. Dispose stops the threads.
    /// </summary>
    internal sealed class WaveTeam : IDisposable
    {
        readonly Action<int> work;
        readonly Thread[] threads;
        int generation, pending;
        volatile bool stopping;
        Exception failure;

        internal WaveTeam(int size, Action<int> work)
        {
            this.work = work;
            threads = new Thread[size - 1];
            for (int k = 0; k < threads.Length; k++)
            {
                threads[k] = new Thread(Serve) { IsBackground = true, Name = "Wave pass " + (k + 1) };
                threads[k].Start(k + 1);
            }
        }

        internal int Size => threads.Length + 1;

        /// <summary>Runs pieces 0..Size-1 once and returns when all are done.</summary>
        internal void Run()
        {
            Volatile.Write(ref pending, threads.Length);
            Interlocked.Increment(ref generation);
            Work(0);
            var spin = new SpinWait();
            while (Volatile.Read(ref pending) > 0) Pause(ref spin);
            if (failure != null) throw new InvalidOperationException("A wave pass thread failed.", failure);
        }

        public void Dispose()
        {
            if (stopping) return;
            stopping = true;
            Interlocked.Increment(ref generation);
            foreach (var thread in threads) thread.Join();
        }

        void Serve(object piece)
        {
            int index = (int)piece, seen = 0;
            while (true)
            {
                var spin = new SpinWait();
                while (Volatile.Read(ref generation) == seen) Pause(ref spin);
                seen = Volatile.Read(ref generation);
                if (stopping) return;
                Work(index);
                Interlocked.Decrement(ref pending);
            }
        }

        void Work(int piece)
        {
            try { work(piece); }
            catch (Exception e) { Interlocked.CompareExchange(ref failure, e, null); }
        }

        /// <summary>Spins, and past a short while yields the core to any thread that wants it, without ever sleeping.</summary>
        static void Pause(ref SpinWait spin)
        {
            if (spin.NextSpinWillYield) Thread.Yield();
            else spin.SpinOnce();
        }
    }
}
