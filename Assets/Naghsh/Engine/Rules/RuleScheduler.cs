using System;
using System.Collections.Generic;
namespace Naghsh.Engine
{
    public interface IGameplayClock { double Now { get; } }
    public sealed class ManualGameplayClock : IGameplayClock
    {
        public double Now { get; private set; }
        public void Advance(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0 || double.IsInfinity(Now + seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
            Now += seconds;
        }
    }
    public sealed class RuleScheduler
    {
        private sealed class Timer { public string Id; public double Due; public long Order; }
        private readonly IGameplayClock clock;
        private readonly HashSet<string> declarations;
        private readonly Dictionary<string,Timer> timers = new Dictionary<string,Timer>(StringComparer.Ordinal);
        private double previousClock;
        private long nextOrder;
        private bool paused;
        public double Time { get; private set; }
        public int Count => timers.Count;
        public RuleScheduler(IGameplayClock clock, IEnumerable<string> timerIds)
        { this.clock = clock ?? throw new ArgumentNullException(nameof(clock)); declarations = new HashSet<string>(timerIds,StringComparer.Ordinal); previousClock = clock.Now; }
        public void SetPaused(bool value) { Synchronize(); paused = value; }
        private void Synchronize()
        {
            var now = clock.Now;
            if (double.IsNaN(now) || double.IsInfinity(now) || now < previousClock) throw new InvalidOperationException("Gameplay clock must be finite and monotonic.");
            if (!paused) Time += now - previousClock;
            previousClock = now;
        }
        public bool Start(string id, double duration)
        {
            if (!declarations.Contains(id) || double.IsNaN(duration) || double.IsInfinity(duration) || duration < 0 || double.IsInfinity(Time + duration)) return false;
            timers[id] = new Timer { Id = id, Due = Time + duration, Order = nextOrder++ }; return true;
        }
        public bool Cancel(string id) { if (!declarations.Contains(id)) return false; timers.Remove(id); return true; }
        public void Tick(Action<string> elapsed)
        {
            Synchronize(); if (paused || timers.Count == 0) return;
            // Only timers present before this tick may expire; zero-delay restarts wait for another pump.
            var boundary = nextOrder;
            while (true)
            {
                Timer next = null;
                foreach (var timer in timers.Values)
                    if (timer.Order < boundary && timer.Due <= Time && (next == null || timer.Due < next.Due || (timer.Due == next.Due && timer.Order < next.Order))) next = timer;
                if (next == null) return;
                timers.Remove(next.Id); elapsed(next.Id);
            }
        }
        public void Clear() => timers.Clear();
    }
}
