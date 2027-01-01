
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FishSpawner : MonoBehaviour
{
    [SerializeField] public List<GameObject> fish = new List<GameObject>();
    [SerializeField] private GameObject fishPrefab;
    [SerializeField] private GameObject player;
    [SerializeField] private GameObject bobber;
    [SerializeField] private Camera cam;
    [SerializeField] private Vector2 spawnLocation;

    [Header("Boat Speed")]
    [SerializeField] private SpeedManager boat;

    public int maxNumOfFish;

    [SerializeField] public bool shouldBeSpawning;

    public bool isCity;
    public float waitTime;
    public float knotMult;

    private void Update()
    {

    }

    public void SpawnFish(int spawnAmount)
    {
        for (int i = 0; i < spawnAmount; i++)
        {
            int side = 1;

            float speedTemp = Random.Range(0.3f, 3);

            if (speedTemp > 3)
            {
                side = 0;
            }

            if (side == 0)
            {
                float outside = cam.transform.position.x +
                    cam.GetComponent<CamSizeManager>().worldWidth / 2;

                spawnLocation = new Vector2(
                    outside + 4,
                    Random.Range(-7, -1)
                );
            }
            else if (side == 1)
            {
                float outside = cam.transform.position.x +
                    cam.GetComponent<CamSizeManager>().worldWidth / 2;

                spawnLocation = new Vector2(
                    outside + 4,
                    Random.Range(-7, -1)
                );
            }

            var fishs = Instantiate(
                fishPrefab,
                spawnLocation,
                Quaternion.identity
            );

            var fishScript = fishs.GetComponent<Fish>();

            fishScript.bobber = bobber.transform;

            // Assign SpeedManager instead of FishEngineReal
            fishScript.boat = boat;

            fishScript.GetComponent<FloaterMovement>().enabled = false;

            fishScript.speed = speedTemp;
            fishScript.cam = cam;
            fishScript.camSizeManager = cam.GetComponent<CamSizeManager>();

            fishs.GetComponent<FloaterMovement>().cam = cam;

            fish.Add(fishs);
        }
    }

    public void StartFishy()
    {
        shouldBeSpawning = true;

        maxNumOfFish = 10;

        StartCoroutine(FishySpawning());
    }

    public IEnumerator FishySpawning()
    {
        while (shouldBeSpawning)
        {
            waitTime = Random.Range(3, 7);

            // Use total boat knots, including sail bonuses
            float boatKnots = boat != null ? boat.knots : 0f;

            waitTime -= boatKnots * knotMult;

            if (waitTime < 0)
            {
                waitTime = 0;
            }

            yield return new WaitForSeconds(waitTime);

            if (fish.Count < maxNumOfFish)
            {
                SpawnFish(1);
            }
        }

        yield return null;
    }
}
