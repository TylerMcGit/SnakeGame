using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private float gridSize = 1f;         // size of one grid cell (1 by 1)
    [SerializeField] private float moveInterval = 0.2f;   // time between automatic moves (seconds)
    [SerializeField] private GameObject bodyBlockPrefab;  // prefab to spawn for body segments
    [SerializeField] private int initialBodyCount = 3;    // number of body blocks appended on start

    // direction.x -> world X, direction.y -> world Z
    // Default: moving "down" in world Z (positive Z)
    private Vector2Int direction = new Vector2Int(0, 1);
    private float moveTimer = 0f;
    private float lockedY;

    // body segments and head position history (most recent head position at index 0)
    private readonly List<Transform> bodyBlocks = new List<Transform>();
    private readonly List<Vector3> positionHistory = new List<Vector3>();

    void Start()
    {
        lockedY = transform.position.y;
        SnapToGrid();

        InitializeBody();
    }

    private void InitializeBody()
    {
        positionHistory.Clear();
        bodyBlocks.Clear();

        // snapped head position
        Vector3 headPos = new Vector3(
            Mathf.Round(transform.position.x / gridSize) * gridSize,
            lockedY,
            Mathf.Round(transform.position.z / gridSize) * gridSize
        );
        positionHistory.Add(headPos);

        if (bodyBlockPrefab == null && initialBodyCount > 0)
        {
            Debug.LogWarning("BodyBlock prefab not assigned on PlayerController. No initial body blocks will be spawned.");
        }

        // back is opposite of forward direction
        Vector2Int back = new Vector2Int(-direction.x, -direction.y);

        for (int i = 1; i <= initialBodyCount; i++)
        {
            // place each block further behind the head along the 'back' vector
            Vector3 spawnPos = headPos + new Vector3(back.x * gridSize * i, 0f, back.y * gridSize * i);

            // snap spawn pos to grid and lock Y
            spawnPos = new Vector3(
                Mathf.Round(spawnPos.x / gridSize) * gridSize,
                lockedY,
                Mathf.Round(spawnPos.z / gridSize) * gridSize
            );

            // Add to history so indices line up: index 0=head, 1=first behind head, etc.
            positionHistory.Add(spawnPos);

            if (bodyBlockPrefab != null)
            {
                GameObject newBlock = Instantiate(bodyBlockPrefab, spawnPos, Quaternion.identity);
                bodyBlocks.Add(newBlock.transform);
            }
        }

        // Ensure history length equals bodyBlocks.Count + 1
        while (positionHistory.Count < bodyBlocks.Count + 1)
            positionHistory.Add(positionHistory[positionHistory.Count - 1]);
    }

    void Update()
    {
        HandleInput();

        moveTimer += Time.deltaTime;
        if (moveTimer >= moveInterval)
        {
            MoveOnce();
            moveTimer = 0f;
        }
    }

    private void HandleInput()
    {
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
        {
            direction = TurnLeft(direction);   // counter-clockwise (left relative to forward)
            MoveOnce();
            moveTimer = 0f;
        }
        else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
        {
            direction = TurnRight(direction);  // clockwise (right relative to forward)
            MoveOnce();
            moveTimer = 0f;
        }   
    }

    private Vector2Int TurnRight(Vector2Int d)
    {
        // Clockwise rotation in (X,Z) plane: (x, z) -> (z, -x)
        return new Vector2Int(d.y, -d.x);
    }

    private Vector2Int TurnLeft(Vector2Int d)
    {
        // Counter-clockwise rotation: (x, z) -> (-z, x)
        return new Vector2Int(-d.y, d.x);
    }

    private void MoveOnce()
    {
        SnapToGrid();

        // move head
        Vector3 delta = new Vector3(direction.x * gridSize, 0f, direction.y * gridSize);
        transform.position += delta;

        // record new head position at front of history
        positionHistory.Insert(0, transform.position);

        // Ensure history is at least bodyCount + 1 long so every body block has a target
        int requiredHistory = bodyBlocks.Count + 1;
        while (positionHistory.Count < requiredHistory)
        {
            // duplicate the last known position if needed
            positionHistory.Add(positionHistory[positionHistory.Count - 1]);
        }

        // trim extra history to keep it compact
        while (positionHistory.Count > requiredHistory)
        {
            positionHistory.RemoveAt(positionHistory.Count - 1);
        }

        // move each body block to the corresponding historical position (teleport)
        for (int i = 0; i < bodyBlocks.Count; i++)
        {
            // body i follows the head position from (i+1) ticks ago
            Vector3 target = positionHistory[i + 1];
            bodyBlocks[i].position = new Vector3(target.x, lockedY, target.z);
        }
    }

    private void SnapToGrid()
    {
        Vector3 p = transform.position;
        p.x = Mathf.Round(p.x / gridSize) * gridSize;
        p.z = Mathf.Round(p.z / gridSize) * gridSize;
        p.y = lockedY; // lock Y to initial value
        transform.position = p;
    }

    // Public: spawn N new body blocks appended to the tail (called by pickup)
    public void Grow(int count)
    {
        if (bodyBlockPrefab == null)
        {
            Debug.LogWarning("BodyBlock prefab not assigned on PlayerController.");
            return;
        }

        for (int n = 0; n < count; n++)
        {
            // Determine spawn position: last entry in history is the tail position
            Vector3 spawnPos;
            if (positionHistory.Count > 0)
            {
                spawnPos = positionHistory[positionHistory.Count - 1];
            }
            else
            {
                // fallback: place directly behind head
                spawnPos = transform.position - new Vector3(direction.x * gridSize, 0f, direction.y * gridSize);
            }

            // ensure correct Y and snapping
            spawnPos = new Vector3(Mathf.Round(spawnPos.x / gridSize) * gridSize,
                                   lockedY,
                                   Mathf.Round(spawnPos.z / gridSize) * gridSize);

            GameObject newBlock = Instantiate(bodyBlockPrefab, spawnPos, Quaternion.identity);
            bodyBlocks.Add(newBlock.transform);

            // Extend history so the new block has a position to occupy on the next MoveOnce
            positionHistory.Add(spawnPos);
        }
    }

    // Helper: return true if the provided Transform belongs to any of the first N body blocks to ignore
    private bool IsIgnoredInitialBodyBlockTransform(Transform t, int ignoreCount = 3)
    {
        if (t == null || bodyBlocks == null || bodyBlocks.Count == 0) return false;
        int limit = Mathf.Min(ignoreCount, bodyBlocks.Count);
        for (int i = 0; i < limit; i++)
        {
            Transform b = bodyBlocks[i];
            if (b == null) continue;
            if (t == b || t.IsChildOf(b)) return true;
        }
        return false;
    }

    // When player collides with anything that is not a Pickup, delegate GameOver to GameController
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Pickup")) return;

        // ignore the first three initial body blocks to avoid false-positive collision on startup/movement
        if (IsIgnoredInitialBodyBlockTransform(other.transform, 3)) return;

        if (GameController.Instance != null)
        {
            GameController.Instance.GameOver();
        }
        else
        {
            Debug.Log("Game Over (no GameController)");
            enabled = false;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        // non-trigger collisions -> same behavior
        GameObject other = collision.gameObject;
        if (other.CompareTag("Pickup")) return;

        // check if collision was against one of the first three body blocks
        if (IsIgnoredInitialBodyBlockTransform(collision.transform, 3)) return;

        if (GameController.Instance != null)
        {
            GameController.Instance.GameOver();
        }
        else
        {
            Debug.Log("Game Over (no GameController)");
            enabled = false;
        }
    }
}
