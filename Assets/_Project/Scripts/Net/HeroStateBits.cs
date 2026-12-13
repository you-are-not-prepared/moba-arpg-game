namespace Moba.Net
{
    // Per-hero state the game server sends its clients in NetworkHero's hero bits (above the recast bits 0-3):
    // passives that change how a hero looks or what its HUD shows.
    public static class HeroStateBits
    {
        public const int FirstFree = 4;

        // Server: the bits to send.
        public static int Read(HeroController hero)
        {
            int bits = 0;
            foreach (IHeroState state in hero.GetComponents<IHeroState>()) bits |= state.ReadState() << FirstFree;
            return bits;
        }

        // Client: show them.
        public static void Write(HeroController hero, int bits)
        {
            foreach (IHeroState state in hero.GetComponents<IHeroState>()) state.WriteState((bits >> FirstFree) & 0xFFF);
        }
    }

    // A hero passive with state for clients (a form, burned out, drawing): up to 12 bits, one passive per hero.
    public interface IHeroState
    {
        int ReadState();
        void WriteState(int bits);
    }
}
