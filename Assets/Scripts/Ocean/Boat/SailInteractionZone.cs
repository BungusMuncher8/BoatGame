using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class SailInteractionZone : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SailController sailController;
    [SerializeField] private string playerTag = "Player";

    [Header("Controls")]
    [SerializeField] private KeyCode raiseSailKey = KeyCode.UpArrow;
    [SerializeField] private KeyCode lowerSailKey = KeyCode.DownArrow;

    private readonly HashSet<Collider2D> playerColliders = new HashSet<Collider2D>();

    private void Awake()
    {
        Collider2D zoneCollider = GetComponent<Collider2D>();
        zoneCollider.isTrigger = true;

        if (sailController == null)
            Debug.LogError("SailInteractionZone: Assign the boat's SailController in the Inspector.", this);
    }

    private void Update()
    {
        if (sailController == null || playerColliders.Count == 0)
            return;

        if (Input.GetKeyDown(raiseSailKey))
            sailController.IncreaseSailSize();
        if (Input.GetKeyDown(lowerSailKey))
            sailController.DecreaseSailSize();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsPlayerCollider(other))
            playerColliders.Add(other);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        playerColliders.Remove(other);
    }

    private void OnDisable()
    {
        playerColliders.Clear();
    }

    private bool IsPlayerCollider(Collider2D other)
    {
        if (other.CompareTag(playerTag))
            return true;
        if (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag(playerTag))
            return true;
        return other.transform.root.CompareTag(playerTag);
    }
}
