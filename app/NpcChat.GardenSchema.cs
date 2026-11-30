using System.Text.Json.Nodes;

namespace Ultima.Server;

sealed partial class NpcChat
{
    // Placement parameters are model-specific. The game catalog supplies their
    // names and units, and the garden validator checks all proposed values.
    private static JsonNode GardenActionListSchema() => JsonNode.Parse("""
        {
          "type": "array",
          "items": {
            "type": "object",
            "properties": {
              "action": { "type": "string", "description": "Use turn_on or turn_off to switch a lantern. Reserve remove for explicit physical removal.", "enum": ["place","customize","remove","turn_on","turn_off","paint","sculpt","path"] },
              "asset": { "type": "string", "description": "Catalog asset ID for place." },
              "uid": { "type": "string", "description": "Scene object ID for customize, remove, turn_on or turn_off." },
              "parameters": { "type": "object", "description": "Only the requested model properties from the catalog." },
              "x": { "type": "number", "description": "Absolute world X, in metres." },
              "z": { "type": "number", "description": "Absolute world Z, in metres." },
              "scale": { "type": "number", "description": "Optional placement scale multiplier." },
              "rot": { "type": "number", "description": "Optional placement yaw, in radians." },
              "mat": { "type": "string", "description": "Ground material ID for paint or path." },
              "r": { "type": "number", "description": "Radius in metres for a ground edit." },
              "dh": { "type": "number", "description": "Signed elevation change in metres for sculpt." },
              "points": {
                "type": "array",
                "description": "Ordered world coordinates for a path.",
                "items": {
                  "type": "object",
                  "properties": { "x": { "type": "number" }, "z": { "type": "number" } },
                  "required": ["x","z"],
                  "additionalProperties": false
                }
              }
            },
            "required": ["action"],
            "additionalProperties": false
          }
        }
        """)!;
}
