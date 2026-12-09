using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class Compartment : MonoBehaviour, IDropHandler
{
    bool[,] cStorage = new bool[2, 2];

    private RectTransform rt = null;

    private Dictionary<Item, Vector2Int> contents = new Dictionary<Item, Vector2Int>(); // basically a map, Item is key, Vector2Int is value key accesses

    private void Awake()
    {
        rt = GetComponent<RectTransform>();
    }

    public bool CanPlaceItem(Item item, int row, int col)
    {
        if (row + item.ItemSize.y > 2 || row < 0)
        {
            return false;
        }
        if (col + item.ItemSize.x > 2 || col < 0)
        {
            return false;
        }

        for (int i = row; i < item.ItemSize.y + row; i++)
        {
            for (int j = col; j < item.ItemSize.x + col; j++)
            {
                if (cStorage[i, j]) { return false; }
            }
        }
        return true;
    }

   

    public bool PlaceItem(Item item, int row, int col)
    {
        if(!CanPlaceItem(item, row, col))
        {
            return false;
        }

        Compartment prevCompartment = item.GetComponentInParent<Compartment>(); // we need to do this so we get the compartment it was originally attached to if moveing from one compartment to another, if we do remove function, it triws to remove it from THIS compartment's dictionary where it doesnt exist yet. If it wasnt in a compartment before this, it gives null.

        if(prevCompartment != null)
        {
            prevCompartment.RemoveItem(item);
        }


        Inventory prevInventorySlot = item.GetComponentInParent<Inventory>(); // we need to do this so we get the inventory slot it was originally attached to if moveing from one slot to another, 

        if (prevInventorySlot != null)
        {
            prevInventorySlot.RemoveItem();
        }


        for (int i = row; i < item.ItemSize.y + row; i++)
        {
            for (int j = col; j < item.ItemSize.x + col; j++)
            {
                cStorage[i, j] = true;
            }
        }

        contents.Add(item, new Vector2Int(col, row));

        return true;
    }


    public void RemoveItem(Item item)
    {
        if (!contents.ContainsKey(item))
        {
            return;
        }
        Vector2Int itemPosition = contents[item];

        int col = itemPosition.x;
        int row = itemPosition.y;

        for (int i = row; i < item.ItemSize.y + row; i++)
        {
            for (int j = col; j < item.ItemSize.x + col; j++)
            {
                cStorage[i, j] = false;
            }
        }


        contents.Remove(item);
    }


    public void OnDrop(PointerEventData eventData)
    {
        Item heldItem = eventData.pointerDrag.GetComponent<Item>();
        Debug.Log("Item dropped onto compartment!");

        // The name is long, but it describes exactly what it does: it converts a position on the screen into a position relative to a particular RectTransform.
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, // rectangle transform of this object
                                                                eventData.position, // Mouse's screen position
                                                                null, // camera we will use for conversion, since our UI uses Screen Space Overlay Canvas, it's null
                                                                out Vector2 localPoint); // where unity will store the converted coordinates, here we declared a new vector as out will spit a value into the original variable, so we can declare here and get expected results
        
        // convert x and y values so we get a simulated anchor point of top left 0,0
        // Will make numberings inside grids easier
        // Think of it like converting from pivot point values to anchor point, so much easier
        float x = localPoint.x + rt.rect.width / 2;
        float y = rt.rect.height / 2 - localPoint.y;
       
        float tileSize = rt.rect.width / 2;
        int row = Mathf.FloorToInt(y / tileSize) - heldItem.GrabValue.y;
        int col = Mathf.FloorToInt(x / tileSize) - heldItem.GrabValue.x;
        Debug.Log($"Row: {row}, Col: {col}");

        if (PlaceItem(heldItem, row, col))
        {
            Debug.Log("Valid Placement");
            heldItem.transform.SetParent(transform); // sets the held item's parent to whatever is in the function, in this case, Compartment
            RectTransform itemRT = heldItem.GetComponent<RectTransform>();

            // Distance to the item's starting edge
            float startX = col * 0.5f;

            // Entire width of the item
            float itemWidth = heldItem.ItemSize.x * 0.5f;

            // Half of the item's width
            float halfWidth = itemWidth / 2;

            float anchorX = startX + halfWidth;

            // Distance to the item's starting edge
            float startY = row * 0.5f;

            // Entire height of the item
            float itemHeight = heldItem.ItemSize.y * 0.5f;

            // Half of the item's height
            float halfHeight = itemHeight / 2;

            float anchorY = 1.0f - startY - halfHeight; // because of how unity values work against our code

            itemRT.anchorMin = new Vector2(anchorX, anchorY);
            itemRT.anchorMax = new Vector2(anchorX, anchorY);
            itemRT.anchoredPosition = Vector2.zero; // since anchoredPosition represents the item's pivot position relative to anchors, we wanna set it all to 0 so its where we want it
            heldItem.ConfirmPlacement();
            heldItem.CalculateVisualSize(rt.rect.width);
        }
        else
        {
            Debug.Log("Invalid Placement");
        }
    }

}