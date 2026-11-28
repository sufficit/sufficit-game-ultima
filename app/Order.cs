using System.Text.Json.Nodes;

namespace Ultima.Server;

sealed class Order
{
    public string Id = "", Type = "dig", Cell = "";
    public long Cx, Cz;
    public double QueuedAt;
    public bool Walking;
}
