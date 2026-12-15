namespace CakeDog
{
    /// <summary>
    /// The one sorting-order table for the whole game (spec §2a). Everything is on the Default
    /// sorting layer; tilemaps are at 0.
    /// </summary>
    public static class SortOrder
    {
        // Background layers use -100 ... -60 (set per layer on the background prefabs).
        public const int BackDeco = -10;
        public const int Door = -8;
        public const int CampfireGlow = -6;
        public const int Props = -5;          // campfire, sign, merchant cart, Uncle Scoop
        public const int OneWay = -1;         // wafer platforms, just behind ladders and ropes
        public const int Tilemap = 0;
        public const int Hazard = 1;          // spikes and the chocolate river, in front of the ground's lip
        public const int Gate = 1;
        public const int PickupGlow = 1;
        public const int Pickup = 2;
        public const int Characters = 3;      // Creampup and enemies
        public const int Projectiles = 4;     // bark wave, coffee bean
        public const int ForegroundGrass = 5; // covers Creampup's feet
        public const int Fx = 8;              // sparkles, puffs, flying crumbs
        public const int Prompts = 20;        // world-space "E" and "!"
    }
}
