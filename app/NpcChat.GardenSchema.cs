using System.Text.Json.Nodes;

namespace Ultima.Server;

sealed partial class NpcChat
{
    // One model is created (name and parts) or reshaped (asset with parts, or with dimension, operation and value).
    private static JsonNode GardenModelSchema() => JsonNode.Parse("""
        {
          "type": "object",
          "description": "Only to create a new 3D model or change the shape of an editable one. Leave actions empty when used.",
          "properties": {
            "name": { "type": "string", "description": "Short Portuguese name. Only when creating." },
            "asset": { "type": "string", "description": "Editable model ID. Only when reshaping." },
            "dimension": { "type": "string", "enum": ["height","width","depth"] },
            "operation": { "type": "string", "enum": ["add","set"] },
            "value": { "type": "number", "description": "Metres." },
            "parts": {
              "type": "array", "minItems": 1, "maxItems": 16,
              "items": {
                "type": "object",
                "properties": {
                  "shape": { "type": "string", "enum": ["box","cylinder","cone","sphere","ring","barrel"] },
                  "width": { "type": "number", "description": "Metres." },
                  "height": { "type": "number", "description": "Metres." },
                  "depth": { "type": "number", "description": "Metres." },
                  "x": { "type": "number", "description": "Centre offset in metres." },
                  "y": { "type": "number", "description": "Height of the base of this part above ground, in metres." },
                  "z": { "type": "number", "description": "Centre offset in metres." },
                  "color": { "type": "string", "description": "#RRGGBB" },
                  "material": { "type": "string", "enum": ["wood","metal","stone","plastic"] }
                },
                "required": ["shape","width","height","depth","color"],
                "additionalProperties": false
              }
            }
          },
          "additionalProperties": false
        }
        """)!;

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
