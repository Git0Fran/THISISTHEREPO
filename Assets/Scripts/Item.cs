using NUnit.Framework;
using System.Net;
using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using UnityEngine.UI;

public class Item : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    [SerializeField]
    private Vector2Int itemSize = Vector2Int.zero; // its a vector2 that specifically stores ints, original only apparently does float so like anything works. Using it because maybe it can help determine some things at a glance cause, oh hey, vector2int, this is for that specifically
    [SerializeField]
    private float statBonus = 0;
    [SerializeField]
    private CompartmentLayout cl = null;
    [SerializeField]
    private List<Sprite> shapes = new List<Sprite>();
    [SerializeField]
    private List<Color> colors = new List<Color>();
    public enum ItemShape
    {
        Square, // Def
        Circle, // HP
        Triangle, // atk
    }


    private Canvas canvas = null;
    private RectTransform rt = null;
    private Vector2 originalLocation = Vector2.zero;
    private CanvasGroup cg = null;
    private Vector2Int grabValue = Vector2Int.zero;
    private bool placementSuccessful = false;
    private ItemShape currentShape = ItemShape.Square;

    public float StatBonus { get {return statBonus; } }
    public Vector2Int ItemSize { get { return itemSize; } }

    public Vector2Int GrabValue { get { return grabValue; } }

    private void Awake()
    {
        rt = GetComponent<RectTransform>();
        cg = GetComponent<CanvasGroup>();
    }

    private void Start()
    {
        //CalculateVisualSize(cl.CorrectedCellSize);
    }


    public void CalculateVisualSize(float boxSize)
    {
        float tileSize = boxSize / 2;

        Vector2 visualSize = (Vector2)itemSize * tileSize; // temporarily cast to a vector2 to get a float answer we can store, but leave item size as vector2int so we understand this is just the number of tiles we want the shape to occupy from a logical standpoint, as every compartment will have 2x2 concept inside it

        rt.sizeDelta = visualSize;

        /*
           
            some size delta notes

            sizeDelta adds or subtracts width and height from the space between the anchors

            Actual Size = Space Between Anchors + sizeDelta

            Positive sizeDelta makes the rectangle bigger
            Negative sizeDelta makes the rectangle smaller
            Zero sizeDelta means no additional size

            If both anchors are at the same point, there is no space between them

            In that case, then sizeDelta becomes the actual width and height of the rectangle
*/


    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        canvas = transform.GetComponentInParent<Canvas>();
        originalLocation = rt.anchoredPosition;
        cg.blocksRaycasts = false;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rt,
                                                                eventData.pressPosition, // difference between eventData.position is this gives mouse position right when pressed, other gives current position, and the way unity works, a small movement can give incorrect values for this part, so pressPosition is better
                                                                null,
                                                                out Vector2 localPoint);

        float tileSize = rt.rect.width / itemSize.x;
        float x = localPoint.x + rt.rect.width / 2;
        float y = rt.rect.height / 2 - localPoint.y;

        grabValue.x = Mathf.FloorToInt(x / tileSize);
        grabValue.y = Mathf.FloorToInt(y / tileSize);
        Debug.Log(grabValue);
        placementSuccessful = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        rt.anchoredPosition += eventData.delta / canvas.scaleFactor;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        cg.blocksRaycasts = true;
        if (!placementSuccessful)
        {
            rt.anchoredPosition = originalLocation;
        }
    }

    public void ConfirmPlacement()
    {
        placementSuccessful = true;
    }
    
    public void ChangeItemSize(int x, int y)
    {
        itemSize = new Vector2Int(x, y);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            DeleteItem();
            Debug.Log("Thanos Snap!");
        }
    }

    public void DeleteItem()
    {
        // if (expression is DataType variableName)

        if(transform.GetComponentInParent<Compartment>() is Compartment compartmentSlot)
        {
            compartmentSlot.RemoveItem(this);
        }
        else if (transform.GetComponentInParent<Inventory>() is Inventory inventorySlot)
        {
            inventorySlot.RemoveItem();
        }
        
        Destroy(this.gameObject);
    }

    public void ChangeSprite()
    {
        Image imageComponent = GetComponent<Image>();

        if (imageComponent == null)
        {
            Debug.LogError("No Image component in item");
            return;
        }
        currentShape = (ItemShape)(Random.Range(0, 3));
        imageComponent.sprite = shapes[(int)currentShape];
        imageComponent.color = colors[(int)currentShape];
    }

    public void RandomizeStat()
    {
        statBonus = Random.Range(4, 10); // code will be altered later when deciding enemy drops
    }

    // just for writing code we will do something with, then delete.
    public void RandomCode()
    {
        
    }
}
