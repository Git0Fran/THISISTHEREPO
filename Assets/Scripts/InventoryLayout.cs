using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InventoryLayout : MonoBehaviour
{
    [SerializeField]
    private GameObject inventoryPrefab = null;
    [SerializeField]
    private int rowCount = 2;

    private RectTransform rt = null;
    private GridLayoutGroup glg = null;
    private float correctedCellSize = 0;
    private List<Inventory> inventoryRefs = new List<Inventory>();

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
        int columnSize = glg.constraintCount;
        Vector2 totalSpacing = new Vector2((columnSize - 1) * glg.spacing.x, (rowCount - 1) * glg.spacing.y);
        Vector2 availableSpaceBeforePanels = panelSize - padding - totalSpacing;

        Vector2 cellSize = new Vector2((availableSpaceBeforePanels.x / columnSize), availableSpaceBeforePanels.y/rowCount);
        correctedCellSize = Mathf.Min(cellSize.x, cellSize.y);
        glg.cellSize = new Vector2(correctedCellSize, correctedCellSize);
    }

    public void GenerateCompartments()
    {
        int columnSize = glg.constraintCount;
        int totalCompartments = columnSize * rowCount;

        for (int i = 0; i < totalCompartments; i++)
        {
            GameObject createdObject = Instantiate(inventoryPrefab, transform);
            Inventory createdInventory = createdObject.GetComponent<Inventory>();
            inventoryRefs.Add(createdInventory);
        }

    }


    public Inventory FindAvailableSlot()
    {
        for (int i = 0; i < inventoryRefs.Count;i++)
        {
            if(inventoryRefs[i].CanPlaceItem())
            {
                return inventoryRefs[i];
            }
        }
        return null;
    }

    // use for when player picks up an item or button testing
    // add item is kinda like, automatic item placement in times when player doesn't manually do it like in on drop, choosing the slot to drop in
    public bool AddItem(Item item)
    {
        Inventory itemSlot = FindAvailableSlot();
        if (itemSlot == null)
        {
            return false;
        }

        if (!itemSlot.PlaceItem(item))
        {
            Debug.LogError("SOMETHING SERIOUSLY WENT WRONG IN INVENTORYLAYOUT.ADDITEM, THIS SHOULDN'T BE POSSIBLE"); // log errir makes it red so easier to see
            return false;
        }

        return true;

    }
}
