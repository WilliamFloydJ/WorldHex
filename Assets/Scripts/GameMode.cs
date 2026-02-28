using UnityEngine;
using System.Collections.Generic;
using System.Linq;


public class GameMode : MonoBehaviour
{
    public GameObject hex;
    public int gridX = 10;
    public int gridY = 10;
    public int genIterations = 5;
    public float hexWidth = 1.732f;   // Width of hex (point to point)
    public float hexHeight = 2f;      // Height of hex (flat to flat)
    public List<GameObject> hexArray = new List<GameObject>();
    public List<List<GameObject>> gridArray = new List<List<GameObject>>();
    public List<List<GameObject>> continentArray = new List<List<GameObject>>();
    public List<List<GameObject>> oceanArray = new List<List<GameObject>>();
    private bool isColored = false;
    private Dictionary<GameObject, Color> originalColors = new Dictionary<GameObject, Color>();
    public GameObject GrassTerrain;
    public GameObject WaterTerrain;
    public GameObject MountainTerrain;
    public GameObject DesertTerrain;
    public GameObject MainCamera;
    public GameObject LocalCamera;

    // Tectonic movement settings
    public int movementSteps = 10;
    public int elevationThreshold = 3;
    public float hardnessSimilarityThreshold = 0.15f;
    private List<float> continentHardness = new List<float>();
    private List<int> continentDirection = new List<int>();

