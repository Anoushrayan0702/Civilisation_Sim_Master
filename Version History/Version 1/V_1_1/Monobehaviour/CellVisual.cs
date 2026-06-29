//Version 1.1
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CellVisual : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite grassSprite;
    [SerializeField] private Sprite forestSprite;
    [SerializeField] private Sprite mountainSprite;
    [SerializeField] private Sprite freshwaterSprite;
    [SerializeField] private Sprite oceanSprite;
    [SerializeField] private Sprite desertSprite;
    private Dictionary<TerrainType, Sprite> _terrainSpriteMap;
    private Cell _cellData;
    public static Dictionary<int, Color> FactionColors = new Dictionary<int, Color>()
    {
        { -1, Color.white },   // Default color for unowned cells or invalid owner ID
        { 0, Color.red },      // Faction 0
        { 1, Color.blue },     // Faction 1
        { 2, Color.green },    // Faction 2
        { 3, Color.yellow },   // Faction 3
        // Add more faction IDs and their respective colors here
    };
    void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }
        _terrainSpriteMap = new Dictionary<TerrainType, Sprite>()
        {
            { TerrainType.Grassland, grassSprite },
            { TerrainType.Forest, forestSprite },
            { TerrainType.Mountain, mountainSprite },
            { TerrainType.Freshwater, freshwaterSprite },
            { TerrainType.Ocean, oceanSprite },
            { TerrainType.Desert, desertSprite }
        };
    }
    public void Setup(Cell cellData)
    {
        _cellData = cellData;
        // Give the Cell data object a reference back to this visual component
        _cellData.AssociatedCellVisual = this;

        // Perform initial visual updates
        UpdateVisual(_cellData.Terrain); // Update terrain sprite
        UpdateOwnerOverlay(_cellData.OwnerID); // Set initial owner color
    }
    public void UpdateOwnerOverlay(int ownerID)
    {
        if (spriteRenderer != null)
        {
            if (FactionColors.TryGetValue(ownerID, out Color factionColor))
            {
                spriteRenderer.color = factionColor;
            }
            else
            {
                spriteRenderer.color = Color.grey;
            }
        }
    }
    public void UpdateVisual(TerrainType terrain)
    {
        if (spriteRenderer == null)
        {
            Debug.LogError("SpriteRenderer not assigned to CellVisual on " + gameObject.name);
            return;
        }

        if (_terrainSpriteMap.ContainsKey(terrain))
        {
            spriteRenderer.sprite = _terrainSpriteMap[terrain];
        }
        else
        {
            Debug.LogWarning($"No sprite defined for TerrainType: {terrain}");
            spriteRenderer.sprite = null;
        }
    }
}
