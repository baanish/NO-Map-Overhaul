using NoMapOverhaul.MapTools.Track;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class OwnAircraftEmergencyTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("an engine whose event can't remove a handler fails one read, and the next aircraft's emergency still reads", BrokenUnhook),
        ("a propeller isn't an engine: a CI-22's one turbine failing is mayday, a VL-49's is pan pan until all four have", Propellers),
    };

    private class Engine : IEngine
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

        public void Disable() => _disable?.Invoke();
    }

    private sealed class Propeller : Engine, IPowerOutput
    {
        public void SendPower(float power)
        {
        }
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

    private static void Propellers()
    {
        var turbine = new Engine();
        var cricket = new Aircraft { engineStates = { new Propeller(), turbine } };
        var emergency = new OwnAircraftEmergency();
        Expect(emergency.Read(cricket) == Emergency.None, "a running CI-22 has no emergency");
        turbine.Damage();
        Expect(emergency.Read(cricket) == Emergency.PanPan, "its turbine damaged and running is pan pan");
        turbine.Disable();
        Expect(emergency.Read(cricket) == Emergency.Mayday, "its only turbine failed is mayday with the propeller still on");

        var turbines = new[] { new Engine(), new Engine(), new Engine(), new Engine() };
        var tarantula = new Aircraft();
        foreach (var engine in turbines)
        {
            tarantula.engineStates.Add(new Propeller());
            tarantula.engineStates.Add(engine);
        }

        Expect(emergency.Read(tarantula) == Emergency.None, "a running VL-49 has no emergency");
        for (var failed = 1; failed <= turbines.Length; failed++)
        {
            turbines[failed - 1].Disable();
            var expected = failed < turbines.Length ? Emergency.PanPan : Emergency.Mayday;
            Expect(emergency.Read(tarantula) == expected, $"{failed} of 4 turbines failed is {expected}");
        }
    }
}
