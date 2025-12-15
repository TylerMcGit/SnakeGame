using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AppleController : MonoBehaviour
{
    [SerializeField] private bool snapToGrid = true;

    private float lockedY;

    private void Start()
    {
        lockedY = transform.position.y;
     
    }

    // Called by GameController to place the apple
    public void RespawnRandom(int range, float gridSize)
    {
        int rx = Random.Range(0, Mathf.Max(1, range));
        int rz = Random.Range(0, Mathf.Max(1, range));

        Vector3 pos = new Vector3(rx * gridSize, lockedY, rz * gridSize);

        if (snapToGrid)
        {
            pos.x = Mathf.Round(pos.x / gridSize) * gridSize;
            pos.z = Mathf.Round(pos.z / gridSize) * gridSize;
        }

        transform.position = pos;
    }

    // When player touches apple, notify GameController
    private void OnTriggerEnter(Collider other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player != null)
        {
            if (GameController.Instance != null)
            {
                GameController.Instance.AppleCollected(this, player);
            }
            else
            {
                // fallback: grow directly if GameController isn't present
                player.Grow(3);
                Destroy(gameObject);
            }
        }
    }


}
