using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GridManager : MonoBehaviour
{
    [Header("Grid Settings")]
    public int rows = 8;
    public int columns = 8;
    public float cellSize = 1f;

    [Header("Gem Prefabs (0-5 normal, 6=HorizontalBonus, 7=Mine, 8=VerticalBonus)")]
    public GameObject[] gemPrefabs;

    [Header("Score System")]
    public ScoreManager scoreManager;

    [Header("Animation")]
    public float fallDuration = 0.25f;
    public float vfxDestroyDelay = 2.0f; // Increased to let bomb effects finish

    [Header("Audio")]
    public AudioSource musicSource;
    public AudioSource sfxSource;
    public AudioClip backgroundMusic;
    public AudioClip swapSound;
    public AudioClip gemDestroySound;
    public AudioClip gemMoveSound;
    public AudioClip mineBlastSound;

    const int NORMAL_GEM_COUNT = 6;
    const int INDEX_HORIZONTAL = 6;
    const int INDEX_MINE = 7;
    const int INDEX_VERTICAL = 8;

    private GameObject[,] grid;
    private Gem selectedGem;
    private Vector3 gridOrigin;

    private Gem lastSwappedGemA;
    private Gem lastSwappedGemB;

    private bool isAutoPlaying = false;
    public bool isProcessing = false;

    private float idleTimer = 0f;
    private float hintDelay = 5f;
    private Gem hintGemA;
    private Gem hintGemB;

    void Start()
    {
        grid = new GameObject[rows, columns];
        CreateGrid();
        PlayBackgroundMusic();
    }

    void Update()
    {
        if (scoreManager != null && scoreManager.IsGameOver()) return;
        if (isAutoPlaying || isProcessing) 
        {
            ResetHint();
            return;
        }

        idleTimer += Time.deltaTime;
        if (idleTimer >= hintDelay && hintGemA == null)
        {
            ShowHint();
        }
    }

    void ShowHint()
    {
        List<(Gem a, Gem b)> candidates = GetValidMoves();
        if (candidates.Count > 0)
        {
            var move = candidates[Random.Range(0, candidates.Count)];
            hintGemA = move.a;
            hintGemB = move.b;
            if (hintGemA != null) hintGemA.SetHintGlow(true);
            if (hintGemB != null) hintGemB.SetHintGlow(true);
        }
    }

    public void ResetHint()
    {
        idleTimer = 0f;
        if (hintGemA != null)
        {
            hintGemA.SetHintGlow(false);
            hintGemA = null;
        }
        if (hintGemB != null)
        {
            hintGemB.SetHintGlow(false);
            hintGemB = null;
        }
    }

    void PlayBackgroundMusic()
    {
        if (musicSource != null && backgroundMusic != null)
        {
            musicSource.clip = backgroundMusic;
            musicSource.loop = true;
            musicSource.Play();
        }
    }

    void PlaySound(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
            sfxSource.PlayOneShot(clip);
    }

    void CreateGrid()
    {
        float gridWidth = (columns - 1) * cellSize;
        float gridHeight = (rows - 1) * cellSize;
        gridOrigin = new Vector3(-gridWidth / 2, -gridHeight / 2, 0);

        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < columns; col++)
            {
                SpawnGem(row, col);
            }
        }
    }

    Vector3 GetWorldPosition(int row, int col)
    {
        return new Vector3(
            gridOrigin.x + col * cellSize,
            gridOrigin.y + row * cellSize,
            0
        );
    }

    void SpawnGem(int row, int col)
    {
        List<int> validIndices = new List<int>();
        for (int i = 0; i < NORMAL_GEM_COUNT; i++) validIndices.Add(i);

        if (row >= 2 && grid[row - 1, col] != null && grid[row - 2, col] != null)
        {
            Gem g1 = grid[row - 1, col].GetComponent<Gem>();
            Gem g2 = grid[row - 2, col].GetComponent<Gem>();
            if (g1 != null && g2 != null && g1.gemType == g2.gemType && g1.specialType == SpecialType.None && g2.specialType == SpecialType.None)
                validIndices.Remove((int)g1.gemType);
        }
        if (col >= 2 && grid[row, col - 1] != null && grid[row, col - 2] != null)
        {
            Gem g1 = grid[row, col - 1].GetComponent<Gem>();
            Gem g2 = grid[row, col - 2].GetComponent<Gem>();
            if (g1 != null && g2 != null && g1.gemType == g2.gemType && g1.specialType == SpecialType.None && g2.specialType == SpecialType.None)
                validIndices.Remove((int)g1.gemType);
        }

        int randomIndex = validIndices.Count > 0 ? validIndices[Random.Range(0, validIndices.Count)] : Random.Range(0, NORMAL_GEM_COUNT);
        GameObject prefab = gemPrefabs[randomIndex];

        Vector3 pos = GetWorldPosition(row, col);
        GameObject gem = Instantiate(prefab, pos, Quaternion.identity);
        gem.name = "Gem[" + row + "," + col + "]";
        gem.transform.parent = this.transform;

        Gem gemScript = gem.GetComponent<Gem>();
        if (gemScript == null) gemScript = gem.AddComponent<Gem>();
        gemScript.row = row;
        gemScript.col = col;
        gemScript.gemType = (GemType)randomIndex;
        gemScript.specialType = SpecialType.None;

        if (gem.GetComponent<CircleCollider2D>() == null)
            gem.AddComponent<CircleCollider2D>();

        grid[row, col] = gem;
        SetupMovementTrail(gem);
    }

    void SetupMovementTrail(GameObject gem)
    {
        TrailRenderer tr = gem.AddComponent<TrailRenderer>();
        tr.time = 0.2f;
        tr.startWidth = 0.6f;
        tr.endWidth = 0f;
        tr.material = new Material(Shader.Find("Sprites/Default"));
        tr.startColor = new Color(1f, 1f, 1f, 0.5f);
        tr.endColor = new Color(1f, 1f, 1f, 0f);
        tr.emitting = false;
        tr.sortingOrder = -1;
    }

    void SpawnSpecialGem(int row, int col, SpecialType special)
    {
        int prefabIndex;

        if (special == SpecialType.HorizontalBonus) prefabIndex = INDEX_HORIZONTAL;
        else if (special == SpecialType.VerticalBonus) prefabIndex = INDEX_VERTICAL;
        else if (special == SpecialType.Mine) prefabIndex = INDEX_MINE;
        else return;

        GameObject prefab = gemPrefabs[prefabIndex];
        Vector3 pos = GetWorldPosition(row, col);
        GameObject gem = Instantiate(prefab, pos, Quaternion.identity);
        gem.name = "Special[" + row + "," + col + "]";
        gem.transform.parent = this.transform;

        Gem gemScript = gem.GetComponent<Gem>();
        if (gemScript == null) gemScript = gem.AddComponent<Gem>();
        gemScript.row = row;
        gemScript.col = col;
        gemScript.specialType = special;

        if (gem.GetComponent<CircleCollider2D>() == null)
            gem.AddComponent<CircleCollider2D>();

        grid[row, col] = gem;
        SetupMovementTrail(gem);
    }

    public void GemClicked(Gem clickedGem)
    {
        ResetHint();

        if (scoreManager != null && scoreManager.IsGameOver())
            return;

        if (isAutoPlaying || isProcessing)
            return;

        if (selectedGem == null)
        {
            selectedGem = clickedGem;
            selectedGem.Select();
            Debug.Log("Selected: " + clickedGem.name);
        }
        else
        {
            selectedGem.Deselect();

            if (IsNeighbour(selectedGem, clickedGem))
            {
                SwapGems(selectedGem, clickedGem);
            }

            selectedGem = null;
        }
    }

    bool IsNeighbour(Gem a, Gem b)
    {
        return (Mathf.Abs(a.row - b.row) + Mathf.Abs(a.col - b.col)) == 1;
    }

    void SwapGems(Gem a, Gem b)
    {
        isProcessing = true;
        lastSwappedGemA = a;
        lastSwappedGemB = b;

        DoArraySwap(a, b);
        StartCoroutine(AnimateSwapAndCheck(a, b));
    }

    IEnumerator AnimateSwapAndCheck(Gem a, Gem b)
    {
        PlaySound(swapSound);
        
        TrailRenderer trA = a.GetComponent<TrailRenderer>();
        TrailRenderer trB = b.GetComponent<TrailRenderer>();
        if (trA != null) trA.emitting = true;
        if (trB != null) trB.emitting = true;

        Vector3 posA = a.transform.position;
        Vector3 posB = b.transform.position;
        float elapsed = 0f;
        float duration = 0.2f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            a.transform.position = Vector3.Lerp(posA, posB, t);
            b.transform.position = Vector3.Lerp(posB, posA, t);
            yield return null;
        }
        a.transform.position = posB;
        b.transform.position = posA;
        
        if (trA != null) trA.emitting = false;
        if (trB != null) trB.emitting = false;

        if (a.specialType != SpecialType.None || b.specialType != SpecialType.None)
        {
            if (scoreManager != null) scoreManager.UseMove();
            yield return StartCoroutine(TriggerSpecialSwap(a, b));
        }
        else
        {
            List<List<GameObject>> groups = FindMatchGroups();
            if (groups.Count > 0)
            {
                if (scoreManager != null) scoreManager.UseMove();
                yield return StartCoroutine(HandleMatchesRoutine(groups));
            }
            else
            {
                // Revert swap
                PlaySound(swapSound);
                DoArraySwap(a, b);

                if (trA != null) trA.emitting = true;
                if (trB != null) trB.emitting = true;

                elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = elapsed / duration;
                    a.transform.position = Vector3.Lerp(posB, posA, t);
                    b.transform.position = Vector3.Lerp(posA, posB, t);
                    yield return null;
                }
                a.transform.position = posA;
                b.transform.position = posB;
                
                if (trA != null) trA.emitting = false;
                if (trB != null) trB.emitting = false;

                lastSwappedGemA = null;
                lastSwappedGemB = null;
                isProcessing = false;
            }
        }
    }

    IEnumerator TriggerSpecialSwap(Gem a, Gem b)
    {
        yield return new WaitForSeconds(0.1f);

        List<GameObject> toDestroy = new List<GameObject>();

        if (a.specialType != SpecialType.None)
            toDestroy.AddRange(GetSpecialArea(a));

        if (b.specialType != SpecialType.None)
            toDestroy.AddRange(GetSpecialArea(b));

        List<GameObject> unique = new List<GameObject>();
        foreach (GameObject gem in toDestroy)
        {
            if (gem != null && !unique.Contains(gem))
                unique.Add(gem);
        }

        List<GameObject> chainExtras = CollectSpecialExplosions(unique);
        foreach (GameObject gem in chainExtras)
        {
            if (!unique.Contains(gem))
                unique.Add(gem);
        }

        DestroyMatches(unique);
        yield return new WaitForSeconds(0.3f);

        yield return StartCoroutine(DropGemsSmooth());
        yield return StartCoroutine(FillGridSmooth());

        yield return new WaitForSeconds(0.1f);

        yield return StartCoroutine(FindAndHandleMatches());
    }

    List<GameObject> GetSpecialArea(Gem g)
    {
        List<GameObject> area = new List<GameObject>();

        if (g.specialType == SpecialType.HorizontalBonus)
        {
            for (int c = 0; c < columns; c++)
                if (grid[g.row, c] != null) area.Add(grid[g.row, c]);
        }
        else if (g.specialType == SpecialType.VerticalBonus)
        {
            for (int r = 0; r < rows; r++)
                if (grid[r, g.col] != null) area.Add(grid[r, g.col]);
        }
        else if (g.specialType == SpecialType.Mine)
        {
            for (int r = g.row - 1; r <= g.row + 1; r++)
            {
                for (int c = g.col - 1; c <= g.col + 1; c++)
                {
                    if (r >= 0 && r < rows && c >= 0 && c < columns && grid[r, c] != null)
                        area.Add(grid[r, c]);
                }
            }
        }

        return area;
    }

    IEnumerator FindAndHandleMatches()
    {
        List<List<GameObject>> groups = FindMatchGroups();

        if (groups.Count > 0)
        {
            yield return StartCoroutine(HandleMatchesRoutine(groups));
        }
        else
        {
            isProcessing = false;
        }
    }

    IEnumerator HandleMatchesRoutine(List<List<GameObject>> groups)
    {
        List<GameObject> allMatched = new List<GameObject>();
        foreach (List<GameObject> group in groups)
        {
            foreach (GameObject gem in group)
            {
                if (!allMatched.Contains(gem))
                    allMatched.Add(gem);
            }
        }

        List<GameObject> specialExtras = CollectSpecialExplosions(allMatched);
        foreach (GameObject gem in specialExtras)
        {
            if (!allMatched.Contains(gem))
                allMatched.Add(gem);
        }

        List<(int row, int col, SpecialType special)> specialsToSpawn = GetSpecialSpawns(groups);

        DestroyMatches(allMatched);
        yield return new WaitForSeconds(0.3f);

        foreach (var s in specialsToSpawn)
        {
            if (grid[s.row, s.col] == null)
                SpawnSpecialGem(s.row, s.col, s.special);
        }

        yield return StartCoroutine(DropGemsSmooth());
        yield return StartCoroutine(FillGridSmooth());

        yield return new WaitForSeconds(0.1f);
        yield return StartCoroutine(FindAndHandleMatches());
    }

    List<List<GameObject>> FindMatchGroups()
    {
        List<List<GameObject>> allGroups = new List<List<GameObject>>();

        for (int row = 0; row < rows; row++)
        {
            int col = 0;
            while (col < columns)
            {
                List<GameObject> group = new List<GameObject>();
                GameObject first = grid[row, col];

                if (first != null && first.GetComponent<Gem>().specialType == SpecialType.None)
                {
                    Gem firstGem = first.GetComponent<Gem>();
                    group.Add(first);

                    int next = col + 1;
                    while (next < columns && grid[row, next] != null &&
                           grid[row, next].GetComponent<Gem>().specialType == SpecialType.None &&
                           grid[row, next].GetComponent<Gem>().gemType == firstGem.gemType)
                    {
                        group.Add(grid[row, next]);
                        next++;
                    }

                    if (group.Count >= 3)
                        allGroups.Add(group);

                    col = next;
                }
                else
                {
                    col++;
                }
            }
        }

        for (int col = 0; col < columns; col++)
        {
            int row = 0;
            while (row < rows)
            {
                List<GameObject> group = new List<GameObject>();
                GameObject first = grid[row, col];

                if (first != null && first.GetComponent<Gem>().specialType == SpecialType.None)
                {
                    Gem firstGem = first.GetComponent<Gem>();
                    group.Add(first);

                    int next = row + 1;
                    while (next < rows && grid[next, col] != null &&
                           grid[next, col].GetComponent<Gem>().specialType == SpecialType.None &&
                           grid[next, col].GetComponent<Gem>().gemType == firstGem.gemType)
                    {
                        group.Add(grid[next, col]);
                        next++;
                    }

                    if (group.Count >= 3)
                        allGroups.Add(group);

                    row = next;
                }
                else
                {
                    row++;
                }
            }
        }

        return allGroups;
    }

    List<(int row, int col, SpecialType special)> GetSpecialSpawns(List<List<GameObject>> groups)
    {
        List<(int, int, SpecialType)> results = new List<(int, int, SpecialType)>();

        foreach (List<GameObject> group in groups)
        {
            if (group.Count < 4) continue;

            SpecialType special;

            if (group.Count >= 5)
            {
                special = SpecialType.Mine;
            }
            else
            {
                Gem first = group[0].GetComponent<Gem>();
                Gem second = group[1].GetComponent<Gem>();
                bool isHorizontal = (first.row == second.row);

                special = isHorizontal ? SpecialType.HorizontalBonus : SpecialType.VerticalBonus;
            }

            GameObject spawnGem = group[group.Count / 2];
            foreach (GameObject g in group)
            {
                Gem gemScript = g.GetComponent<Gem>();
                if (lastSwappedGemA != null && gemScript == lastSwappedGemA) spawnGem = g;
                if (lastSwappedGemB != null && gemScript == lastSwappedGemB) spawnGem = g;
            }

            Gem chosen = spawnGem.GetComponent<Gem>();
            results.Add((chosen.row, chosen.col, special));
        }

        return results;
    }

    List<GameObject> CollectSpecialExplosions(List<GameObject> matchedGems)
    {
        List<GameObject> extra = new List<GameObject>();

        foreach (GameObject gem in matchedGems)
        {
            Gem g = gem.GetComponent<Gem>();
            if (g == null) continue;

            if (g.specialType == SpecialType.HorizontalBonus)
            {
                for (int c = 0; c < columns; c++)
                    if (grid[g.row, c] != null) extra.Add(grid[g.row, c]);
            }
            else if (g.specialType == SpecialType.VerticalBonus)
            {
                for (int r = 0; r < rows; r++)
                    if (grid[r, g.col] != null) extra.Add(grid[r, g.col]);
            }
            else if (g.specialType == SpecialType.Mine)
            {
                for (int r = g.row - 1; r <= g.row + 1; r++)
                {
                    for (int c = g.col - 1; c <= g.col + 1; c++)
                    {
                        if (r >= 0 && r < rows && c >= 0 && c < columns && grid[r, c] != null)
                            extra.Add(grid[r, c]);
                    }
                }
            }
        }

        return extra;
    }

    // Destroys matched gems - now gives each gem a chance to play its own VFX first
    void DestroyMatches(List<GameObject> matchedGems)
    {
        int totalPoints = 0;
        bool hasMine = false;

        foreach (GameObject gem in matchedGems)
        {
            if (gem == null) continue;
            Gem check = gem.GetComponent<Gem>();
            if (check != null && check.specialType == SpecialType.Mine)
            {
                hasMine = true;
                break;
            }
        }

        if (hasMine) PlaySound(mineBlastSound);
        else PlaySound(gemDestroySound);

        foreach (GameObject gem in matchedGems)
        {
            if (gem == null) continue;

            Gem g = gem.GetComponent<Gem>();
            if (g == null) continue;

            grid[g.row, g.col] = null;

            totalPoints += (g.specialType == SpecialType.None) ? 10 : 30;

            // If this gem has its own VFX (like the mine), play it and delay the actual destroy
            bool hasVfx = g.PlayDestroyEffect();

            if (hasVfx)
                Destroy(gem, vfxDestroyDelay);
            else
                Destroy(gem);
        }

        if (scoreManager != null)
            scoreManager.AddScore(totalPoints);
    }

    IEnumerator DropGemsSmooth()
    {
        List<Coroutine> moves = new List<Coroutine>();
        bool anyMoved = false;

        for (int col = 0; col < columns; col++)
        {
            for (int row = 0; row < rows - 1; row++)
            {
                if (grid[row, col] == null)
                {
                    for (int aboveRow = row + 1; aboveRow < rows; aboveRow++)
                    {
                        if (grid[aboveRow, col] != null)
                        {
                            GameObject gem = grid[aboveRow, col];
                            Gem gemScript = gem.GetComponent<Gem>();

                            grid[row, col] = gem;
                            grid[aboveRow, col] = null;

                            gemScript.row = row;
                            gem.name = "Gem[" + row + "," + col + "]";

                            moves.Add(StartCoroutine(MoveGem(gem.transform, GetWorldPosition(row, col))));
                            anyMoved = true;

                            break;
                        }
                    }
                }
            }
        }

        if (anyMoved) PlaySound(gemMoveSound);

        foreach (Coroutine move in moves)
            yield return move;
    }

    IEnumerator FillGridSmooth()
    {
        List<Coroutine> moves = new List<Coroutine>();

        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < columns; col++)
            {
                if (grid[row, col] == null)
                {
                    int randomIndex = Random.Range(0, NORMAL_GEM_COUNT);
                    GameObject prefab = gemPrefabs[randomIndex];

                    Vector3 spawnPos = GetWorldPosition(rows, col);
                    GameObject gem = Instantiate(prefab, spawnPos, Quaternion.identity);
                    gem.name = "Gem[" + row + "," + col + "]";
                    gem.transform.parent = this.transform;

                    Gem gemScript = gem.GetComponent<Gem>();
                    if (gemScript == null) gemScript = gem.AddComponent<Gem>();
                    gemScript.row = row;
                    gemScript.col = col;
                    gemScript.gemType = (GemType)randomIndex;
                    gemScript.specialType = SpecialType.None;

                    if (gem.GetComponent<CircleCollider2D>() == null)
                        gem.AddComponent<CircleCollider2D>();

                    grid[row, col] = gem;

                    moves.Add(StartCoroutine(MoveGem(gem.transform, GetWorldPosition(row, col))));
                }
            }
        }

        foreach (Coroutine move in moves)
            yield return move;
    }

    IEnumerator MoveGem(Transform gemTransform, Vector3 targetPos)
    {
        TrailRenderer tr = gemTransform.GetComponent<TrailRenderer>();
        if (tr != null) tr.emitting = true;

        Vector3 startPos = gemTransform.position;
        float elapsed = 0f;

        while (elapsed < fallDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fallDuration;
            gemTransform.position = Vector3.Lerp(startPos, targetPos, t);
            yield return null;
        }

        gemTransform.position = targetPos;
        if (tr != null) tr.emitting = false;
    }

    public void StartAutoPlay()
    {
        if (!isAutoPlaying)
            StartCoroutine(AutoPlayRoutine());
    }

    IEnumerator AutoPlayRoutine()
    {
        isAutoPlaying = true;

        while (scoreManager != null && !scoreManager.IsGameOver() && scoreManager.HasMovesRemaining())
        {
            yield return new WaitForSeconds(1f);
            TryAutoSwap();
            yield return new WaitForSeconds(0.8f);
        }

        isAutoPlaying = false;
    }

    List<(Gem a, Gem b)> GetValidMoves()
    {
        List<(Gem a, Gem b)> candidates = new List<(Gem, Gem)>();

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                if (grid[r, c] == null) continue;
                Gem gemA = grid[r, c].GetComponent<Gem>();
                if (gemA == null || gemA.specialType != SpecialType.None) continue;

                if (c + 1 < columns && grid[r, c + 1] != null)
                {
                    Gem gemB = grid[r, c + 1].GetComponent<Gem>();
                    if (gemB != null && gemB.specialType == SpecialType.None && SilentSwapCreatesMatch(gemA, gemB))
                        candidates.Add((gemA, gemB));
                }

                if (r + 1 < rows && grid[r + 1, c] != null)
                {
                    Gem gemB = grid[r + 1, c].GetComponent<Gem>();
                    if (gemB != null && gemB.specialType == SpecialType.None && SilentSwapCreatesMatch(gemA, gemB))
                        candidates.Add((gemA, gemB));
                }
            }
        }
        return candidates;
    }

    void TryAutoSwap()
    {
        if (isProcessing) return;

        List<(Gem a, Gem b)> candidates = GetValidMoves();

        if (candidates.Count > 0)
        {
            var pick = candidates[Random.Range(0, candidates.Count)];
            SwapGems(pick.a, pick.b);
        }
        else
        {
            if (scoreManager != null)
            {
                scoreManager.UseMove();
                scoreManager.AddScore(20);
            }
        }
    }

    bool SilentSwapCreatesMatch(Gem a, Gem b)
    {
        DoArraySwap(a, b);
        bool hasMatch = FindMatchGroups().Count > 0;
        DoArraySwap(a, b);
        return hasMatch;
    }

    void DoArraySwap(Gem a, Gem b)
    {
        grid[a.row, a.col] = b.gameObject;
        grid[b.row, b.col] = a.gameObject;

        int tempRow = a.row;
        int tempCol = a.col;
        a.row = b.row;
        a.col = b.col;
        b.row = tempRow;
        b.col = tempCol;
    }
}