using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class EquipSlot : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private TMP_Text _slotText;
    [SerializeField] private Color _emptyColor = new Color(0.45f, 0.45f, 0.45f, 1f); // Default gray

    private Image _slotImage;
    private Item _equippedItem;
    private InventorySystem _inventory;

    public bool IsEmpty => _equippedItem == null;

    void Awake()
    {
        _slotImage = GetComponent<Image>();
        ClearSlot();


    }

    public void Initialize(InventorySystem inventory)
    {
        _inventory = inventory;
    }

    public void SetItem(Item item, Color itemColor)
    {
        _equippedItem = item;
        if (_slotImage != null) _slotImage.color = itemColor;
        if (_slotText != null) _slotText.text = $"{item._Type}:\tLv.{item.Level}";
    }

    public void ClearSlot()
    {
        _equippedItem = null;
        if (_slotImage != null) _slotImage.color = _emptyColor;
        if (_slotText != null) _slotText.text = ""; // Empty slot shows no text
    }


    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            if (_equippedItem != null && _inventory != null)
            {
                _inventory.UnequipSlot(this, _equippedItem);
            }
        }
    }
}
