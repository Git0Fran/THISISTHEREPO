// =====================================================================================
//  Custom/SimpleTerrain
// =====================================================================================
//  WHAT THIS SHADER DOES
//  ---------------------
//  Draws an entire tilemap in ONE quad mesh. Each of the square pixels is 1 tile(32 px scale)
//  the red channel of each pixel holds the tile type (0-255) and this shader reconstructs a pixel-art look with organic with custom wobbly borders between terrains.
//
//  TILE IDs
//- 0 = Water
//- 1 = Sand
//- 2 = Dirt
//- 3 = Grass
//- 4 = Snow
//
// STEP BY STEP
//1: Snap the pixel to a "virtual pixel grid" (_PPU pixels per tile) so everything
//         looks chunky and pixel-art, no matter the screen resolution.
//2: Look at the 4 nearest tiles and blend them bilinearly to get a smooth
//         "how much of terrain X is here" value (w1..w4, landW).
//3: Add noise to that value ("wobble") and threshold it at 0.5. This turns the
//         blocky tile grid into organic blobby borders.
//4: Decide: land or water? If land: which land type? If water: draw the animated
//         water (depth bands, shore line, mini waves, ripples).
//5: Snow is painted on top of everything, then grass (with its shading, hanging
//         blades, nibs and tips) is painted on top of that.

// =====================================================================================




