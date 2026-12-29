using UnityEngine;

public class BodyManager : MonoBehaviour
{
   [SerializeField] private GameObject arm;
   [SerializeField] private GameObject head;
   [SerializeField] private PlayerMove moveManager;
   [SerializeField] private HarpoonGun2 harpManager;
   [SerializeField] private Transform player;
   public bool prepared;
   public bool harpoonFacingUp;

   [Header("Settings")]
   [SerializeField] private float rotationSpeed; 
   [SerializeField] private int lookAngle;
  

   private SpriteRenderer headSprite;
   private SpriteRenderer armSprite;

   private void Start()
   {
    headSprite = head.GetComponent<SpriteRenderer>();
    armSprite = arm.GetComponent<SpriteRenderer>();
    headSprite.enabled = false;
   }


   private void Update()
   {
     float verticalInput = Input.GetAxisRaw("Vertical");
     bool moving = player.GetComponent<Animator>().GetFloat("Speed") > 0.1f;
      CheckHarpRotation();
     if(!moveManager.isMoving && harpManager.isFishing && !moving)
     {
        headSprite.enabled = true;
        if(prepared)
        {
        armSprite.enabled = true;
        }
        RotateHead(verticalInput);
     }else {
        headSprite.enabled = false;
        armSprite.enabled = false;
        
        //ResetHead();
     }

     if(!harpManager.isFishing)
     {
        ResetHead();
        ResetArm();
     }
   }


   private void CheckHarpRotation()
   {
      if(harpoonFacingUp)
      {
         arm.GetComponent<Animator>().SetBool("Up", true);
      }else
      {
         arm.GetComponent<Animator>().SetBool("Up", false);
      }
   }
    private void RotateHead(float input)
    {
        Quaternion quatUp = Quaternion.Euler(0, 0, lookAngle   * -player.localScale.x / -(Mathf.Abs(player.localScale.x)));
        Quaternion quatDown = Quaternion.Euler(0, 0, -lookAngle   * -player.localScale.x/-(Mathf.Abs(player.localScale.x)));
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
   private void ResetArm()
   {
      var playerSprite = player.GetComponent<SpriteRenderer>();
      prepared = false;
      armSprite.sortingLayerName = playerSprite.sortingLayerName;
      armSprite.sortingOrder = playerSprite.sortingOrder+1;
   }
   public void Fire()
   {
      arm.GetComponent<Animator>().SetTrigger("Fire");
   }
}
