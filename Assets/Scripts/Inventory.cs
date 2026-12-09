using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class Inventory: MonoBehaviour, IDropHandler
{

    private RectTransform rt = null;

    private Item heldItem = null;
    private void Awake()
    {
        rt = GetComponent<RectTransform>();
    }

    public bool CanPlaceItem()
    {
        return heldItem == null ? true : false;  
    }



    public bool PlaceItem(Item item)
    {
        if (!CanPlaceItem())
        {
            return false;
        }

        Inventory prevInventorySlot = item.GetComponentInParent<Inventory>(); // we need to do this so we get the inventory slot it was originally attached to if moveing from one slot to another, 

        if (prevInventorySlot != null)
        {
            prevInventorySlot.heldItem = null;
        }

        Compartment prevCompartment = item.GetComponentInParent<Compartment>(); // we need to do this so we get the compartment it was originally attached to if moveing from one compartment to another, if we do remove function, it triws to remove it from THIS compartment's dictionary where it doesnt exist yet. If it wasnt in a compartment before this, it gives null.

        if (prevCompartment != null)
        {
            prevCompartment.RemoveItem(item);
        }

        heldItem = item;

        // code from on drop success check moved to here so it still works and can be used in InvetoryLayout as well
        Debug.Log("Valid Placement");
        heldItem.transform.SetParent(transform, false); // sets the held item's parent to whatever is in the function, in this case, this specific inventory slot
        // we pass in false for the above as it's an optional parameter we dont always need, but do in our case.
        // Default is true, preserves the item's world position, rotation and scale by adjusting its local transform.
        // False keeps the item's local transform when changing parents.
        RectTransform itemRT = heldItem.GetComponent<RectTransform>();

        // since for inventory slots, we dont care where the item is dropped nor grid placements as it will only always hold one item abd be centered, we just need to set anchors to half of max for center and anchored positions all to 0.
        itemRT.anchorMin = new Vector2(0.5f, 0.5f);
        itemRT.anchorMax = new Vector2(0.5f, 0.5f);
        itemRT.anchoredPosition = Vector2.zero; // since anchoredPosition represents the item's pivot position relative to anchors, we wanna set it all to 0 so its where we want it
        heldItem.ConfirmPlacement();
        heldItem.CalculateVisualSize(rt.rect.width);

        return true;
    }


    public void RemoveItem()
    {
        heldItem = null;
    }



    // manual item placement where player chooses slot to drop item in, both here and in compartments script, not like AddItem is inventoryLayout for drops and test button for automatic placing
    public void OnDrop(PointerEventData eventData)
    {
        Item heldItem = eventData.pointerDrag.GetComponent<Item>();
        Debug.Log($"Item dropped in Inventory!");

        if (!PlaceItem(heldItem))
        {
            Debug.Log("Invalid Placement (Inventory.onDrop())");
        }
    }

}