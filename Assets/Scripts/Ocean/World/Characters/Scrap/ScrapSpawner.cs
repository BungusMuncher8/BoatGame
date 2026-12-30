
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ScrapSpawner : MonoBehaviour
{
    [Header("References")]
    public List<GameObject> scraps = new List<GameObject>();
    [SerializeField] private GameObject scrapPrefab;
    [SerializeField] private Sprite[] scrapSprites;
    [SerializeField] private LevelManager levels;
    [SerializeField] private CamSizeManager size;
    [SerializeField] private Floater floatScript;
    [SerializeField] private FishInventory inventory;

    [Header("Settings")]
    public float spawnTimeMin;
    public float spawnTimeMax;

    [Header("")]
    public float yOffsetMin;
    public float yOffsetMax;
    public float gracePeriod;

    private bool spawning = false;
    private bool canSpawn = false;

    private void Start()
    {
        StartCoroutine(Grace());
        floatScript = GetComponent<Floater>();
    }

    private IEnumerator Grace()
    {
        yield return new WaitForSeconds(gracePeriod);
        canSpawn = true;
    }

    private void Update()
    {
        if (canSpawn && !spawning)
        {
            spawning = true;
            StartCoroutine(SpawnScrap());
        }

        RemoveDestroyed();
    }

    private IEnumerator SpawnScrap()
    {
        float waitTime = Random.Range(spawnTimeMin, spawnTimeMax);
        yield return new WaitForSeconds(waitTime);

        Vector3 spawnLocation = new Vector3(
            (size.worldWidth / 2) + 2, 0, 0
        );

        var scrap = Instantiate(
            scrapPrefab,
            spawnLocation,
            Quaternion.identity
        );

        scrap.AddComponent<Floater>();

        int randomSprite = Random.Range(0, scrapSprites.Length);

        scrap.GetComponent<SpriteRenderer>().sprite = scrapSprites[randomSprite];
        scrap.GetComponent<SpriteMask>().sprite =
            scrap.GetComponent<SpriteRenderer>().sprite;

        var scrapFloater = scrap.GetComponent<Floater>();

        // Copy wave and total boat speed references
        scrapFloater.wave = floatScript.wave;
        scrapFloater.boat = floatScript.boat;

        float yOffset = Random.Range(yOffsetMin, yOffsetMax);
        scrapFloater.yOffset = yOffset;

        scrapFloater.speedMult = floatScript.speedMult;
        scrapFloater.defaultSpeed = floatScript.defaultSpeed;

        scraps.Add(scrap);

        spawning = false;
    }

    public void Restart()
    {
        for (int i = 0; i < scraps.Count; i++)
        {
            Destroy(scraps[i]);
            scraps.RemoveAt(i);
            i--;
        }

        StartCoroutine(Grace());
    }

    private void RemoveDestroyed()
    {
        for (int i = scraps.Count - 1; i >= 0; i--)
        {
            if (scraps[i] == null)
            {
                scraps.RemoveAt(i);
            }
        }
    }
}
