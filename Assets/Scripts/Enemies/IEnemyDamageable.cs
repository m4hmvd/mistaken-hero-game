namespace EinabMan.Enemies
{
    // A shared "contract" for anything the player can punch. Punches only need to know these two things.
    public interface IEnemyDamageable
    {
        // True once the enemy is beaten.
        bool IsDefeated { get; }
        // Tries to hurt the enemy. Returns true if the hit actually counted.
        bool TryTakeDamage(int damage, float? stunDuration = null, bool isSuperPunch = false);
    }
}
