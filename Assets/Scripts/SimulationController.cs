using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class SimulationManager : MonoBehaviour
{
    [Header("Map Settings")]
    public int width = 20;
    public int height = 20;
    public GameObject tilePrefab;

    [Header("Simulation Settings")]
    public float turnDuration = 0.5f;

    [Header("Population")]
    public int startRabbits = 20;
    public int startWolvesMale = 5;
    public int startWolvesFemale = 5;

    [Header("Prefabs")]
    public GameObject rabbitPrefab;
    public GameObject wolfMalePrefab;
    public GameObject wolfFemalePrefab;

    [System.Serializable]
    public struct StopCondition
    {
        public string name;
        public EntityType targetType;
        public ComparisonMode mode;
        public int threshold;
    }

    public enum EntityType
    {
        Rabbit, WolfMale, WolfFemale
    }

    public enum ComparisonMode { LessThan, GreaterThan, Equals }

    [Header("Stop Conditions")]
    public List<StopCondition> stopConditions = new List<StopCondition>();

    private List<Entity>[,] grid;
    private List<Entity> allEntities = new List<Entity>();
    private float timer;
    private bool isStoped = false;

    void Awake()
    {
        InitGrid();
        CreateVisualGrid();
    }

    void Start()
    {
        SpawnInitialPopulation();
    }

    void Update()
    {
        if (isStoped) return;

        timer += Time.deltaTime;
        if (timer >= turnDuration)
        {
            timer = 0;
            ProcessTurn();
            CheckStopConditions();
        }
    }

    void InitGrid()
    {
        grid = new List<Entity>[width, height];
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                grid[x, y] = new List<Entity>();
    }

    void CreateVisualGrid()
    {
        if (tilePrefab == null) return;

        GameObject boardHolder = new GameObject("Board");
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                GameObject tile = Instantiate(tilePrefab, new Vector3(x, y, 0), Quaternion.identity);
                tile.transform.SetParent(boardHolder.transform);
                var sr = tile.GetComponent<SpriteRenderer>();
                sr.color = ((x + y) % 2 == 1) ? new Color(0.9f, 0.9f, 0.9f) : Color.white;
            }
        }
    }

    void SpawnInitialPopulation()
    {
        for (int i = 0; i < startRabbits; i++) CreateRandomUnique(EntityType.Rabbit);
        for (int i = 0; i < startWolvesMale; i++) CreateRandomUnique(EntityType.WolfMale);
        for (int i = 0; i < startWolvesFemale; i++) CreateRandomUnique(EntityType.WolfFemale);
    }

    void CreateRandomUnique(EntityType type)
    {
        int x = 0;
        int y = 0;
        bool found = false;
        int attempts = 0;

        while (attempts < 100)
        {
            x = Random.Range(0, width);
            y = Random.Range(0, height);

            if (grid[x, y].Count == 0)
            {
                found = true;
                break;
            }
            attempts++;
        }

        if (found) CreateEntity(type, x, y);
    }

    void CreateEntity(EntityType type, int x, int y)
    {
        if (allEntities.Count > 400) return;

        GameObject prefabToSpawn = null;
        switch (type)
        {
            case EntityType.Rabbit: prefabToSpawn = rabbitPrefab; break;
            case EntityType.WolfMale: prefabToSpawn = wolfMalePrefab; break;
            case EntityType.WolfFemale: prefabToSpawn = wolfFemalePrefab; break;
        }

        if (prefabToSpawn == null) return;

        GameObject go = Instantiate(prefabToSpawn);
        Entity entity = go.GetComponent<Entity>();

        if (entity != null)
        {
            entity.Setup(type, x, y);
            allEntities.Add(entity);

            if (!IsOutOfBounds(x, y))
                grid[x, y].Add(entity);
        }
    }

    void ProcessTurn()
    {
        foreach (var e in allEntities) e.HasMoved = false;

        var rabbits = allEntities.FindAll(e => e.Type == EntityType.Rabbit);
        foreach (var r in rabbits)
        {
            if (r.Energy <= -999) continue;
            MoveRabbit(r);
            if (Random.value < 0.2f) CreateEntity(EntityType.Rabbit, r.X, r.Y);
        }

        var wolves = allEntities.FindAll(e => e.Type != EntityType.Rabbit);
        foreach (var w in wolves)
        {
            if (w.Energy <= 0) continue;

            MoveWolf(w);
            WolfInteraction(w);

            w.Energy -= 0.1f;
            if (w.Energy <= 0) KillEntity(w);

            w.UpdateVisuals();
        }
    }

    void MoveRabbit(Entity r)
    {
        int dx = Random.Range(-1, 2);
        int dy = Random.Range(-1, 2);
        int newX = Mathf.Clamp(r.X + dx, 0, width - 1);
        int newY = Mathf.Clamp(r.Y + dy, 0, height - 1);

        MoveEntityInternal(r, newX, newY);
        r.UpdateVisuals();
    }

    void MoveWolf(Entity w)
    {
        var neighbors = GetNeighbors(w.X, w.Y);
        Vector2Int target = new Vector2Int(-1, -1);
        bool foundPrey = false;

        foreach (var pos in neighbors)
        {
            if (grid[pos.x, pos.y].Exists(e => e.Type == EntityType.Rabbit && e.Energy > -999))
            {
                target = pos;
                foundPrey = true;
                break;
            }
        }

        if (!foundPrey && w.Type == EntityType.WolfMale)
        {
            foreach (var pos in neighbors)
            {
                if (grid[pos.x, pos.y].Exists(e => e.Type == EntityType.WolfFemale))
                {
                    target = pos;
                    break;
                }
            }
        }

        if (target.x != -1)
            MoveEntityInternal(w, target.x, target.y);
        else
        {
            int dx = Random.Range(-1, 2);
            int dy = Random.Range(-1, 2);
            int newX = Mathf.Clamp(w.X + dx, 0, width - 1);
            int newY = Mathf.Clamp(w.Y + dy, 0, height - 1);
            MoveEntityInternal(w, newX, newY);
        }
        w.UpdateVisuals();
    }

    void WolfInteraction(Entity w)
    {
        var cell = grid[w.X, w.Y];
        var prey = cell.Find(e => e.Type == EntityType.Rabbit && e.Energy > -999);

        if (prey != null)
        {
            w.Energy += 1.0f;
            KillEntity(prey);
            return;
        }

        if (w.Type == EntityType.WolfMale)
        {
            var partner = cell.Find(e => e.Type == EntityType.WolfFemale);
            if (partner != null)
            {
                EntityType childType = (Random.value > 0.5f) ? EntityType.WolfMale : EntityType.WolfFemale;
                CreateEntity(childType, w.X, w.Y);
            }
        }
    }

    void MoveEntityInternal(Entity e, int newX, int newY)
    {
        if (IsOutOfBounds(newX, newY)) return;

        grid[e.X, e.Y].Remove(e);
        e.X = newX;
        e.Y = newY;
        grid[newX, newY].Add(e);
    }

    void KillEntity(Entity e)
    {
        e.Energy = -1000;
        if (!IsOutOfBounds(e.X, e.Y)) grid[e.X, e.Y].Remove(e);
        allEntities.Remove(e);
        Destroy(e.gameObject);
    }

    void CheckStopConditions()
    {
        int rabbits = allEntities.Count(e => e.Type == EntityType.Rabbit);
        int wolvesM = allEntities.Count(e => e.Type == EntityType.WolfMale);
        int wolvesF = allEntities.Count(e => e.Type == EntityType.WolfFemale);

        foreach (var condition in stopConditions)
        {
            int currentCount = 0;
            switch (condition.targetType)
            {
                case EntityType.Rabbit: currentCount = rabbits; break;
                case EntityType.WolfMale: currentCount = wolvesM; break;
                case EntityType.WolfFemale: currentCount = wolvesF; break;
            }

            bool met = false;
            switch (condition.mode)
            {
                case ComparisonMode.LessThan: if (currentCount < condition.threshold) met = true; break;
                case ComparisonMode.GreaterThan: if (currentCount > condition.threshold) met = true; break;
                case ComparisonMode.Equals: if (currentCount == condition.threshold) met = true; break;
            }

            if (met)
            {
                Debug.Log($"STOPPED: {condition.name}");
                isStoped = true;
                break;
            }
        }
    }

    List<Vector2Int> GetNeighbors(int cx, int cy)
    {
        List<Vector2Int> list = new List<Vector2Int>();
        for (int x = cx - 1; x <= cx + 1; x++)
        {
            for (int y = cy - 1; y <= cy + 1; y++)
            {
                if (x == cx && y == cy) continue;
                if (!IsOutOfBounds(x, y)) list.Add(new Vector2Int(x, y));
            }
        }
        return list;
    }

    bool IsOutOfBounds(int x, int y)
    {
        return x < 0 || x >= width || y < 0 || y >= height;
    }
}