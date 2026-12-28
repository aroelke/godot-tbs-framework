using Godot;
using TbsFramework.Scenes.Data;

namespace TbsFramework.Demo;

[GlobalClass, Tool]
public partial class DemoTransientStatus : TransientUnitStatus
{
    public static DemoTransientStatus GetStatus(UnitData unit) => (DemoTransientStatus)unit.TransientStatus;

    private double _health = 0;

    [Export] public double Health
    {
        get => _health;
        set
        {
            if (_health != value)
            {
                _health = value;
                EmitChanged();
            }
        }
    }

    public override int MoveDistance => 0;
    public override bool IsHealthy() => Health > 0;
    public override int GetTerrainCostModifier(Terrain terrain) => 0;
    public override void Initialize(UnitStatus values) => Health = ((DemoPersistentStatus)values).Health;
    public override TransientUnitStatus Clone() => new DemoTransientStatus() { Health = _health };
}