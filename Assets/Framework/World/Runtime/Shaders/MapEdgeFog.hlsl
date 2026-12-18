#ifndef MAP_EDGE_FOG_INCLUDED
#define MAP_EDGE_FOG_INCLUDED

// The fog that closes over a map's border, so the world fades into the fog colour instead of ending at an edge.
// Plain math with no pipeline includes, so CG and HLSL shaders share it. Set by DayNightLighting from the loaded
// TerrainGrid; _MapEdgeBand 0 means no map, and no edge fog.
float4 _MapEdgeRect;   // origin x, origin z, size along the grid's X, size along its Z
float4 _MapEdgeAxis;   // the grid's X and Z as unit world (x, z) directions, so a turned map works
float _MapEdgeBand;    // world units over which the fog thickens to full at the border

// 0 well inside the map, 1 at its border and beyond.
float MapEdgeFog(float3 positionWS)
{
    if (_MapEdgeBand <= 0.0) return 0.0;
    float2 d = positionWS.xz - _MapEdgeRect.xy;
    float2 local = float2(dot(d, _MapEdgeAxis.xy), dot(d, _MapEdgeAxis.zw));
    float2 toEdge = min(local, _MapEdgeRect.zw - local);
    return smoothstep(0.0, 1.0, saturate(1.0 - min(toEdge.x, toEdge.y) / _MapEdgeBand));
}

#endif
