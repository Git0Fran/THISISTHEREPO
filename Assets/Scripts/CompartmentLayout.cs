using UnityEngine;
using UnityEngine.UI;

public class CompartmentLayout : MonoBehaviour
{
    [SerializeField]
    private GameObject compartmentPrefab = null;

    private RectTransform rt = null;
    private GridLayoutGroup glg = null;
    private float correctedCellSize = 0;

    public float CorrectedCellSize { get { return correctedCellSize; } }

    private void Awake()
    {
        rt = GetComponent<RectTransform>();
        glg = GetComponent<GridLayoutGroup>();
    }

    private void Start()
    {
        GenerateCompartments();
        CalculateCellSize();
    }


    public void CalculateCellSize()
    {
        Vector2 panelSize = rt.rect.size;
        Vector2 spacing = glg.spacing;
        Vector2 padding = new Vector2(glg.padding.horizontal, glg.padding.vertical);
        int gridSize = glg.constraintCount; 
        Vector2 totalSpacing = (gridSize - 1) * spacing; // since spacing has x and y for spacing on beside each square and above and below each square, we multiply them both by the amount of spaces to get total amount of spacing done between compartments for x and y values separate from cells sizes, we will add to it after.

        Vector2 availableSpaceBeforePanels = panelSize - padding - totalSpacing;

        Vector2 cellSize = availableSpaceBeforePanels / gridSize;
        correctedCellSize = Mathf.Min(cellSize.x, cellSize.y);
        glg.cellSize = new Vector2(correctedCellSize, correctedCellSize);
    }

    public void GenerateCompartments()
    {
        int gridSize = glg.constraintCount;
        int totalCompartments = gridSize * gridSize;

        for (int i = 0; i < totalCompartments; i++)
        {
            Instantiate(compartmentPrefab, transform);
        }

    }

}