Shader "Custom/SimpleTerrain"
{
    // =================================================================================
    //  PROPERTIES  (what you see and edit in the material inspector)
    // =================================================================================
    Properties
    {
        // Map data ----------
        _MapTex ("Map", 2D) = "black" {}                  // The tile-id texture (1 pixel = 1 tile, id in red channel)
        _MapSize ("Map Size", Vector) = (32,32,0,0)       // Map width/height in tiles (only x and y are used)
        _PPU ("Pixels per tile", Float) = 32              // How many "art pixels" fit in one tile (controls chunkiness)
        _Wobble ("Border wobble", Float) = 0.3            // How strongly noise distorts the borders between terrains

        // Grass styling ----------
        _BottomWobble ("Grass bottom wobble (0 = flat)", Range(0,1)) = 0.2   // Multiplier on wobble for the BOTTOM edge of grass (keeps it flat-ish)
        _ShadowSize ("Grass shadow base height (pixels)", Range(0,4)) = 1    // Height of the dark band at the bottom of grass (0 disables it)
        _ShadowSpike ("Grass shadow spike height (pixels)", Range(0,6)) = 3  // Max extra height of random spikes in that dark band
        _BladeLength ("Grass blade length (pixels)", Range(0,6)) = 2         // Max length of blades hanging below the grass
        _TipChance ("Grass tips on top", Range(0,1)) = 0.18                  // Chance (per pixel column) of a small tip poking up on top

        // Water depth ----------
        _DepthScale ("Depth band width", Range(0.5, 1.4)) = 1   // Larger = wider light/mid water bands near shore

        // Water shore line + mini waves --------
        _EdgeLine ("Edge line strength", Range(0,1)) = 0.35        // How visible the 1px line hugging the shore is
        _MiniWaveSpeed ("Mini wave speed", Float) = 0.35           // How fast small waves move away from the shore
        _MiniWaveReach ("Mini wave travel (pixels)", Range(2,8)) = 3   // How far (in pixels) a wave travels from the shore
        _MiniWaveStrength ("Mini wave strength", Range(0,1)) = 0.8     // How solid/opaque the waves are (lower = more broken up)

        // Water ripples (little horizontal dashes that expand) ----------
        _RippleSpread ("Ripple spread (pixels each side)", Range(2,16)) = 6   // Max half-width of a ripple
        _RippleTrail ("Ripple trail length (pixels)", Range(0,6)) = 2         // Faint trail behind the ripple's leading pixel
        _RippleSpeed ("Ripple speed", Float) = 1                              // Speed multiplier for ripple timing
        _RippleOpen ("Ripple chance, open water", Range(0,1)) = 0.25          // Chance a ripple appears far from land
        _RippleShore ("Ripple chance, near shore", Range(0,1)) = 0.8          // Chance a ripple appears next to land

        // Water colors ---------
        _W0 ("Water 1 (shore, lightest)", Color) = (0.25, 0.60, 0.68, 1)
        _W1 ("Water 2", Color) = (0.17, 0.48, 0.60, 1)
        _W2 ("Water 3 (deep)", Color) = (0.13, 0.39, 0.54, 1)
        _EdgeColor ("Edge line and mini waves", Color) = (0.55, 0.82, 0.85, 1)
        _RippleColor ("Ripple", Color) = (0.85, 0.97, 1, 1)

        // Terrain colors (index = tile id) ----------
        _C0 ("Water base (not used)", Color) = (0.1, 0.25, 0.45, 1)   // Id 0: water is drawn by waterColor() so this is unused
        _C1 ("Sand", Color) = (0.85, 0.75, 0.5, 1)                    // Id 1
        _C2 ("Dirt", Color) = (0.45, 0.3, 0.18, 1)                    // Id 2
        _C3 ("Grass", Color) = (0.2, 0.5, 0.2, 1)                     // Id 3
        _GrassLight ("Grass light (top rim, tips)", Color) = (0.38, 0.68, 0.28, 1)   // Highlight color on grass
        _GrassDark ("Grass dark (bottom shadow, blades)", Color) = (0.12, 0.34, 0.16, 1) // Shadow color on grass
        _C4 ("Snow", Color) = (0.95, 0.95, 1, 1)                      // Id 4
    }

    SubShader
    {
        // URP drawn as an opaque object in the normal geometry queue.
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // -----------------------------------------------------------------------------
            //  TEXTURE + MATERIAL VARIABLES
            // -----------------------------------------------------------------------------
            TEXTURE2D(_MapTex);
            SAMPLER(sampler_MapTex);

            // All material properties must be listed in this buffer so the SRP Batcher works.
            // (_MapTex_ST isn't used in the code but Unity expects it for textures.)
            CBUFFER_START(UnityPerMaterial)
                float4 _MapTex_ST;
                float4 _MapSize;
                float _PPU, _Wobble;
                float _BottomWobble, _ShadowSize, _ShadowSpike, _BladeLength, _TipChance;
                float _DepthScale;
                float _EdgeLine, _MiniWaveSpeed, _MiniWaveReach, _MiniWaveStrength;
                float _RippleSpread, _RippleTrail, _RippleSpeed, _RippleOpen, _RippleShore;
                float4 _W0, _W1, _W2, _EdgeColor, _RippleColor;
                float4 _C0, _C1, _C2, _C3, _C4, _GrassLight, _GrassDark;
            CBUFFER_END

            // -----------------------------------------------------------------------------
            //  VERTEX STAGE
            // -----------------------------------------------------------------------------
            struct Attributes { float4 pos : POSITION; float2 uv : TEXCOORD0; };      // Data coming from the mesh
            struct Varyings   { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };   // Data passed to the fragment shader

            // Just transforms the vertex to clip space and passes the UV along.
            // All the real work happens per-pixel in frag().
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.pos.xyz);
                o.uv = v.uv;
                return o;
            }

            // =============================================================================
            //  SECTION 1: UTILITY FUNCTIONS (random numbers, noise, tile lookup, blending)
            // =============================================================================

            // Cheap deterministic pseudo-random number in 0..1 from a 2D input.
            // Same input always gives the same output (so there's no flicker), but nearby
            // inputs give unrelated results.
            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            // Smooth "value noise": random values at integer grid points, smoothly
            // interpolated in between. Returns 0..1. Used for wobbly borders, patchy waves, etc.
            float vnoise(float2 p)
            {
                float2 i = floor(p);                    // which grid cell
                float2 f = frac(p);                     // position inside the cell
                f = f * f * (3 - 2 * f);                // smoothstep curve so the interpolation has no visible creases
                return lerp(lerp(hash21(i), hash21(i + float2(1,0)), f.x),
                            lerp(hash21(i + float2(0,1)), hash21(i + float2(1,1)), f.x), f.y);
            }

            // Reads the tile id at an integer tile coordinate c (x, y in tiles).
            // - Clamped to the map, so asking outside the map returns the nearest edge tile.
            // - Samples the CENTER of the tile's texel (+0.5) at mip level 0.
            // - Red channel is 0..1 so * 255 and round gives the integer id (0-4).
            float tileId(float2 c)
            {
                c = clamp(c, 0, _MapSize.xy - 1);
                float2 uv = (c + 0.5) / _MapSize.xy;
                float r = SAMPLE_TEXTURE2D_LOD(_MapTex, sampler_MapTex, uv, 0).r;
                return round(r * 255.0);
            }

            // Maps a land tile id to its color. Anything not 0-3 is treated as snow (id 4).
            float4 colorOf(int id)
            {
                if (id == 0) return _C0;
                if (id == 1) return _C1;
                if (id == 2) return _C2;
                if (id == 3) return _C3;
                return _C4;
            }

            // "Is id equal to t?" as a 1.0 / 0.0 float. Used to build per-terrain masks.
            float isT(float id, float t)
            {
                return id == t ? 1.0 : 0.0;
            }

            // Bilinear interpolation of four values:
            //   ca = bottom-left,  cb = bottom-right,
            //   cd = top-left,     ce = top-right
            //   f  = (0..1, 0..1) position between them
            float bilin(float ca, float cb, float cd, float ce, float2 f)
            {
                return lerp(lerp(ca, cb, f.x), lerp(cd, ce, f.x), f.y);
            }








            // =============================================================================
            //  SECTION 2: GRASS SHAPE
            // =============================================================================

            // Returns a "how grassy is this spot" score. Above 0.5 = grass.
            // Works like the land/water test in frag(): blend the 4 surrounding tiles
            // bilinearly, add noise, then threshold elsewhere (see grassAt).
            // Special rule: the BOTTOM edge of grass is wobbled less, so grass looks like a
            // flat-ish ledge with hanging bits rather than a random blob.
            float grassScore(float2 p)
            {
                // Shift by half a tile so the 4 sampled tiles surround the point p
                // (tile centers act as the corners of the interpolation square).
                float2 g = p - 0.5;
                float2 c = floor(g);   // bottom-left tile of the 2x2 block
                float2 f = frac(g);    // position inside the block

                // Is each of the four neighbouring tiles grass? (a = BL, b = BR, d = TL, e = TR)
                float ga = isT(tileId(c), 3.0);
                float gb = isT(tileId(c + float2(1, 0)), 3.0);
                float gd = isT(tileId(c + float2(0, 1)), 3.0);
                float ge = isT(tileId(c + float2(1, 1)), 3.0);
                float w = bilin(ga, gb, gd, ge, f);    // smooth grass amount 0..1

                // Work out which direction the grass border runs in this 2x2 block:
                //   gy > 0  -> more grass on top than on the bottom (vertical change)
                //   gx      -> how much the grass changes left-to-right (horizontal change)
                float gy = (gd + ge - ga - gb) * 0.5;           // > 0 when grass is above and not below
                float gx = abs((gb + ge - ga - gd) * 0.5);
                // It's a "bottom edge" if grass is above, nothing below, and the edge is more horizontal than vertical.
                bool bottomEdge = (gy > 0.0) && (gy > gx);

                // Bottom edges get reduced wobble so they stay flat.
                float amount = bottomEdge ? _Wobble * _BottomWobble : _Wobble;
                float n = vnoise(p * 2.5) - 0.5;   // noise centered on 0 (-0.5..0.5)
                return w + n * amount;
            }

            // True if position p (in tile units) is solid grass.
            bool grassAt(float2 p)
            {
                return grassScore(p) > 0.5;
            }









            // =============================================================================
            //  SECTION 3: WATER RIPPLES
            // =============================================================================

            // Returns 0..1 = how much ripple color to paint on this pixel.
            //   tp = position in tile units (already snapped to the pixel grid)
            //   px = integer pixel coordinates
            //
            // How it works:
            //  - Water is divided into 2x2-tile cells. Each cell can host one ripple at a time.
            //  - Each cell has its own random period and phase, so ripples are out of sync.
            //  - A ripple lives for the first 35% of each cycle, then the cell rests.
            //  - Every cycle the ripple pops up at a new random place (the seed changes with k).
            //  - A ripple is a horizontal 1-pixel-tall dash pair that expands left and right
            //    from its center, leaving a short fading trail, and fades out in 3 steps.
            float ripple(float2 tp, float2 px)
            {
                float W = clamp(_RippleSpread, 2.0, 16.0);   // max half-width in pixels
                float cellSize = 2.0;                        // cell size in tiles
                float2 cid = floor(tp / cellSize);           // which cell this pixel is in

                // --- Timing ---
                // Random cycle length per cell (3..6 seconds, divided by speed).
                float period = lerp(3.0, 6.0, hash21(cid + 11.7)) / max(_RippleSpeed, 0.01);
                // Time in cycles, offset by a random phase so cells don't sync up.
                float cyc = _Time.y / period + hash21(cid + 3.1);
                float k = floor(cyc);                        // which cycle number we're in
                float age = frac(cyc) / 0.35;                // 0..1 while active; >= 1 means resting
                if (age >= 1.0) return 0.0;

                // --- Placement (new random spot each cycle) ---
                float2 seed = cid + float2(k * 7.13, k * 3.71);
                float2 rnd = float2(hash21(seed + 5.2), hash21(seed + 9.9));
                // Keep the center away from the cell border so the ripple isn't clipped by the neighbouring cell.
                float margin = (W + 3.0) / _PPU;
                float2 center = cid * cellSize + lerp(float2(margin, margin), float2(cellSize - margin, cellSize - margin), rnd);
                float2 cpx = floor(center * _PPU);           // center in whole pixels

                // --- Is a ripple allowed here? ---
                float2 ct = floor(center);                   // tile under the ripple's center
                if (tileId(ct) != 0.0) return 0.0;           // must be water
                // Check the 4 neighbouring tiles for land to see if we're near a shore.
                float landR = tileId(ct + float2(1, 0));
                float landL = tileId(ct - float2(1, 0));
                float landU = tileId(ct + float2(0, 1));
                float landD = tileId(ct - float2(0, 1));
                float nearLand = (max(max(landR, landL), max(landU, landD)) > 0.0) ? 1.0 : 0.0;
                // Ripples are more likely near shore than in open water.
                float chance = lerp(_RippleOpen, _RippleShore, nearLand);
                if (hash21(seed + 21.3) > chance) return 0.0;

                // --- Drawing ---
                // Ripple is only 1 pixel tall: only the row of the center.
                float dy = px.y - cpx.y;
                if (abs(dy) > 0.5) return 0.0;

                // u = horizontal distance from the center in pixels (symmetric left/right;
                // the -0.5 makes the middle two pixels equally far from the center).
                float dx = px.x - cpx.x;
                float u = abs(dx - 0.5);

                float e = 1.0 - (1.0 - age) * (1.0 - age);   // ease-out: expands fast, then slows
                float s = floor(e * W);                      // current ring radius in whole pixels
                float fade = ceil((1.0 - age) * 3.0) / 3.0;  // fades in 3 hard steps (pixel-art style)

                // Leading pixel of the ripple.
                if (abs(u - s) < 0.75) return fade;

                // Short, dimmer trail behind the leading pixel (toward the center).
                float behind = s - 0.5 - u;
                if (behind > 0.5 && behind <= _RippleTrail + 0.5)
                    return 0.4 * fade * (1.0 - (behind - 1.0) / (_RippleTrail + 1.0));

                return 0.0;
            }









            // =============================================================================
            //  SECTION 4: WATER COLOR
            // =============================================================================

            // Computes the final color of a WATER pixel.
            //   tp = position in tile units (pixel-snapped)
            //   px = integer pixel coordinates
            //   v1 = land score at this pixel (from frag). Below 0.5 means water; the further
            //        below 0.5, the further we are from the shore. Used to get the
            //        pixel distance from the shoreline.
            float4 waterColor(float2 tp, float2 px, float v1)
            {
                // A) Depth: distance to the nearest land tile ----------
                // Brute-force search of a 7x7 block of tiles around this pixel.
                float2 baseTile = floor(tp);
                float minD = 3.5;                             // "far away" default (max search radius)
                for (int j = -3; j <= 3; j++)
                {
                    for (int i = -3; i <= 3; i++)
                    {
                        float2 c = baseTile + float2(i, j);
                        if (tileId(c) > 0.5)                  // any non-water tile is land
                        {
                            // Shortest distance from this pixel to the land tile's square.
                            float2 dd = max(max(c - tp, tp - (c + 1.0)), 0.0);
                            minD = min(minD, length(dd));
                        }
                    }
                }

                float d = minD / max(_DepthScale, 0.1);          // widen/narrow the bands
                d += (vnoise(tp * 3.0) - 0.5) * 0.28;            // noise: makes the band borders wavy
                d += (hash21(px) - 0.5) * 0.07;                  // per-pixel jitter: dithered/grainy band borders

                // Choose the depth band color: deep by default, lighter closer to land.
                float4 col = _W2;
                if (d < 1.0) col = _W1;
                if (d < 0.4) col = _W0;




                // B) Pixel row away from the shore ----------
                // row 0 = the pixel row touching the shore, 1 = next row out, and so on.
                float row = floor(max(0.0, 0.5 - v1) * _PPU);




                // C) Thin edge line right at the shore (row 0) ----------
                col = lerp(col, _EdgeColor, step(row, 0.5) * _EdgeLine);




                // D) Mini waves rolling away from the shore ----------
                float reach = clamp(_MiniWaveReach, 2.0, 8.0);        // how many pixels they travel
                // Phase advances with time; noise offsets it per location so waves don't all move in lock-step.
                float ph = _Time.y * _MiniWaveSpeed + vnoise(tp * 0.9) * 3.0;
                float waveId = floor(ph);                              // number of the current wave
                float t = frac(ph);                                    // progress of the current wave 0..1
                float pos = floor(t * reach);                          // current row of the wave in pixels

                float crest = step(abs(row - (pos + 1.0)), 0.5);                // leading row of the wave
                float trail = step(abs(row - pos), 0.5) * step(0.5, pos);       // the row behind it (only after it left the shore)
                float broken = step(0.4, vnoise(tp * 2.2 + waveId * 4.7));      // noise mask: waves appear in patches, not continuous lines
                float keep = step(hash21(px + waveId * 7.7), (1.0 - t) * _MiniWaveStrength); // random pixels drop out as the wave ages (fade-out)

                col = lerp(col, _EdgeColor, crest * broken * keep);             // full-strength crest
                col = lerp(col, _EdgeColor, trail * broken * keep * 0.45);      // dimmer trail

                // E) Ripples on top --------
                col = lerp(col, _RippleColor, ripple(tp, px));

                return col;
            }





            // =============================================================================
            //  SECTION 5: THE FRAGMENT SHADER (runs once per screen pixel)
            // =============================================================================
            float4 frag(Varyings i) : SV_Target
            {
                // ---------------------------------------------------------------------
                //  5.1  Snap to the virtual pixel grid
                // ---------------------------------------------------------------------
                float2 tp = i.uv * _MapSize.xy;     // position in TILE units (0..mapWidth, 0..mapHeight)
                float2 px = floor(tp * _PPU);       // integer "art pixel" coordinate
                tp = px / _PPU;                     // snap tp back to the pixel's corner -> chunky pixel look
                float pxi = 1.0 / _PPU;             // size of one art pixel in tile units

                // ---------------------------------------------------------------------
                //  5.2  Fetch the 4 surrounding tiles
                // ---------------------------------------------------------------------
                // Shifting by 0.5 means we interpolate between tile CENTERS.
                // a = bottom-left, b = bottom-right, d = top-left, e = top-right.
                float2 g = tp - 0.5;
                float2 c = floor(g);   // bottom-left tile coordinate
                float2 f = frac(g);    // position within the 2x2 block (0..1)

                float a = tileId(c);
                float b = tileId(c + float2(1, 0));
                float d = tileId(c + float2(0, 1));
                float e = tileId(c + float2(1, 1));

                // Noise used to wobble borders (centered around 0).
                float n = vnoise(tp * 2.5) - 0.5;




                // ---------------------------------------------------------------------
                //  5.3  Land or water?
                // ---------------------------------------------------------------------
                // Blend "is land" (id >= 1) across the 4 tiles, add noise, threshold at 0.5.
                float landW = bilin(a >= 1.0 ? 1.0 : 0.0, b >= 1.0 ? 1.0 : 0.0,
                                    d >= 1.0 ? 1.0 : 0.0, e >= 1.0 ? 1.0 : 0.0, f);
                float v1 = landW + n * _Wobble;     // land score (also passed to waterColor for shore distance)
                bool isLand = v1 > 0.5;

                // ---------------------------------------------------------------------
                //  5.4  Per-terrain "amount" masks (smooth 0..1 blend of each type)
                // ---------------------------------------------------------------------
                float w1 = bilin(isT(a, 1.0), isT(b, 1.0), isT(d, 1.0), isT(e, 1.0), f);   // sand
                float w2 = bilin(isT(a, 2.0), isT(b, 2.0), isT(d, 2.0), isT(e, 2.0), f);   // dirt
                float w3 = bilin(isT(a, 3.0), isT(b, 3.0), isT(d, 3.0), isT(e, 3.0), f);   // grass
                float w4 = bilin(isT(a, 4.0), isT(b, 4.0), isT(d, 4.0), isT(e, 4.0), f);   // snow

                // ---------------------------------------------------------------------
                //  5.5  Base color: land or water
                // ---------------------------------------------------------------------
                float4 col;
                if (isLand)
                {
                    if (w1 + w2 + w4 < 0.15 && w3 > 0.2)
                    {
                        // Nearly pure grass area: use the grass color as the base so no
                        // sand/dirt flickers through underneath the grass shapes.
                        col = _C3;
                    }
                    else
                    {
                        // Sand, dirt and snow compete directly: whichever has the highest
                        // (noise-wobbled) amount wins. Different noise offsets (17.3, 31.7,
                        // 53.1) keep each terrain's wobble independent.
                        float sc1 = w1 + (vnoise(tp * 2.5 + 17.3) - 0.5) * _Wobble * 0.7;
                        float sc2 = w2 + (vnoise(tp * 2.5 + 31.7) - 0.5) * _Wobble * 0.7;
                        float sc4 = w4 + (vnoise(tp * 2.5 + 53.1) - 0.5) * _Wobble * 0.7;
                        int landId = 1;              // default to sand
                        float best = sc1;
                        if (sc2 > best) { landId = 2; best = sc2; }
                        if (sc4 > best) { landId = 4; }
                        col = colorOf(landId);
                    }
                }
                else
                {
                    // Water: depth bands, shore line, mini waves, ripples.
                    col = waterColor(tp, px, v1);
                }

                // ---------------------------------------------------------------------
                //  5.6  Snow overlay (drawn over land AND water, wherever the snow score passes 0.5)
                // ---------------------------------------------------------------------
                bool isSnow = (w4 + n * _Wobble) > 0.5;
                if (isSnow) col = _C4;

                // ---------------------------------------------------------------------
                //  5.7  Grass overlay (only computed near grass tiles, for performance)
                // ---------------------------------------------------------------------
                // Grass is drawn last so its hanging blades/tips can overlap sand, dirt or water.
                bool nearGrass = (a == 3.0 || b == 3.0 || d == 3.0 || e == 3.0);
                if (nearGrass && !isSnow)
                {
                    bool isSolid = grassAt(tp);                          // this pixel is grass
                    bool aboveG = grassAt(tp + float2(0, pxi));          // the pixel directly above is grass

                    if (isSolid)
                    {
                        // ----- 5.7a Solid grass pixel -----
                        float4 gc = _C3;                                 // normal grass color

                        if (!aboveG)
                        {
                            // Nothing grassy above: this is the top edge, so give it a light highlight.
                            gc = _GrassLight;
                        }
                        else if (_ShadowSize >= 0.5)
                        {
                            // Dark shadow band along the BOTTOM of the grass.
                            // Each pixel column gets a random band height: a flat base
                            // (_ShadowSize) plus an occasional spike (up to _ShadowSpike)
                            // that reaches up into the light green. hS*hS makes spikes
                            // rarer: most columns are short, a few are tall.
                            float hS = hash21(float2(px.x, 41.3));
                            float spike = floor(hS * hS * (_ShadowSpike + 0.99));
                            float height = _ShadowSize + spike;

                            // Walk DOWN from this pixel to find how many pixels away the grass ends.
                            float dist = 99.0;                           // 99 = "no end found within range"
                            [loop]
                            for (int k = 1; k <= 10; k++)
                            {
                                if (k > height + 0.01) break;            // no need to look further than the band height
                                if (!grassAt(tp - float2(0, k * pxi))) { dist = k; break; }
                            }

                            // If the bottom of the grass is within the band height, we're in the shadow.
                            if (dist <= height + 0.01)
                            {
                                // The topmost pixel of a spike is blended halfway to give it a soft point.
                                bool isTip = (spike > 0.5) && (dist > height - 0.99);
                                gc = isTip ? lerp(_C3, _GrassDark, 0.5) : _GrassDark;
                            }
                        }
                        col = gc;
                    }
                    else
                    {
                        // ----- 5.7b NOT grass: decorations that stick out from the grass shape -----

                        // (1) Blades hanging down below the grass.
                        // Each pixel column gets a random length (squared hash = mostly short
                        // blades) scaled by a slow clump noise so neighbouring columns are similar.
                        // This pixel is part of a blade if grass exists bladeLen pixels above it.
                        float h1 = hash21(float2(px.x, 3.7));
                        float clump = 0.4 + 0.6 * vnoise(float2(px.x * 0.15, 4.2));
                        float bladeLen = min(floor(h1 * h1 * _BladeLength * (0.5 + clump) + 0.5), _BladeLength);
                        bool isHang = bladeLen >= 1.0 && grassAt(tp + float2(0, bladeLen * pxi));

                        // (2) Small nibs on the left and right sides of grass.
                        // Each pixel ROW gets a random side length (0-2 px). The pixel is a
                        // nib if grass exists that many pixels to its right (sxR) or left (sxL).
                        float hr1 = hash21(float2(px.y, 9.1));
                        float hr2 = hash21(float2(px.y, 13.3));
                        float sxR = floor(hr1 * hr1 * 2.99);
                        float sxL = floor(hr2 * hr2 * 2.99);
                        bool isNib = (sxR >= 1.0 && grassAt(tp + float2(sxR * pxi, 0)))
                                  || (sxL >= 1.0 && grassAt(tp - float2(sxL * pxi, 0)));

                        // (3) A few single light tips poking up above the top edge.
                        // Only some columns get one (_TipChance), either 1 or 2 pixels tall.
                        // The pixel is a tip if grass exists tipLen pixels BELOW it.
                        float ht = hash21(float2(px.x, 21.9));
                        float tipLen = (ht > 1.0 - _TipChance) ? (hash21(float2(px.x, 5.5)) > 0.6 ? 2.0 : 1.0) : 0.0;
                        bool isTip2 = tipLen >= 1.0 && grassAt(tp - float2(0, tipLen * pxi));

                        // Priority: hanging blades > tips > nibs. If none apply, keep the base color underneath.
                        if (isHang) col = _GrassDark;
                        else if (isTip2) col = _GrassLight;
                        else if (isNib) col = _C3;
                    }
                }

                return col;
            }
            ENDHLSL
        }
    }
}