    // Biome generation settings
    [Range(0f, 1f)]
    public float edgeMountainChance = 0.15f;  // Chance for edge hexes to become mountains
    [Range(0f, 1f)]
    public float desertChance = 0.3f;         // Chance for inland hexes to become deserts
    public int minDistanceFromWaterForDesert = 2;  // Minimum hex distance from water to form desert

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        SpawnMap();
        GenerateTerrain();
        SimulateTectonics();
        GenerateBiomes();
    }

    void SpawnMap()
    {
        float xOffset = (hexWidth * gridX) / 2f;
        float yOffset = ((hexHeight * gridY) * 0.75f) / 2f;
        for (int x = 0; x < gridX; x++)
        {
            gridArray.Add(new List<GameObject>());
            for (int y = 0; y < gridY; y++)
            {
                // Offset every other column by half the hex height
                float xPos = x *  hexWidth + (y % 2) * hexWidth * 0.5f;
                float yPos = y * hexHeight * 0.75f;

                GameObject hexInst = Instantiate(hex, new Vector3(xPos - xOffset, yPos - yOffset, 0), Quaternion.identity);
                hexInst.GetComponent<Hex>().pos = new Vector2(x,y);
                hexArray.Add(hexInst);
                gridArray[x].Add(hexInst);
            }
        }
        Shuffle(hexArray);
    }

    void GenerateTerrain()
    {
        for(int x = 0; x < genIterations; x++)
        {
            List<GameObject> newHexArray = new List<GameObject>();
            foreach (GameObject hex in hexArray)
            {
                Hex hexComp = hex.GetComponent<Hex>();
                if (hexComp.terrainType == "")
                {
                    List<GameObject> waterSurroundings = GetSurroundings(hex).Where(h=>h.GetComponent<Hex>().terrainType == "Water").ToList();
                    if(waterSurroundings.Count > 0)
                    {
                        int randomWater = Random.Range(0, waterSurroundings.Count);
                        int ocean = waterSurroundings[randomWater].GetComponent<Hex>().ocean;
                        ChangeTerrainWater(WaterTerrain, hexComp, newHexArray, ocean);
                    }
                    else if (oceanArray.Count == 0)
                    {
                        // Create the first ocean
                        oceanArray.Add(new List<GameObject>());
                        ChangeTerrainWater(WaterTerrain, hexComp, newHexArray, 0);
                    }
                    else if (Random.Range(0, 10000) < 1)
                    {
                        // Rarely create a new ocean (like continents)
                        oceanArray.Add(new List<GameObject>());
                        ChangeTerrainWater(WaterTerrain, hexComp, newHexArray, oceanArray.Count - 1);
                    }
                    else
                    {
                        // Join the first ocean by default
                        ChangeTerrainWater(WaterTerrain, hexComp, newHexArray, 0);
                    }
                }
                else if(hexComp.terrainType == "Water")
                {
                    bool changed = false;
                    if (Random.Range(0, 10000) < 1)
                    {
                        continentArray.Add(new List<GameObject>());
                        ChangeTerrain(GrassTerrain, hexComp, newHexArray, continentArray.Count - 1);
                        changed = true;
                    }
                    else
                    {
                        List<GameObject> surroundings = GetSurroundings(hex).Where(h=>h.GetComponent<Hex>().terrainType == "Grass").ToList();
                        if(surroundings.Count > 0)
                        {
                            int grassCount = surroundings.Count;
                            if (Random.Range(0, 12) <= grassCount)
                            {
                                int randomGrass = Random.Range(0, grassCount);
                                int continent = surroundings[randomGrass].GetComponent<Hex>().continent;
                                ChangeTerrain(GrassTerrain, hexComp, newHexArray, continent);
                                changed = true;
                            }
                        }
                    }
                    if (!changed)
                    {
                        newHexArray.Add(hex);
                    }
                }
                else
                {
                    newHexArray.Add(hex);
                }
            }
            Shuffle(newHexArray);
            hexArray = newHexArray;
        }
    }

    List<GameObject> GetSurroundings(GameObject hex)
    {
        Hex hexComp = hex.GetComponent<Hex>();
        Vector2 pos = hexComp.pos;
        List<GameObject> surroundings = new List<GameObject>();
        for (int x = 0; x < 6; x++)
        {
            int xOffset = 0;
            int yOffset = 0;
            switch (x)
            {
                case 0: xOffset = 1; yOffset = 0; break; // Right
                case 1: xOffset = 1; yOffset = -1; break; // Upper Right
                case 2: xOffset = 0; yOffset = -1; break; // Upper Left
                case 3: xOffset = -1; yOffset = 0; break; // Left
                case 4: xOffset = -1; yOffset = 1; break; // Lower Left
                case 5: xOffset = 0; yOffset = 1; break; // Lower Right
            }
            int newX = (int)pos.x + xOffset;
            int newY = (int)pos.y + yOffset;
            if (newX >= 0 && newX < gridX && newY >= 0 && newY < gridY)
            {
                surroundings.Add(gridArray[newX][newY]);
            }
        }
        return surroundings;
    }

    List<string> GetSurroundingTypes(GameObject hex)
    {
        List<GameObject> surroundings = GetSurroundings(hex);
        List<string> surroundingTypes = new List<string>();
        foreach (GameObject surrounding in surroundings)
        {
            surroundingTypes.Add(surrounding.GetComponent<Hex>().terrainType);
        }
        return surroundingTypes;
    }
    void ChangeTerrain(GameObject terrain, Hex hex, List<GameObject> newHexArray, int continent)
    {
        GameObject newHex = hex.ChangeTerrain(terrain, continent, -1);
        if (continent != -1)
        {
            continentArray[continent].Add(newHex);
        }

        gridArray[(int)hex.pos.x][(int)hex.pos.y] = newHex;
        newHexArray.Add(newHex);
    }

    void ChangeTerrainWater(GameObject terrain, Hex hex, List<GameObject> newHexArray, int ocean)
    {
        GameObject newHex = hex.ChangeTerrain(terrain, -1, ocean);
        if (ocean != -1)
        {
            oceanArray[ocean].Add(newHex);
        }

        gridArray[(int)hex.pos.x][(int)hex.pos.y] = newHex;
        newHexArray.Add(newHex);
    }

    void GenerateBiomes()
    {
        // First pass: Generate mountains on continent edges
        GenerateEdgeMountains();

        // Second pass: Generate deserts away from water
        GenerateDeserts();
    }

    void GenerateEdgeMountains()
    {
        List<(Vector2Int pos, int continent)> mountainCandidates = new List<(Vector2Int, int)>();

        // Find all grass hexes on continent edges (adjacent to water)
        for (int x = 0; x < gridX; x++)
        {
            for (int y = 0; y < gridY; y++)
            {
                GameObject hexObj = gridArray[x][y];
                Hex hexComp = hexObj.GetComponent<Hex>();

                if (hexComp.terrainType == "Grass")
                {
                    List<GameObject> surroundings = GetSurroundings(hexObj);
                    bool hasWaterNeighbor = surroundings.Any(h => h.GetComponent<Hex>().terrainType == "Water");

                    if (hasWaterNeighbor && Random.Range(0f, 1f) < edgeMountainChance)
                    {
                        mountainCandidates.Add((new Vector2Int(x, y), hexComp.continent));
                    }
                }
            }
        }

        // Convert candidates to mountains
        foreach (var candidate in mountainCandidates)
        {
            GameObject hexObj = gridArray[candidate.pos.x][candidate.pos.y];
            Hex hexComp = hexObj.GetComponent<Hex>();

            GameObject newHex = hexComp.ChangeTerrain(MountainTerrain, candidate.continent, -1);
            newHex.GetComponent<Hex>().elevation = 1;
            gridArray[candidate.pos.x][candidate.pos.y] = newHex;

            // Update continent array
            if (candidate.continent >= 0 && candidate.continent < continentArray.Count)
            {
                continentArray[candidate.continent].Remove(hexObj);
            }
        }
    }

    void GenerateDeserts()
    {
        // Calculate distance from water for each hex
        Dictionary<Vector2Int, int> distanceFromWater = new Dictionary<Vector2Int, int>();
        Queue<Vector2Int> queue = new Queue<Vector2Int>();

        // Initialize: water hexes have distance 0
        for (int x = 0; x < gridX; x++)
        {
            for (int y = 0; y < gridY; y++)
            {
                Vector2Int pos = new Vector2Int(x, y);
                Hex hexComp = gridArray[x][y].GetComponent<Hex>();

                if (hexComp.terrainType == "Water")
                {
                    distanceFromWater[pos] = 0;
                    queue.Enqueue(pos);
                }
                else
                {
                    distanceFromWater[pos] = int.MaxValue;
                }
            }
        }

        // BFS to calculate distances
        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            int currentDist = distanceFromWater[current];

            GameObject currentHex = gridArray[current.x][current.y];
            List<GameObject> neighbors = GetSurroundings(currentHex);

            foreach (GameObject neighbor in neighbors)
            {
                Hex neighborComp = neighbor.GetComponent<Hex>();
                Vector2Int neighborPos = new Vector2Int((int)neighborComp.pos.x, (int)neighborComp.pos.y);

                if (distanceFromWater[neighborPos] > currentDist + 1)
                {
                    distanceFromWater[neighborPos] = currentDist + 1;
                    queue.Enqueue(neighborPos);
                }
            }
        }

        // Convert inland grass hexes to deserts
        List<(Vector2Int pos, int continent)> desertCandidates = new List<(Vector2Int, int)>();

        for (int x = 0; x < gridX; x++)
        {
            for (int y = 0; y < gridY; y++)
            {
                Vector2Int pos = new Vector2Int(x, y);
                GameObject hexObj = gridArray[x][y];
                Hex hexComp = hexObj.GetComponent<Hex>();

                if (hexComp.terrainType == "Grass" && distanceFromWater[pos] >= minDistanceFromWaterForDesert)
                {
                    // Higher chance of desert the further from water
                    float distanceMultiplier = Mathf.Min((float)distanceFromWater[pos] / minDistanceFromWaterForDesert, 2f);
                    if (Random.Range(0f, 1f) < desertChance * distanceMultiplier)
                    {
                        desertCandidates.Add((pos, hexComp.continent));
                    }
                }
            }
        }

        // Convert candidates to deserts
        foreach (var candidate in desertCandidates)
        {
            GameObject hexObj = gridArray[candidate.pos.x][candidate.pos.y];
            Hex hexComp = hexObj.GetComponent<Hex>();

            GameObject newHex = hexComp.ChangeTerrain(DesertTerrain, candidate.continent, -1);
            gridArray[candidate.pos.x][candidate.pos.y] = newHex;

            // Update continent array - replace old hex with new one
            if (candidate.continent >= 0 && candidate.continent < continentArray.Count)
            {
                continentArray[candidate.continent].Remove(hexObj);
                continentArray[candidate.continent].Add(newHex);
            }
        }
    }

    void SimulateTectonics()
    {
        // Initialize hardness and direction for each continent
        for (int i = 0; i < continentArray.Count; i++)
        {
            continentHardness.Add(Random.Range(0f, 1f));
            continentDirection.Add(Random.Range(0, 6));
        }

        // Run all tectonic movement steps automatically
        for (int step = 0; step < movementSteps; step++)
        {
            MoveContinentsStep();
        }
    }

    Vector2Int GetHexDirectionOffset(int dirIndex, bool evenRow)
    {
        // Hex grid offsets depend on whether we're on an even or odd row
        if (evenRow)
        {
            switch (dirIndex)
            {
                case 0: return new Vector2Int(1, 0);   // Right
                case 1: return new Vector2Int(0, -1);  // Upper Right
                case 2: return new Vector2Int(-1, -1); // Upper Left
                case 3: return new Vector2Int(-1, 0);  // Left
                case 4: return new Vector2Int(-1, 1);  // Lower Left
                case 5: return new Vector2Int(0, 1);   // Lower Right
                default: return Vector2Int.zero;
            }
        }
        else
        {
            switch (dirIndex)
            {
                case 0: return new Vector2Int(1, 0);   // Right
                case 1: return new Vector2Int(1, -1);  // Upper Right
                case 2: return new Vector2Int(0, -1);  // Upper Left
                case 3: return new Vector2Int(-1, 0);  // Left
                case 4: return new Vector2Int(0, 1);   // Lower Left
                case 5: return new Vector2Int(1, 1);   // Lower Right
                default: return Vector2Int.zero;
            }
        }
    }

    int GetOppositeDirection(int dir)
    {
        return (dir + 3) % 6;
    }

    void MoveContinentsStep()
    {
        // Track changes to apply after processing all continents
        List<(Vector2Int pos, int continent, bool toGrass, int newElevation)> changes = new List<(Vector2Int, int, bool, int)>();
        List<(Vector2Int pos, int newElevation, bool toMountain)> elevationChanges = new List<(Vector2Int, int, bool)>();

        for (int c = 0; c < continentArray.Count; c++)
        {
            if (continentArray[c].Count == 0) continue;

            int direction = continentDirection[c];
            float hardness = continentHardness[c];

            // Get current continent hexes (copy to avoid modification during iteration)
            List<GameObject> currentHexes = continentArray[c].Where(h => h != null).ToList();

            // Find leading edge hexes and process expansion
            foreach (GameObject hex in currentHexes)
            {
                Hex hexComp = hex.GetComponent<Hex>();
                if (hexComp.terrainType != "Grass") continue;

                Vector2Int pos = new Vector2Int((int)hexComp.pos.x, (int)hexComp.pos.y);
                bool evenRow = pos.y % 2 == 0;
                Vector2Int offset = GetHexDirectionOffset(direction, evenRow);
                Vector2Int targetPos = pos + offset;

                // Check bounds
                if (targetPos.x < 0 || targetPos.x >= gridX || targetPos.y < 0 || targetPos.y >= gridY)
                    continue;

                GameObject targetHex = gridArray[targetPos.x][targetPos.y];
                Hex targetComp = targetHex.GetComponent<Hex>();

                // Check if this hex is on leading edge (target is not same continent grass)
                if (targetComp.terrainType == "Grass" && targetComp.continent == c)
                    continue;

                if (targetComp.terrainType == "Water")
                {
                    // Expand into water
                    changes.Add((targetPos, c, true, 0));
                }
                else if (targetComp.terrainType == "Grass" && targetComp.continent != c)
                {
                    // Collision with another continent
                    int otherContinent = targetComp.continent;
                    float otherHardness = continentHardness[otherContinent];
                    float hardnessDiff = Mathf.Abs(hardness - otherHardness);

                    if (hardnessDiff < hardnessSimilarityThreshold)
                    {
                        // Similar hardness - increase elevation
                        int newElevation = targetComp.elevation + 1;
                        bool toMountain = newElevation >= elevationThreshold;
                        elevationChanges.Add((targetPos, newElevation, toMountain));
                    }
                    else if (hardness > otherHardness)
                    {
                        // This continent is harder - take over the hex
                        changes.Add((targetPos, c, true, targetComp.elevation));
                    }
                    // else: other continent is harder, this one can't push through
                }
                else if (targetComp.terrainType == "Mountain")
                {
                    // Colliding with mountain - increase its elevation further
                    int newElevation = targetComp.elevation + 1;
                    elevationChanges.Add((targetPos, newElevation, true));
                }
            }

            // Find trailing edge and convert to water
            // Only convert hexes that have water directly behind them (true trailing boundary)
            int oppositeDir = GetOppositeDirection(direction);
            foreach (GameObject hex in currentHexes)
            {
                Hex hexComp = hex.GetComponent<Hex>();
                if (hexComp.terrainType != "Grass") continue;

                Vector2Int pos = new Vector2Int((int)hexComp.pos.x, (int)hexComp.pos.y);
                bool evenRow = pos.y % 2 == 0;
                Vector2Int offset = GetHexDirectionOffset(oppositeDir, evenRow);
                Vector2Int behindPos = pos + offset;

                bool isTrailingEdge = false;

                // Check if behind is outside bounds - this is trailing edge
                if (behindPos.x < 0 || behindPos.x >= gridX || behindPos.y < 0 || behindPos.y >= gridY)
                {
                    isTrailingEdge = true;
                }
                else
                {
                    GameObject behindHex = gridArray[behindPos.x][behindPos.y];
                    Hex behindComp = behindHex.GetComponent<Hex>();
                    // Only mark as trailing edge if behind is water (true continent boundary)
                    // This ensures the continent moves as a whole without breaking apart
                    if (behindComp.terrainType == "Water")
                    {
                        isTrailingEdge = true;
                    }
                }

                if (isTrailingEdge)
                {
                    // Convert trailing edge to water
                    changes.Add((pos, c, false, 0));
                }
            }
        }

        // Apply elevation changes
        foreach (var change in elevationChanges)
        {
            GameObject hexObj = gridArray[change.pos.x][change.pos.y];
            Hex hexComp = hexObj.GetComponent<Hex>();

            if (change.toMountain && hexComp.terrainType != "Mountain")
            {
                // Convert to mountain
                GameObject newHex = hexComp.ChangeTerrain(MountainTerrain, hexComp.continent, -1);
                newHex.GetComponent<Hex>().elevation = change.newElevation;
                gridArray[change.pos.x][change.pos.y] = newHex;
            }
            else
            {
                hexComp.elevation = change.newElevation;
            }
        }

        // Apply terrain changes
        foreach (var change in changes)
        {
            GameObject hexObj = gridArray[change.pos.x][change.pos.y];
            Hex hexComp = hexObj.GetComponent<Hex>();

            if (change.toGrass)
            {
                // Convert to grass and join continent
                if (hexComp.terrainType != "Grass")
                {
                    GameObject newHex = hexComp.ChangeTerrain(GrassTerrain, change.continent, -1);
                    newHex.GetComponent<Hex>().elevation = change.newElevation;
                    gridArray[change.pos.x][change.pos.y] = newHex;
                    continentArray[change.continent].Add(newHex);
                }
                else if (hexComp.continent != change.continent)
                {
                    // Just change continent ownership
                    hexComp.continent = change.continent;
                    continentArray[change.continent].Add(hexObj);
                }
            }
            else
            {
                // Convert to water
                if (hexComp.terrainType == "Grass")
                {
                    GameObject newHex = hexComp.ChangeTerrain(WaterTerrain, -1, 0);
                    gridArray[change.pos.x][change.pos.y] = newHex;
                    if (oceanArray.Count > 0)
                    {
                        oceanArray[0].Add(newHex);
                    }
                }
            }
        }

        // Clean up destroyed references from continent arrays
        for (int c = 0; c < continentArray.Count; c++)
        {
            continentArray[c] = continentArray[c].Where(h => h != null && h.GetComponent<Hex>().terrainType == "Grass" && h.GetComponent<Hex>().continent == c).ToList();
        }
    }

    public static void Shuffle<T>(List<T> list)
    {
        int n = list.Count;
        for (int i = 0; i < n; i++)
        {
            // Pick a random index from the current position to the end
            int r = Random.Range(i, n); // Unity's Random.Range for ints is max-exclusive, so this is correct

            // Swap the elements
            T temp = list[i];
            list[i] = list[r];
            list[r] = temp;
        }
    }

    // Update is called once per frame
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Space))
        {
            if (isColored)
            {
                // Restore original colors
                foreach (var kvp in originalColors)
                {
                    if (kvp.Key != null)
                    {
                        kvp.Key.GetComponent<SpriteRenderer>().color = kvp.Value;
                    }
                }
                originalColors.Clear();
                isColored = false;
            }
            else
            {
                // Store original colors and apply new colors
                originalColors.Clear();

                // Color continents
                float hueStep = 1f / Mathf.Max(continentArray.Count, 1);
                float startHue = Random.Range(0f, 1f);

                for (int i = 0; i < continentArray.Count; i++)
                {
                    float hue = (startHue + i * hueStep) % 1f;
                    Color color = Color.HSVToRGB(hue, 0.8f, 0.9f);

                    foreach (GameObject hex in continentArray[i])
                    {
                        if (hex != null)
                        {
                            SpriteRenderer sr = hex.GetComponent<SpriteRenderer>();
                            originalColors[hex] = sr.color;
                            sr.color = color;
                        }
                    }
                }

                // Color oceans - iterate through gridArray to find water hexes
                float oceanHueStep = 1f / Mathf.Max(oceanArray.Count, 1);
                float oceanStartHue = Random.Range(0f, 1f);

                for (int x = 0; x < gridX; x++)
                {
                    for (int y = 0; y < gridY; y++)
                    {
                        GameObject hexObj = gridArray[x][y];
                        Hex hexComp = hexObj.GetComponent<Hex>();
                        if (hexComp.terrainType == "Water")
                        {
                            SpriteRenderer sr = hexObj.GetComponent<SpriteRenderer>();
                            originalColors[hexObj] = sr.color;
                            float hue = (oceanStartHue + hexComp.ocean * oceanHueStep) % 1f;
                            Color color = Color.HSVToRGB(hue, 0.8f, 0.9f);
                            sr.color = color;
                        }
                    }
                }

                isColored = true;
            }
        }
    }
}
