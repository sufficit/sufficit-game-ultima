using System.Globalization;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // game.balance.state() with the shape the Babylon.js game gives.
    private string BalanceState()
    {
        static string N(double value) => double.IsFinite(value) ? value.ToString("R", CultureInfo.InvariantCulture) : "null";
        var balance = _playerSession.Balance;
        var mass = _playerSession.Body.Mass;
        var profile = balance.Mode switch
        {
            PlayerBalance.Profile.Drunk => "drunk",
            PlayerBalance.Profile.Focused => "focused",
            _ => "normal"
        };
        var state = balance.Status switch
        {
            PlayerBalance.State.Swaying => "swaying",
            PlayerBalance.State.Stumbling => "stumbling",
            PlayerBalance.State.Fallen => "fallen",
            _ => "stable"
        };
        return $"{{\"profile\":\"{profile}\",\"state\":\"{state}\",\"mass\":{N(mass)},\"gravity\":{N(PlayerSegmentMass.Gravity)}," +
            $"\"weight\":{N(mass * PlayerSegmentMass.Gravity)},\"airborne\":{(_playerSession.Posture.Airborne ? "true" : "false")}," +
            $"\"center\":{{\"x\":{N(balance.Center.X)},\"y\":{N(balance.Center.Y)},\"z\":{N(balance.Center.Z)}}}," +
            $"\"capture\":{{\"x\":{N(balance.Capture.X)},\"z\":{N(balance.Capture.Y)}}},\"margin\":{N(balance.Margin)}}}";
    }
}
