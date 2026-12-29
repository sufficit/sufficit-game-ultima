using Microsoft.Playwright;
using static BrowserTest;

internal static partial class PlayerOutfitPosture
{
    private static async Task CheckShirtSeamsAsync(IPage page)
    {
        const string Topology = """
            indices => {
                const edges = new Map();
                for (let i = 0; i < indices.length; i += 3) {
                    const triangle = [indices[i], indices[i + 1], indices[i + 2]];
                    for (let side = 0; side < 3; side++) {
                        const pair = [triangle[side], triangle[(side + 1) % 3]];
                        const key = pair.sort((a, b) => a - b).join(':');
                        edges.set(key, (edges.get(key) ?? 0) + 1);
                    }
                }
                const surface = new Map();
                const boundary = new Map();
                const connect = (graph, start, end) => {
                    if (!graph.has(start)) graph.set(start, []);
                    graph.get(start).push(end);
                };
                let nonManifold = 0;
                for (const [key, count] of edges) {
                    const [a, b] = key.split(':').map(Number);
                    connect(surface, a, b);
                    connect(surface, b, a);
                    if (count === 1) {
                        connect(boundary, a, b);
                        connect(boundary, b, a);
                    }
                    if (count > 2 || a === b) nonManifold++;
                }
                const components = graph => {
                    const visited = new Set();
                    let count = 0;
                    for (const first of graph.keys()) {
                        if (visited.has(first)) continue;
                        count++;
                        const pending = [first];
                        while (pending.length) {
                            const vertex = pending.pop();
                            if (visited.has(vertex)) continue;
                            visited.add(vertex);
                            pending.push(...graph.get(vertex));
                        }
                    }
                    return count;
                };
                return {
                    panels: components(surface),
                    openings: components(boundary),
                    branching: [...boundary.values()].filter(neighbors => neighbors.length !== 2).length,
                    nonManifold
                };
            }
            """;
        var topology = GraphicsRenderer
            ? await ReadAsync<Dictionary<string, int>>(page, $"async () => ({Topology})(await game.probe('outfitIndices', 'outfit-shirt'))")
            : await RenderAsync<Dictionary<string, int>>(page, $"() => ({Topology})(" +
                "BABYLON.EngineStore.LastCreatedScene.meshes.find(mesh => mesh.material?.name === 'outfit-shirt').getIndices())");
        Check(topology["panels"] == 1 && topology["openings"] == 4 &&
            topology["branching"] == 0 && topology["nonManifold"] == 0,
            "The shirt has welded seams and four closed edges for the neck, hem and cuffs.", topology);
    }
}
