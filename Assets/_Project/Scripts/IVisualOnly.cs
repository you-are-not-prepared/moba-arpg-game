namespace Moba
{
    // Marks a component that only shows something (no game state), so it keeps running on game-server clients, where
    // NetworkUnit turns off everything that simulates the match.
    public interface IVisualOnly
    {
    }
}
