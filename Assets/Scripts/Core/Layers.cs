using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Physics layer names used by the game. The layers themselves are created by
    /// Tools > Cake Dog > Build All (see LayerSetup). Lookups go through the name,
    /// so the layer slot numbers do not matter.
    /// </summary>
    public static class Layers
    {
        public const string PlayerName = "Player";
        public const string EnemyName = "Enemy";
        public const string GroundName = "Ground";
        public const string OneWayName = "OneWay";
        public const string HazardName = "Hazard";
        public const string ClimbableName = "Climbable";
        public const string PlayerAttackName = "PlayerAttack";
        public const string EnemyAttackName = "EnemyAttack";
        public const string PickupName = "Pickup";

        /// <summary>Every layer the setup tool must create, in a stable order.</summary>
        public static readonly string[] AllNames =
        {
            PlayerName, EnemyName, GroundName, OneWayName, HazardName,
            ClimbableName, PlayerAttackName, EnemyAttackName, PickupName
        };

        public static int Player => LayerMask.NameToLayer(PlayerName);
        public static int Enemy => LayerMask.NameToLayer(EnemyName);
        public static int Ground => LayerMask.NameToLayer(GroundName);
        public static int OneWay => LayerMask.NameToLayer(OneWayName);
        public static int Hazard => LayerMask.NameToLayer(HazardName);
        public static int Climbable => LayerMask.NameToLayer(ClimbableName);
        public static int PlayerAttack => LayerMask.NameToLayer(PlayerAttackName);
        public static int EnemyAttack => LayerMask.NameToLayer(EnemyAttackName);
        public static int Pickup => LayerMask.NameToLayer(PickupName);

        /// <summary>Mask of everything Brownie can stand on.</summary>
        public static int WalkableMask => LayerMask.GetMask(GroundName, OneWayName);
    }
}
