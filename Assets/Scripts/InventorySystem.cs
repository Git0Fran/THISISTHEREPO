using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Runtime.CompilerServices;
using System;

public class InventorySystem : MonoBehaviour
{
    [SerializeField] private RectTransform _contentParent;
    [SerializeField] private RectTransform _contentActiveParent;
    private List<Item> _items = new List<Item>();
    [SerializeField] private EquipSlot[] _equipSlots = new EquipSlot[6];
    [SerializeField] private ScrollRect _scrollRect;
    // remove when done
    [SerializeField] private List<Item> startItems;
    [SerializeField] private TMP_Text _attackDisplay;
    [SerializeField] private TMP_Text _defenseDisplay;
    [SerializeField] private TMP_Text _staminaDisplay;
    private PlayerMovement_S _playerController;

    private float _tempAtk;
    private float _tempDef;
    private float _tempStamina;

    [SerializeField] private Button _exitButton;
    [SerializeField] private Canvas _inventoryPanel;

    void Start()
    {
        for (int i = 0; i < startItems.Count; i++)
        {
            Item.Type randomType = (Item.Type)UnityEngine.Random.Range(0, 3);
            float randomLevel = UnityEngine.Random.Range(1, 3);
            AddItem(startItems[i], randomType, randomLevel);
        }
        _playerController = GetComponentInParent<PlayerMovement_S>();
        for (int i = 0; i < _equipSlots.Length; i++)
        {
            _equipSlots[i].Initialize(this);
        }
        if (_exitButton != null)
        {
            _exitButton.onClick.AddListener(CloseTab);
        }
    }

    void OpenedTab()
    {
        _tempAtk = _playerController.Attack;
        _tempDef = _playerController.Defense;
        _tempStamina = _playerController.MaxStamina;
        Time.timeScale = 0f;
    }

    void CloseTab()
    {
        _playerController.SetAllStats(_tempAtk, _tempDef, _tempStamina);
        Time.timeScale = 1f;
        if (_inventoryPanel != null)
        {
            _inventoryPanel.enabled = false;
        }
    }

    void UpdateText()
    {
        _attackDisplay.text = "Attack:\t" + _tempAtk;
        _defenseDisplay.text = "Defense:\t" + _tempDef;
        _staminaDisplay.text = "Stamina:\t" + _tempStamina;
    }

    public void AddItem(Item itemPrefab, Item.Type type, float level)
    {
        _items.Add(itemPrefab.SpawnThisItem(this, _contentParent, type, level));

        SortByType();
        UpdateScrollView();
    }


    void UpdateScrollView()
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(_contentParent);
        _scrollRect.verticalNormalizedPosition = 1f;
    }

    public void SortByType()
    {
        _items = _items
            .OrderByDescending(item => item._isActive)
            .ThenBy(item => item._Type)
            .ThenByDescending(item => item.Level)
            .ToList();

        for (int i = 0; i < _items.Count; i++)
        {
            if (_items[i]._isActive != true)
            {
                _items[i].transform.SetSiblingIndex(i);
            }
        }
    }

    public void EquipItem(Item clickedItem)
    {
        // Find the first empty slot in the array (0 to 5)
        for (int i = 0; i < _equipSlots.Length; i++)
        {
            if (_equipSlots[i].IsEmpty)
            {
                clickedItem._isActive = true;
                clickedItem.gameObject.SetActive(false); // Hide from Scroll View

                _equipSlots[i].SetItem(clickedItem, clickedItem.Image.color);
                ApplyStatChange(clickedItem, true);
                return; // Stop once placed in an empty slot
            }
        }
        Debug.Log("All 6 slots are full!");
    }

    public void UnequipSlot(EquipSlot slot, Item item)
    {
        slot.ClearSlot(); // Resets the left slot back to empty gray
        item._isActive = false;
        item.gameObject.SetActive(true); // Shows the item back in the Scroll View

        ApplyStatChange(item, false);
        SortByType();
        LayoutRebuilder.ForceRebuildLayoutImmediate(_contentParent);
    }

    private void ApplyStatChange(Item item, bool isAdding)
    {
        float modifier = isAdding ? item.Value : -item.Value;
        switch (item._Type)
        {
            case Item.Type.Attack: _tempAtk += modifier; break;
            case Item.Type.Defense: _tempDef += modifier; break;
            case Item.Type.Stamina: _tempStamina += modifier; break;
        }
        UpdateText();
    }
}
