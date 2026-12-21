using NoMapOverhaul.MapTools.Track;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class OwnAircraftEmergencyTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("an engine whose event can't remove a handler fails one read, and the next aircraft's emergency still reads", BrokenUnhook),
    };

    private sealed class Engine : IEngine
    {
        private Action? _damage;
        private Action? _disable;
        public bool BreaksRemove;

        public int Handlers => (_damage?.GetInvocationList().Length ?? 0) + (_disable?.GetInvocationList().Length ?? 0);

        public event Action OnEngineDamage
        {
            add => _damage += value;
            remove
            {
                if (BreaksRemove)
                {
                    throw new InvalidOperationException("Operation is not valid due to the current state of the object.");
                }

                _damage -= value;
            }
        }

        public event Action OnEngineDisable
        {
            add => _disable += value;
            remove => _disable -= value;
        }

        public void Damage() => _damage?.Invoke();
    }

    private static void BrokenUnhook()
    {
        var broken = new Engine();
        var healthy = new Engine();
        var first = new Aircraft { engineStates = { broken, healthy } };
        var emergency = new OwnAircraftEmergency();
        Expect(emergency.Read(first) == Emergency.None, "the first aircraft reads with both engines watched");

        broken.BreaksRemove = true;
        var next = new Engine();
        var second = new Aircraft { engineStates = { next } };
        var threw = false;
        try
        {
            emergency.Read(second);
        }
        catch (InvalidOperationException)
        {
            threw = true;
        }

        Expect(threw, "the broken unhook is reported");
        Expect(healthy.Handlers == 0 && broken.Handlers == 1, "every other handler is unhooked");

        broken.Damage();
        Expect(emergency.Read(second) == Emergency.None, "the old engine's handler left behind doesn't count on the new aircraft");

        next.Damage();
        Expect(emergency.Read(second) == Emergency.PanPan, "the next read watches the new aircraft's engine");
        Expect(emergency.Read(second) == Emergency.PanPan, "and stays read without failing again");
        emergency.Reset();
        Expect(next.Handlers == 0, "reset unhooks the new aircraft");
    }
}
