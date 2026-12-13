namespace Moba
{
    // Passives of the heroes added in content round 2 (game#104). Each is a component with its own default numbers;
    // talents change them through hooks (HeroAscension.Hook). HeroDefinition.ApplyTo adds the component.
    public enum HeroPassiveKind
    {
        None,
        IronWill,     // Dagna
        LiveWire,     // Halvard
        WildShape,    // Fen
        ColdSteel,    // Eira
        StillMind,    // Wren
        Burnout,      // Varga
        SteadyAim,    // Sable
        ColdFront,    // Mirela
        SnareMastery, // Ottar
        Renewal,      // Calla
    }
}
