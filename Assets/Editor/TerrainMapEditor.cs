
using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(TerrainMap))]
public class TerrainMapEditor : Editor
{
    static bool paintMode;
    static int selected = 3;
    static int brush = 1;

    static readonly string[] names =
    {
        "1  Water",
        "2  Sand",
        "3  Dirt",
        "4  Grass",
        "5  Snow"
    };

    void OnEnable()
    {
        SceneView.duringSceneGui += DrawScene;
    }

    void OnDisable()
    {
        SceneView.duringSceneGui -= DrawScene;
    }

    public override void OnInspectorGUI()
    {
        TerrainMap t = (TerrainMap)target;

        EditorGUI.BeginChangeCheck();
        DrawDefaultInspector();

        if (EditorGUI.EndChangeCheck())
            t.Refresh();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Map painter", EditorStyles.boldLabel);

        paintMode = GUILayout.Toggle(
            paintMode,
            paintMode ? "PAINTING (click to stop)" : "Start painting",
            "Button",
            GUILayout.Height(32)
        );

        selected = GUILayout.SelectionGrid(selected, names, 1);

        brush = EditorGUILayout.IntSlider("Brush size", brush, 1, 10);

        EditorGUILayout.HelpBox(
            "Scene View controls:\n" +
            "Left click / drag = paint\n" +
            "Shift + click = water\n" +
            "Keys 1-5 = select terrain\n" +
            "Alt + drag = move camera",
            MessageType.Info
        );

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

    void DrawScene(SceneView sceneView)
    {
        if (!paintMode || target == null)
            return;

        TerrainMap t = (TerrainMap)target;

        if (!t.gameObject.activeInHierarchy)
            return;

        Event e = Event.current;

        int controlId = GUIUtility.GetControlID(FocusType.Passive);

        // Prevent Unity from selecting objects while painting.
        if (e.type == EventType.Layout)
        {
            HandleUtility.AddDefaultControl(controlId);
        }

        // Terrain selection using number keys.
        if (e.type == EventType.KeyDown)
        {
            if (e.keyCode >= KeyCode.Alpha1 &&
                e.keyCode <= KeyCode.Alpha5)
            {
                selected = e.keyCode - KeyCode.Alpha1;
                e.Use();
                Repaint();
            }
        }

        // Convert mouse position into world position.
        Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);

        Plane plane = new Plane(
            Vector3.forward,
            new Vector3(0, 0, t.transform.position.z)
        );

        if (!plane.Raycast(ray, out float distance))
            return;

        Vector3 hit = ray.GetPoint(distance);

        Vector2Int tile = t.WorldToTile(hit);

        bool inside =
            tile.x >= 0 && tile.x < t.width &&
            tile.y >= 0 && tile.y < t.height;

        // Brush preview.
        if (inside)
        {
            Vector3 center = new Vector3(
                t.transform.position.x - t.width / 2f + tile.x + 0.5f,
                t.transform.position.y - t.height / 2f + tile.y + 0.5f,
                t.transform.position.z
            );

            float size = brush * 2 - 1;

            Handles.color = e.shift ? Color.red : Color.yellow;

            Handles.DrawWireCube(
                center,
                new Vector3(size, size, 0)
            );
        }

        // Refresh brush preview.
        if (e.type == EventType.MouseMove)
            sceneView.Repaint();

        // Start painting.
        if (e.type == EventType.MouseDown &&
            e.button == 0 &&
            !e.alt &&
            inside)
        {
            GUIUtility.hotControl = controlId;

            Undo.IncrementCurrentGroup();
            Undo.RecordObject(t, "Paint terrain");

            byte id = e.shift ? (byte)0 : (byte)selected;

            if (t.Paint(tile.x, tile.y, id, brush))
                EditorUtility.SetDirty(t);

            e.Use();
        }

        // Continue painting while dragging.
        if (e.type == EventType.MouseDrag &&
            e.button == 0 &&
            GUIUtility.hotControl == controlId &&
            !e.alt)
        {
            if (inside)
            {
                Undo.RecordObject(t, "Paint terrain");

                byte id = e.shift ? (byte)0 : (byte)selected;

                if (t.Paint(tile.x, tile.y, id, brush))
                    EditorUtility.SetDirty(t);
            }

            e.Use();
        }

        // Stop painting.
        if (e.type == EventType.MouseUp &&
            e.button == 0 &&
            GUIUtility.hotControl == controlId)
        {
            GUIUtility.hotControl = 0;
            e.Use();
        }

        sceneView.Repaint();
    }
}
