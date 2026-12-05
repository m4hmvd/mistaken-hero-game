namespace EinabMan.Enemies
{
    public interface IEnemyDamageable
    {
        bool IsDefeated { get; }
        bool TryTakeDamage(int damage, float? stunDuration = null, bool isSuperPunch = false);
    }
}
