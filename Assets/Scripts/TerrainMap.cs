using UnityEngine;

[ExecuteAlways]
public class TerrainMap : MonoBehaviour
{
    public int width = 32;
    public int height = 32;
    public float pixelsPerTile = 32;

    [HideInInspector] public byte[] ids;   // the map, saved with the scene

    Texture2D map;
    Color32[] pixels;
    MaterialPropertyBlock block;

    void OnEnable()
    {
        Refresh();
#if UNITY_EDITOR
        UnityEditor.Undo.undoRedoPerformed += Refresh;
#endif
    }

    void OnDisable()
    {
#if UNITY_EDITOR
        UnityEditor.Undo.undoRedoPerformed -= Refresh;
#endif
        if (map != null) DestroyImmediate(map);
    }

    void Update()
    {
        if (map == null) Refresh();
    }


    public void Refresh()
    {
        if (ids == null || ids.Length != width * height)
            ids = new byte[width * height];

        if (map == null || map.width != width || map.height != height)
        {
            if (map != null) DestroyImmediate(map);
            map = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            map.filterMode = FilterMode.Point;
            map.wrapMode = TextureWrapMode.Clamp;
            map.hideFlags = HideFlags.HideAndDontSave;
            pixels = new Color32[width * height];
        }

        for (int i = 0; i < ids.Length; i++)
            pixels[i] = new Color32(ids[i], 0, 0, 255);
        map.SetPixels32(pixels);
        map.Apply();

        var rend = GetComponent<MeshRenderer>();
        if (block == null) block = new MaterialPropertyBlock();
        rend.GetPropertyBlock(block);
        block.SetTexture("_MapTex", map);
        block.SetVector("_MapSize", new Vector4(width, height, 0, 0));
        block.SetFloat("_PPU", pixelsPerTile);
        rend.SetPropertyBlock(block);

        transform.localScale = new Vector3(width, height, 1);
    }

    public Vector2Int WorldToTile(Vector3 world)
    {
        int x = Mathf.FloorToInt(world.x - (transform.position.x - width / 2f));
        int y = Mathf.FloorToInt(world.y - (transform.position.y - height / 2f));
        return new Vector2Int(x, y);
    }

    // paints a brush-sized area. returns true if anything changed
    public bool Paint(int tx, int ty, byte id, int brush)
    {
        bool changed = false;
        int r = brush - 1;
        for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
            {
                int x = tx + dx, y = ty + dy;
                if (x < 0 || y < 0 || x >= width || y >= height) continue;
                if (ids[y * width + x] == id) continue;
                ids[y * width + x] = id;
                changed = true;
            }
        if (changed) Refresh();
        return changed;
    }

    public void FillAll(byte id)
    {
        for (int i = 0; i < ids.Length; i++) ids[i] = id;
        Refresh();
    }

    public void Randomize()
    {
        float offset = Random.Range(0f, 1000f);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.15f + offset, y * 0.15f + offset);
                n = Mathf.Clamp01((n - 0.25f) / 0.5f);
                ids[y * width + x] = (byte)Mathf.Min(Mathf.FloorToInt(n * 5f), 4);
            }
        Refresh();
    }

    // use from other scripts while playing
    public void SetTile(int x, int y, byte id)
    {
        ids[y * width + x] = id;
        Refresh();
    }
}