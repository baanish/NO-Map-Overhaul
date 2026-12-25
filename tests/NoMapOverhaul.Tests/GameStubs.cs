// The few game members OwnAircraftEmergency reads, so its engine watch runs without the game. Each matches the game's own name and shape.

public interface IEngine
{
    event Action OnEngineDisable;

    event Action OnEngineDamage;
}

public interface IPowerOutput
{
    void SendPower(float power);
}

public sealed class PartDamageTracker
{
    public float DetachedRatio;

    public float GetDetachedRatio() => DetachedRatio;
}

public sealed class Aircraft
{
    public List<IEngine> engineStates = new();
    public PartDamageTracker? partDamageTracker;
    public bool disabled;
    public float radarAlt = 1000f;
    public float FuelLevel = 1f;

    public List<object> GetFuelTanks() => new() { new object() };

    public float GetFuelLevel() => FuelLevel;
}
