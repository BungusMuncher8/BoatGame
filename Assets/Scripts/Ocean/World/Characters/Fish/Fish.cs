
using UnityEngine;

public class Fish : MonoBehaviour
{
    [SerializeField] private SpriteRenderer fishSwimRender;
    [SerializeField] private SpriteMask mask;

    private float size;
    public CamSizeManager camSizeManager;

    public Transform bobber;

    [Header("Boat Speed")]
    public SpeedManager boat;
    public float knotsMultiplier = 0.1f;

    public float randomY;
    public int swimDirection;
    public float leftX;
    public float rightX;
    public float speed;

    [SerializeField] public bool shouldFlip = true;

    public Camera cam;
    public bool shouldBeDestroyed;

    private bool swim = true;
    public bool isHooked = false;

    private void Awake()
    {
        shouldBeDestroyed = false;

        size = Random.Range(0.3f, 0.5f);
        transform.localScale = new Vector2(size, size);

        if (fishSwimRender == null && transform.childCount > 0)
            fishSwimRender = transform.GetChild(0).GetComponent<SpriteRenderer>();

        if (fishSwimRender != null)
            fishSwimRender.sortingOrder = Random.Range(-9, 0);

        randomY = Random.Range(-6f, -1f);

        if (cam != null)
            camSizeManager = cam.GetComponent<CamSizeManager>();
    }

    private void Start()
    {
        if (speed < 1.5f)
        {
            transform.localScale = new Vector2(
                transform.localScale.x * -1,
                transform.localScale.y
            );
        }
    }

    private void Update()
    {
        if (mask != null && fishSwimRender != null)
            mask.sprite = fishSwimRender.sprite;

        if (swim)
        {
            fishySwim();
            
        }
            
    }

    private void fishySwim()
    {
        
        if (cam == null || camSizeManager == null)
        {
            return;
            
        }  
   
        // Get total boat speed, including sail bonuses
        float boatKnots = boat != null ? boat.knots : 0f;
    
        // Calculate left edge of camera
        leftX = cam.transform.position.x -
                camSizeManager.worldWidth / 2;

        // Calculate swimming speed
        float swimmingSpeed = speed + (boatKnots * knotsMultiplier);
        
        // Move fish
        transform.position = Vector2.MoveTowards(
            transform.position,
            new Vector2(leftX - 6, randomY),
            Time.deltaTime * swimmingSpeed
        );
    }

    public void Flip()
    {
        if (shouldFlip)
        {
            shouldFlip = false;

            transform.localScale = new Vector2(
                transform.localScale.x * -1,
                transform.localScale.y
            );
        }
    }

    public bool DestroyCheck()
    {
        if (cam == null)
            return false;

        Vector3 point = cam.WorldToViewportPoint(transform.position);

        return point.x < -0.1f;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Bobber"))
            return;

        if (!other.TryGetComponent<HarpoonHead>(out var script))
            return;

        if (script.harpoon == null)
            return;

        if (!script.harpoon.fishHooked && !script.harpoon.isReeling)
        {
            script.harpoon.fishHooked = true;
            script.harpoon.hookedFish = gameObject;

            transform.parent = other.transform;
            transform.position = other.transform.position;

            swim = false;
        }
    }
}
