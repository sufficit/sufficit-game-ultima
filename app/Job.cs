using System.Text.Json.Nodes;

namespace Ultima.Server;

sealed class Job
{
    public string Id = "", Type = "dig", Cell = "", Owner = "", OwnerName = "";
    public long Cx, Cz;
    public double StartedAt, DoneAt;
}
