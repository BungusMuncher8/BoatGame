using UnityEngine;

public class HeaderManager : MonoBehaviour
{
   [SerializeField] private GameObject head;
   [SerializeField] private PlayerMove moveManager;
   [SerializeField] private HarpoonGun2 harpManager;
   [SerializeField] private Transform player;

   [Header("Settings")]
   [SerializeField] private float rotationSpeed; 
   [SerializeField] private int lookOffsetdown;
   [SerializeField] private int lookOffsetup;

   private SpriteRenderer headSprite;

   private void Start()
   {
    headSprite = head.GetComponent<SpriteRenderer>();
    headSprite.enabled = false;
   }


   private void Update()
   {
     float verticalInput = Input.GetAxisRaw("Vertical");
     bool moving = player.GetComponent<Animator>().GetFloat("Speed") > 0.1f;
     if(!moveManager.isMoving && harpManager.isFishing && !moving)
     {
        headSprite.enabled = true;
        RotateHead(verticalInput);
     }else {
        headSprite.enabled = false;
        //ResetHead();
     }

     if(!harpManager.isFishing)
     {
        ResetHead();
     }
   }


    private void RotateHead(float input)
    {
        Quaternion quatUp = Quaternion.Euler(0, 0, (harpManager.lookAngle - lookOffsetup)  * -player.localScale.x / -(Mathf.Abs(player.localScale.x)));
        Quaternion quatDown = Quaternion.Euler(0, 0, -(harpManager.lookAngle - lookOffsetdown)  * -player.localScale.x/-(Mathf.Abs(player.localScale.x)));
        if(input > 0)
        {
            head.transform.rotation = Quaternion.RotateTowards(head.transform.rotation, quatUp, Time.deltaTime * rotationSpeed);
        }else if (input < 0)
        {
            head.transform.rotation = Quaternion.RotateTowards(head.transform.rotation, quatDown, Time.deltaTime * rotationSpeed);
         }
        //else 
        // {
        //     head.transform.rotation = Quaternion.RotateTowards(head.transform.rotation, Quaternion.identity, Time.deltaTime * rotationSpeed);
        // }
    }

   private void ResetHead()
   {
       var playerSprite = player.GetComponent<SpriteRenderer>();
        head.transform.rotation = Quaternion.identity;
        headSprite.sortingLayerName = playerSprite.sortingLayerName;
        headSprite.sortingOrder = playerSprite.sortingOrder+1;
   }
}
