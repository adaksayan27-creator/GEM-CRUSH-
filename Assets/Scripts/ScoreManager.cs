using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class ScoreManager : MonoBehaviour
{
    [Header("UI References")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI movesText;
    public GameObject gameOverPanel;
    public GameObject winPanel;

    [Header("Win VFX (world-space object, NOT inside the Canvas!)")]
    public GameObject winVfxObject; // drag the VFX_Win GameObject here - it should live in the Scene, not under Canvas

    [Header("Game Settings")]
    public int startingMoves = 30;
    public int targetScore = 1000;

    [Header("Reference")]
    public GridManager gridManager;

    private int currentScore = 0;
    private int movesRemaining;
    private bool isGameOver = false;
    private bool targetReached = false;

    public bool IsGameOver() { return isGameOver; }
    public bool HasTargetBeenReached() { return targetReached; }
    public bool HasMovesRemaining() { return movesRemaining > 0; }

    void Start()
    {
        movesRemaining = startingMoves;
        UpdateUI();

        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (winPanel != null) winPanel.SetActive(false);
        if (winVfxObject != null) winVfxObject.SetActive(false);
    }

    public void AddScore(int points)
    {
        if (isGameOver) return;

        currentScore += points;
        UpdateUI();

        if (!targetReached && currentScore >= targetScore)
        {
            targetReached = true;
            Debug.Log("Target reached! Auto-playing remaining moves...");

            if (gridManager != null)
                gridManager.StartAutoPlay();
        }
    }

    public void UseMove()
    {
        if (isGameOver) return;

        if (movesRemaining > 0)
        {
            movesRemaining--;
            UpdateUI();

            if (movesRemaining == 0)
            {
                EndGame();
            }
        }
    }

    void UpdateUI()
    {
        scoreText.text = "SCORE: " + currentScore;
        movesText.text = "MOVES: " + movesRemaining;
    }

    void EndGame()
    {
        isGameOver = true;

        if (targetReached)
        {
            Debug.Log("YOU WIN! Final Score: " + currentScore);
            if (winPanel != null) winPanel.SetActive(true);

            // Play the world-space win VFX
            if (winVfxObject != null)
            {
                winVfxObject.SetActive(true);
                var vfx = winVfxObject.GetComponent<UnityEngine.VFX.VisualEffect>();
                if (vfx != null) vfx.Play();
            }
        }
        else
        {
            Debug.Log("GAME OVER! Final Score: " + currentScore);
            if (gameOverPanel != null) gameOverPanel.SetActive(true);
        }
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}