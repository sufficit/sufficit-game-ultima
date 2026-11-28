using System.Text.Json.Nodes;

namespace Ultima.Server;

sealed class Character
{
    public string Id = "", Name = "", Token = "";
    public string ProfileKey = "", PlayerUuid = "";
    public readonly string EditOwner = J.Hex(16);
    public double X, Z = 8, Yaw, Last, Since;
    public double? LastPose;
    public Move? Move;
    public List<double> Cmds = [];
    public List<Order> Orders = [];
}
