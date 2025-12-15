using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class GameController : MonoBehaviour
{
    public static GameController Instance { get; private set; }

    [Header("Apple / spawn")]
    [SerializeField] private GameObject applePrefab;
    [SerializeField] private int initialAppleCount = 1;
    [SerializeField] private int appleRange = 10;   // spawns in [0..appleRange-1] on X and Z
    [SerializeField] private float gridSize = 1f;
    [SerializeField] private int growPerApple = 3;

    [Header("Game state")]
    [SerializeField] private bool stopTimeOnGameOver = false;

    private readonly List<AppleController> apples = new List<AppleController>();
    private int applesCollected = 0;
    private bool isGameOver = false;

    public TMP_Text gameoverText;
    public TMP_Text countText;
    public Button restartButton;

    public AudioSource CollisionAudio;
    public AudioSource AppleAudio;


    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        if (applePrefab == null)
        {
            Debug.LogWarning("GameController: applePrefab not assigned.");
            return;
        }

        if (gameoverText != null)
            gameoverText.text = "";
        if (restartButton != null)
            restartButton.gameObject.SetActive(false);


        if (countText != null)
            countText.text = "Score: " + applesCollected.ToString();

        // Spawn initial apples if none exist in the scene
        for (int i = 0; i < initialAppleCount; i++)
        {
            GameObject go = Instantiate(applePrefab);
            AppleController ac = go.GetComponent<AppleController>();
            if (ac == null)
            {
                Debug.LogWarning("Spawned apple prefab has no AppleController component.");
                continue;
            }
            apples.Add(ac);
            ac.RespawnRandom(appleRange, gridSize);
        }
    }

    // Called by AppleController when the player collects an apple
    public void AppleCollected(AppleController apple, PlayerController player)
    {
        if (isGameOver) return;
        AppleAudio.Play();
        applesCollected++;

        // update score and UI correctly
        if (countText != null)
            countText.text = "Score: " + applesCollected.ToString();

        if (player != null)
        {
            player.Grow(growPerApple);
        }

        // Respawn the same apple at a new random location
        if (apple != null)
        {
            apple.RespawnRandom(appleRange, gridSize);
        }

        // TODO: hook UI update here if needed
    }

    // Game over when player collides with this GameObject (walls). Supports both triggers and collisions.
    private void OnTriggerEnter(Collider other)
    {
        if (isGameOver) return;
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player != null)
        {
            GameOver();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        
        if (isGameOver) return;
        PlayerController player = collision.gameObject.GetComponentInParent<PlayerController>();
        if (player != null)
        {
            GameOver();
        }
    }

    // Made public so other scripts (PlayerController) can call into central gameover logic
    public void GameOver()
    {
        if (isGameOver) return;
        CollisionAudio.Play();
        isGameOver = true;
        Debug.Log("Game Over");
        // disable player input/movement
        PlayerController player = FindObjectOfType<PlayerController>();
        if (player != null) player.enabled = false;

        if (stopTimeOnGameOver) Time.timeScale = 0f;
        
        if (gameoverText != null) gameoverText.text = "GameOver";
        if (restartButton != null) restartButton.gameObject.SetActive(true);
    }

    public void OnRestartButtonPress()
    {
        SceneManager.LoadScene("SampleScene");
    }

    // Optional accessor for UI
    public int GetApplesCollected() => applesCollected;
}
