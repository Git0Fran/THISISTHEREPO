using Unity.VisualScripting;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Item : MonoBehaviour
{
    public enum Type
    {
        Attack,
        Stamina,
        Defense,
    }

    private float _value;
    private float _level;
    private Type _type;
    private Image _image;
    public Image Image { get { return _image; } }

    private InventorySystem _inventory;

    public bool _isActive;

    public float Value { get { return _value; } }
    public float Level { get { return _level; } }
    public Type _Type { get { return _type; } }

    [Header("Different sprites")]
    [SerializeField] private List<Color> _colors = new List<Color>();
    [SerializeField] private TMP_Text _levelText;

    void Awake()
    {
        _image = GetComponent<Image>();
        _isActive = false;
        Button btn = GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.AddListener(OnItemClicked);
        }
    }

    public Item SpawnThisItem(InventorySystem inventory, Transform contentParent, Type type, float level)
    {
        Item spawnedItem = Instantiate(this, contentParent);
        spawnedItem._inventory = inventory;
        if (spawnedItem._image != null && (int)type < _colors.Count)
        {
            spawnedItem._image.color = _colors[(int)type];
        }
        spawnedItem._type = type;
        spawnedItem._level = level;
        spawnedItem._value = level * 10;
        if (spawnedItem._levelText != null)
        {
            spawnedItem._levelText.text = $"{type}:\tLv.{level}";
        }
        return spawnedItem;
    }

    public void OnItemClicked()
    {
        if (_inventory != null)
        {
            _inventory.EquipItem(this);
        }
    }
}
