using UnityEngine;
using UnityEngine.InputSystem; // accessing new input system

public class ItemSpawner : MonoBehaviour
{
    [SerializeField]
    private Item item = null;
    [SerializeField]
    private InventoryLayout inventoryLayout = null;
    [SerializeField]
    private int spawnCount = 1;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current.periodKey.wasPressedThisFrame)
        {
            Debug.Log("Period Key was pressed!");
            SpawnItems();
        }
    }

    private void SpawnItems()   
    {
        for(int i = 0; i < spawnCount; i++)
        {
            Item createdItem = Instantiate(item);
            // we decided to make all items 2x2 at the moment so below code is commented out and a new one is made
            // createdItem.ChangeItemSize(Random.Range(1, 3), Random.Range(1, 3)); // Remember,max value itself is not included
            createdItem.ChangeItemSize(2, 2);
            createdItem.ChangeSprite();
            createdItem.RandomizeStat();
            Debug.Log($"Item's stat is: {createdItem.StatBonus}");

            bool hasSpace = inventoryLayout.AddItem(createdItem);

            if(!hasSpace)
            {
                Destroy(createdItem.gameObject);
                // if we do Destroy(createdItem), it destroys only the Item component, leaving the GameObject behind.
                // Destroy(createdItem.gameObject) destroys the entire GameObject and all its attached components.
            }
        }
    }
}
