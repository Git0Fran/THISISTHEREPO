using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(TerrainMap))]
public class TerrainMapEditor : Editor
{
    static bool paintMode;
    static int selected = 3;
    static int brush = 1;
    static readonly string[] names = { "1  Water", "2  Sand", "3  Dirt", "4  Grass", "5  Snow" };

    public override void OnInspectorGUI()
    {
        var t = (TerrainMap)target;

        EditorGUI.BeginChangeCheck();
        DrawDefaultInspector();
        if (EditorGUI.EndChangeCheck()) t.Refresh();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Map painter", EditorStyles.boldLabel);

        paintMode = GUILayout.Toggle(paintMode, paintMode ? "PAINTING (click to stop)" : "Start painting", "Button", GUILayout.Height(32));
        selected = GUILayout.SelectionGrid(selected, names, 1);
        brush = EditorGUILayout.IntSlider("Brush size", brush, 1, 10);

        EditorGUILayout.HelpBox(
            "In the Scene view:\nLeft click / drag = paint\nShift + click = erase to water\nKeys 1-5 = pick terrain\nAlt + drag = move the view as usual",
            MessageType.Info);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Fill with selected"))
        {
            Undo.RecordObject(t, "Fill terrain");
            t.FillAll((byte)selected);
            EditorUtility.SetDirty(t);
        }
        if (GUILayout.Button("Random map"))
        {
            Undo.RecordObject(t, "Random terrain");
            t.Randomize();
            EditorUtility.SetDirty(t);
        }
        EditorGUILayout.EndHorizontal();

        SceneView.RepaintAll();
    }

    void OnSceneGUI()
    {
        if (!paintMode) return;
        var t = (TerrainMap)target;
        Event e = Event.current;

        int controlId = GUIUtility.GetControlID(FocusType.Passive);
        if (e.type == EventType.Layout) HandleUtility.AddDefaultControl(controlId);

        // number keys pick terrain
        if (e.type == EventType.KeyDown)
        {
            if (e.keyCode == KeyCode.Alpha1) { selected = 0; e.Use(); Repaint(); }
            if (e.keyCode == KeyCode.Alpha2) { selected = 1; e.Use(); Repaint(); }
            if (e.keyCode == KeyCode.Alpha3) { selected = 2; e.Use(); Repaint(); }
            if (e.keyCode == KeyCode.Alpha4) { selected = 3; e.Use(); Repaint(); }
            if (e.keyCode == KeyCode.Alpha5) { selected = 4; e.Use(); Repaint(); }
        }

        // where is the mouse on the map?
        Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
        Plane plane = new Plane(Vector3.forward, new Vector3(0, 0, t.transform.position.z));
        if (!plane.Raycast(ray, out float dist)) return;
        Vector2Int tile = t.WorldToTile(ray.GetPoint(dist));

        // brush preview
        float size = (brush - 1) * 2 + 1;
        Vector3 center = new Vector3(
            t.transform.position.x - t.width / 2f + tile.x + 0.5f,
            t.transform.position.y - t.height / 2f + tile.y + 0.5f,
            t.transform.position.z);
        Handles.color = e.shift ? Color.red : Color.yellow;
        Handles.DrawWireCube(center, new Vector3(size, size, 0));

        if (e.type == EventType.MouseMove) SceneView.RepaintAll();

        // painting
        if (e.button == 0 && !e.alt && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag))
        {
            if (e.type == EventType.MouseDown) Undo.IncrementCurrentGroup();
            Undo.RecordObject(t, "Paint terrain");
            byte id = e.shift ? (byte)0 : (byte)selected;
            if (t.Paint(tile.x, tile.y, id, brush)) EditorUtility.SetDirty(t);
            e.Use();
        }
    }
}