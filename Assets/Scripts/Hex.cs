using UnityEngine;

public class Hex : MonoBehaviour
{
    public Vector2 pos;
    public string terrainType = null;
    public int elevation = 0;
    public int continent = 0;
    public int ocean = 0;

    public GameObject ChangeTerrain(GameObject newTerrain, int newContinent = -1, int newOcean = -1)
    {
        GameObject terrain = Instantiate(newTerrain, transform.position, Quaternion.identity);
        terrain.GetComponent<Hex>().pos = pos;
        terrain.GetComponent<Hex>().elevation = elevation;
        terrain.GetComponent<Hex>().continent = newContinent != -1 ? newContinent : continent;
        terrain.GetComponent<Hex>().ocean = newOcean != -1 ? newOcean : ocean;
        Destroy(gameObject);
        return terrain;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
