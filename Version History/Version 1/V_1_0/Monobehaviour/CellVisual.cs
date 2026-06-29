//Version 1.0 (Deprecated)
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
    // Start is called before the first frame update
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
