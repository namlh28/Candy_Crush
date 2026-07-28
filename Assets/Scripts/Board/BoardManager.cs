using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[System.Serializable]
public struct SpecialCandyUIData
{
    public string candyColorName;
    public int candyTypeId;

    [Header("Candy Prefabs UI")]
    public GameObject normalCandyPrefab;
    public GameObject horizontalStripedPrefab;
    public GameObject verticalStripedPrefab;
    public GameObject wrappedPrefab;

    public GameObject jellyFishPrefab;
    public GameObject jellyFishStripedPrefab;
    public GameObject jellyFishWrappedPrefab;
}

public class BoardManager : MonoBehaviour
{
    [Header("Tilemap Setup")]
    public Tilemap candyTilemap;

    [Header("Old Candy Prefabs (Fallback)")]
    public GameObject[] candyPrefabs;

    [Header("==== SPECIAL CANDIES DATABASE UI ====")]
    public List<SpecialCandyUIData> candyDatabase;
    public GameObject colorBombPrefab;
    public GameObject luckyCandyPrefab;

    [Header("==== CHOCOLATE OBSTACLE ====")]
    public GameObject chocolatePrefab;
    public List<Vector2Int> chocolateMachinePositions = new List<Vector2Int>();
    public int turnsWithoutDestroyBeforeSpread = 2; // Đủ N lượt liên tiếp KHÔNG phá được Chocolate thì mới lan/sinh thêm

    private int turnsSinceLastChocolateDestroyed = 0;
    private const int CHOCOLATE_COLOR_ID = -1;

    [Header("Board Settings")]
    public int width = 8;
    public int height = 9;

    [Header("Candy Sprites")]
    public Sprite[] normalCandySprites;
    public Sprite[] horizontalStripedSprites;
    public Sprite[] verticalStripedSprites;
    public Sprite colorBombSprite;

    public Candy[,] allCandies;

    private BoundsInt boardBounds;
    private bool isProcessing = false;
    private bool isFreeSwitchActive = false; // Đánh dấu lượt tráo hiện tại là Free Switch

    private Candy lastSwappedCandy;
    private bool lastSwipeWasVertical;

    void Start()
    {
        boardBounds = candyTilemap.cellBounds;
        allCandies = new Candy[width, height];
        StartCoroutine(InitializeBoardRoutine());
    }

    private IEnumerator InitializeBoardRoutine()
    {
        isProcessing = true;

        yield return StartCoroutine(RefillBoardCo());

        HashSet<Candy> matches = FindAllMatches();
        while (matches.Count > 0)
        {
            DestroyMatchesSilent(matches);
            yield return new WaitForSeconds(0.2f);
            yield return StartCoroutine(DecreaseRowCo());
            yield return StartCoroutine(RefillBoardCo());
            matches = FindAllMatches();
        }

        ApplyPreGameBoosters();

        // Sinh Chocolate ban đầu theo LevelData của màn hiện tại
        LevelData currentData = Resources.Load<LevelData>("Levels/Level_" + LevelManager.CurrentSelectedLevel);
        if (currentData != null && currentData.chocolateTileCount > 0)
        {
            SpawnInitialChocolate(currentData.chocolateTileCount);
        }

        ValidateBoardIntegrity("khởi tạo bàn cờ ban đầu (InitializeBoardRoutine)");
        isProcessing = false;
    }

    private void ApplyPreGameBoosters()
    {
        int isChocoSelected = PlayerPrefs.GetInt("Booster_Choco_Selected", 0);
        if (isChocoSelected == 1)
        {
            DeductBoosterQty("Booster_Choco");
            SpawnChocoBoosterOnStart();
            PlayerPrefs.SetInt("Booster_Choco_Selected", 0);
        }

        int isStripedWrappedSelected = PlayerPrefs.GetInt("Booster_Striped_Selected", 0);
        if (isStripedWrappedSelected == 1)
        {
            DeductBoosterQty("Booster_Striped");
            SpawnSingleSpecialCandy(Candy.SpecialType.HorizontalStriped);
            SpawnSingleSpecialCandy(Candy.SpecialType.Wrapped);
            PlayerPrefs.SetInt("Booster_Striped_Selected", 0);
        }

        int isLuckySelected = PlayerPrefs.GetInt("Booster_Lucky_Selected", 0);
        if (isLuckySelected == 1)
        {
            DeductBoosterQty("Booster_Lucky");
            SpawnLuckyCandyBooster();
            PlayerPrefs.SetInt("Booster_Lucky_Selected", 0);
        }

        PlayerPrefs.Save();
    }

    private void DeductBoosterQty(string boosterKey)
    {
        int currentQty = PlayerPrefs.GetInt(boosterKey + "_Qty", 3);
        if (currentQty > 0)
        {
            currentQty--;
            PlayerPrefs.SetInt(boosterKey + "_Qty", currentQty);
        }
    }

    private void SpawnChocoBoosterOnStart()
    {
        if (colorBombPrefab == null) return;

        int randomX = Random.Range(1, width - 1);
        int randomY = Random.Range(1, height - 1);

        ReplaceCandyWithSpecial(randomX, randomY, colorBombPrefab, 999, Candy.SpecialType.ColorBomb);
        Debug.Log($"[Booster] Đã tạo viên Choco tại: ({randomX}, {randomY})");
    }

    private void SpawnSingleSpecialCandy(Candy.SpecialType targetType)
    {
        if (candyDatabase == null || candyDatabase.Count == 0) return;

        int randomX = Random.Range(1, width - 1);
        int randomY = Random.Range(1, height - 1);

        int attempts = 0;
        while (allCandies[randomX, randomY] != null && allCandies[randomX, randomY].specialType != Candy.SpecialType.None && attempts < 10)
        {
            randomX = Random.Range(1, width - 1);
            randomY = Random.Range(1, height - 1);
            attempts++;
        }

        int randomColorIndex = Random.Range(0, candyDatabase.Count);
        SpecialCandyUIData colorData = candyDatabase[randomColorIndex];

        GameObject prefabToInstantiate = null;
        Candy.SpecialType finalType = targetType;

        if (targetType == Candy.SpecialType.HorizontalStriped)
        {
            if (Random.value > 0.5f)
            {
                prefabToInstantiate = colorData.horizontalStripedPrefab;
                finalType = Candy.SpecialType.HorizontalStriped;
            }
            else
            {
                prefabToInstantiate = colorData.verticalStripedPrefab;
                finalType = Candy.SpecialType.VerticalStriped;
            }
        }
        else if (targetType == Candy.SpecialType.Wrapped)
        {
            prefabToInstantiate = colorData.wrappedPrefab;
        }

        if (prefabToInstantiate != null)
        {
            ReplaceCandyWithSpecial(randomX, randomY, prefabToInstantiate, colorData.candyTypeId, finalType);
            Debug.Log($"[Booster] Đã tạo kẹo đặc biệt {finalType} màu {colorData.candyColorName} tại: ({randomX}, {randomY})");
        }
        else
        {
            Debug.LogError($"[Booster] LỖI: Prefab cho {targetType} của màu '{colorData.candyColorName}' (candyTypeId={colorData.candyTypeId}) chưa được gán trong candyDatabase!");
        }
    }

    private void SpawnLuckyCandyBooster()
    {
        if (luckyCandyPrefab == null) return;

        int randomX = Random.Range(1, width - 1);
        int randomY = Random.Range(1, height - 1);

        int attempts = 0;
        while (allCandies[randomX, randomY] != null && allCandies[randomX, randomY].specialType != Candy.SpecialType.None && attempts < 10)
        {
            randomX = Random.Range(1, width - 1);
            randomY = Random.Range(1, height - 1);
            attempts++;
        }

        ReplaceCandyWithSpecial(randomX, randomY, luckyCandyPrefab, 888, Candy.SpecialType.None);
        Debug.Log($"[Booster] Đã tạo Kẹo May Mắn (Chữ V) tại: ({randomX}, {randomY})");
    }

    private void ReplaceCandyWithSpecial(int x, int y, GameObject prefab, int candyType, Candy.SpecialType specType)
    {
        if (allCandies[x, y] != null)
        {
            Destroy(allCandies[x, y].gameObject);
        }

        Vector3 spawnPos = GetWorldPosFromGrid(x, y);
        GameObject specialObj = Instantiate(prefab, spawnPos, Quaternion.identity, this.transform);

        Vector3 cellSize = candyTilemap.cellSize;
        specialObj.transform.localScale = new Vector3(cellSize.x, cellSize.y, 1f);

        Candy specialScript = specialObj.GetComponent<Candy>();
        if (specialScript != null)
        {
            specialScript.x = x;
            specialScript.y = y;
            specialScript.candyType = candyType;
            specialScript.specialType = specType;

            allCandies[x, y] = specialScript;
        }
    }

    private void ValidateBoardIntegrity(string context)
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (allCandies[x, y] == null)
                {
                    Debug.LogError($"[LỖI Ô TRỐNG VĨNH VIỄN] Phát hiện ô ({x},{y}) đang RỖNG sau khi xử lý xong '{context}'. Đây chính là ô kẹo bị mất!");
                }
            }
        }
    }

    public Vector3 GetWorldPosFromGrid(int x, int y)
    {
        int tileX = x + boardBounds.xMin;
        int tileY = y + boardBounds.yMin;
        return candyTilemap.GetCellCenterWorld(new Vector3Int(tileX, tileY, 0));
    }

    public void SetSwipeHistory(Candy clickedCandy, bool isVertical)
    {
        lastSwappedCandy = clickedCandy;
        lastSwipeWasVertical = isVertical;
    }

    public IEnumerator SwapCandiesRoutine(int x1, int y1, int x2, int y2)
    {
        if (MoveManager.Instance != null && MoveManager.Instance.IsGameOver()) yield break;
        if (isProcessing) yield break;

        Candy candy1 = allCandies[x1, y1];
        Candy candy2 = allCandies[x2, y2];

        if (candy1 == null || candy2 == null) yield break;

        if (candy1.specialType == Candy.SpecialType.Chocolate || candy2.specialType == Candy.SpecialType.Chocolate)
            yield break;

        isProcessing = true;

        allCandies[x1, y1] = candy2;
        allCandies[x2, y2] = candy1;

        candy1.x = x2; candy1.y = y2;
        candy2.x = x1; candy2.y = y1;

        StartCoroutine(MoveCandyAnimation(candy1.transform, GetWorldPosFromGrid(x2, y2), 0.2f));
        yield return StartCoroutine(MoveCandyAnimation(candy2.transform, GetWorldPosFromGrid(x1, y1), 0.2f));

        if (candy1.specialType != Candy.SpecialType.None || candy2.specialType != Candy.SpecialType.None)
        {
            if (CheckAndExecuteSpecialCombo(candy1, candy2))
            {
                if (!isFreeSwitchActive && MoveManager.Instance != null) MoveManager.Instance.UseAMove();
                yield break;
            }
        }

        HashSet<Candy> matches = FindAllMatches();

        if (matches.Count > 0)
        {
            if (ScoreManager.Instance != null) ScoreManager.Instance.ResetCombo();
            
            // CHỈ TRỪ LƯỢT ĐI NẾU KHÔNG PHẢI ĐANG DÙNG FREE SWITCH
            if (!isFreeSwitchActive && MoveManager.Instance != null)
            {
                MoveManager.Instance.UseAMove();
            }

            yield return StartCoroutine(MatchAndFallRoutine(matches));
        }
        else
        {
            bool eitherIsJellyFish = candy1.specialType == Candy.SpecialType.JellyFish || candy2.specialType == Candy.SpecialType.JellyFish;

            if (eitherIsJellyFish)
            {
                Candy jellyCandy = (candy1.specialType == Candy.SpecialType.JellyFish) ? candy1 : candy2;
                ExecuteJellyFishSwapActivation(jellyCandy);

                if (!isFreeSwitchActive && MoveManager.Instance != null) MoveManager.Instance.UseAMove();
                yield break;
            }

            allCandies[x1, y1] = candy1;
            allCandies[x2, y2] = candy2;

            candy1.x = x1; candy1.y = y1;
            candy2.x = x2; candy2.y = y2;

            StartCoroutine(MoveCandyAnimation(candy1.transform, GetWorldPosFromGrid(x1, y1), 0.2f));
            yield return StartCoroutine(MoveCandyAnimation(candy2.transform, GetWorldPosFromGrid(x2, y2), 0.2f));

            ValidateBoardIntegrity("swap không tạo match (đã trả kẹo về vị trí cũ)");
            OnTurnSettledForChocolate();
            isProcessing = false;
        }
    }

    private IEnumerator MatchAndFallRoutine(HashSet<Candy> matches)
    {
        isProcessing = true;

        HashSet<Candy> totalExplodedCandies = GetSpecialExplosionArea(matches);

        ReleaseJellyFishFromMatches(totalExplodedCandies);
        totalExplodedCandies = GetSpecialExplosionArea(totalExplodedCandies);

        ProcessSpecialCandyCreation(matches, totalExplodedCandies);

        DestroyMatches(totalExplodedCandies);
        yield return new WaitForSeconds(0.2f);

        yield return StartCoroutine(DecreaseRowCo());
        yield return new WaitForSeconds(0.1f);

        yield return StartCoroutine(RefillBoardCo());

        HashSet<Candy> nextMatches = FindAllMatches();
        if (nextMatches.Count > 0)
        {
            if (ScoreManager.Instance != null) ScoreManager.Instance.IncreaseCombo();
            yield return StartCoroutine(MatchAndFallRoutine(nextMatches));
        }
        else
        {
            if (ScoreManager.Instance != null) ScoreManager.Instance.ResetCombo();
            ValidateBoardIntegrity("kết thúc chuỗi cascade MatchAndFallRoutine");
            OnTurnSettledForChocolate();
            isProcessing = false;
        }
    }

    private void ProcessSpecialCandyCreation(HashSet<Candy> baseMatches, HashSet<Candy> totalExploded)
    {
        Dictionary<int, List<Candy>> clusterByColor = new Dictionary<int, List<Candy>>();
        foreach (Candy c in baseMatches)
        {
            if (c == null || c.specialType == Candy.SpecialType.ColorBomb || c.specialType == Candy.SpecialType.Chocolate) continue;
            if (!clusterByColor.ContainsKey(c.candyType))
                clusterByColor[c.candyType] = new List<Candy>();
            clusterByColor[c.candyType].Add(c);
        }

        foreach (var pair in clusterByColor)
        {
            List<Candy> matchGroup = pair.Value;
            int colorId = pair.Key;

            if (matchGroup.Count < 4) continue;

            Candy spawnPoint = null;
            foreach (Candy c in matchGroup)
            {
                if (c != null)
                {
                    spawnPoint = c;
                    break;
                }
            }

            if (spawnPoint == null) continue;

            foreach (Candy c in matchGroup)
            {
                if (c != null && c == lastSwappedCandy)
                {
                    spawnPoint = c;
                    break;
                }
            }

            GameObject specialPrefab = null;
            Candy.SpecialType generatedType = Candy.SpecialType.None;

            SpecialCandyUIData data = default;
            bool foundData = false;

            bool traceIsLine = IsLineMatch(matchGroup);
            bool traceIsSquare = IsSquareMatch(matchGroup);
            Debug.Log($"[TRACE MATCH] colorId={colorId}, count={matchGroup.Count}, isLine={traceIsLine}, isSquare={traceIsSquare}, lastSwipeWasVertical={lastSwipeWasVertical}");

            if (matchGroup.Count >= 5 && IsLineMatch(matchGroup))
            {
                specialPrefab = colorBombPrefab;
                generatedType = Candy.SpecialType.ColorBomb;
                foundData = true;
            }
            else if (matchGroup.Count >= 5 && !IsLineMatch(matchGroup))
            {
                foundData = TryGetCandyData(colorId, out data);
                specialPrefab = foundData ? data.wrappedPrefab : null;
                generatedType = Candy.SpecialType.Wrapped;
            }
            else if (IsSquareMatch(matchGroup))
            {
                foundData = TryGetCandyData(colorId, out data);
                specialPrefab = foundData ? data.jellyFishPrefab : null;
                generatedType = Candy.SpecialType.JellyFish;

                foreach (Candy c in matchGroup)
                {
                    if (c != null && c == lastSwappedCandy)
                    {
                        spawnPoint = c;
                        break;
                    }
                }
            }
            else if (matchGroup.Count == 4)
            {
                foundData = TryGetCandyData(colorId, out data);
                if (foundData)
                {
                    specialPrefab = lastSwipeWasVertical ? data.horizontalStripedPrefab : data.verticalStripedPrefab;
                }
                generatedType = lastSwipeWasVertical ? Candy.SpecialType.HorizontalStriped : Candy.SpecialType.VerticalStriped;
            }

            Debug.Log($"[TRACE DECISION] generatedType={generatedType}, specialPrefab={(specialPrefab != null ? specialPrefab.name : "NULL")}, spawnPoint=({spawnPoint.x},{spawnPoint.y})");

            if (specialPrefab != null)
            {
                totalExploded.Remove(spawnPoint);

                int sx = spawnPoint.x;
                int sy = spawnPoint.y;

                if (allCandies[sx, sy] != null) Destroy(allCandies[sx, sy].gameObject);

                Vector3 spawnPos = GetWorldPosFromGrid(sx, sy);
                GameObject specialObj = Instantiate(specialPrefab, spawnPos, Quaternion.identity, this.transform);

                Vector3 cellSize = candyTilemap.cellSize;
                specialObj.transform.localScale = new Vector3(cellSize.x, cellSize.y, 1f);

                Candy specialScript = specialObj.GetComponent<Candy>();

                if (specialScript != null)
                {
                    specialScript.x = sx;
                    specialScript.y = sy;
                    specialScript.candyType = (generatedType == Candy.SpecialType.ColorBomb) ? 999 : colorId;
                    specialScript.specialType = generatedType;

                    allCandies[sx, sy] = specialScript;
                }
                else
                {
                    Debug.LogError($"[CẢNH BÁO CHƯA ĐÍNH SCRIPT]: Prefab '{specialPrefab.name}' của bạn quên chưa kéo script Candy vào trong Asset!");
                    allCandies[sx, sy] = null;
                }
            }
            else
            {
                if (!foundData)
                {
                    Debug.LogError($"[LỖI CANDY DATABASE]: Không tìm thấy entry nào trong candyDatabase có candyTypeId == {colorId}. " +
                                    $"Hãy kiểm tra lại các entry trong BoardManager > Candy Database.");
                }
                else
                {
                    Debug.LogError($"[LỖI THIẾU PREFAB]: Cần tạo '{generatedType}' cho màu '{data.candyColorName}' (candyTypeId={colorId}) " +
                                    $"nhưng field prefab tương ứng trong candyDatabase đang để trống (None). " +
                                    $"Hãy mở BoardManager > Candy Database > entry '{data.candyColorName}' và kéo đúng prefab vào field tương ứng " +
                                    $"(Jelly Fish Prefab / Wrapped Prefab / Striped Prefab).");
                }
            }
        }
    }

    private bool TryGetCandyData(int colorId, out SpecialCandyUIData data)
    {
        int index = candyDatabase.FindIndex(d => d.candyTypeId == colorId);
        if (index < 0)
        {
            data = default;
            return false;
        }
        data = candyDatabase[index];
        return true;
    }

    private bool IsLineMatch(List<Candy> group)
    {
        bool sameX = true; bool sameY = true;
        int firstX = group[0].x; int firstY = group[0].y;
        foreach (Candy c in group)
        {
            if (c.x != firstX) sameX = false;
            if (c.y != firstY) sameY = false;
        }
        return sameX || sameY;
    }

    private bool IsSquareMatch(List<Candy> group)
    {
        if (group.Count < 4) return false;

        foreach (Candy c in group)
        {
            if (c == null) continue;
            int cx = c.x;
            int cy = c.y;

            Candy right = group.Find(g => g != null && g.x == cx + 1 && g.y == cy);
            Candy up = group.Find(g => g != null && g.x == cx && g.y == cy + 1);
            Candy diag = group.Find(g => g != null && g.x == cx + 1 && g.y == cy + 1);

            if (right != null && up != null && diag != null)
            {
                return true;
            }
        }
        return false;
    }

    public HashSet<Candy> GetSpecialExplosionArea(HashSet<Candy> baseMatches)
    {
        HashSet<Candy> extendedExplosions = new HashSet<Candy>(baseMatches);
        Queue<Candy> candiesToEvaluate = new Queue<Candy>(baseMatches);

        while (candiesToEvaluate.Count > 0)
        {
            Candy current = candiesToEvaluate.Dequeue();
            if (current == null) continue;

            switch (current.specialType)
            {
                case Candy.SpecialType.HorizontalStriped:
                    for (int col = 0; col < width; col++)
                        AddCandyToExplosionList(allCandies[col, current.y], extendedExplosions, candiesToEvaluate);
                    break;

                case Candy.SpecialType.VerticalStriped:
                    for (int row = 0; row < height; row++)
                        AddCandyToExplosionList(allCandies[current.x, row], extendedExplosions, candiesToEvaluate);
                    break;

                case Candy.SpecialType.Wrapped:
                    for (int nx = current.x - 1; nx <= current.x + 1; nx++)
                    {
                        for (int ny = current.y - 1; ny <= current.y + 1; ny++)
                        {
                            if (nx >= 0 && nx < width && ny >= 0 && ny < height)
                                AddCandyToExplosionList(allCandies[nx, ny], extendedExplosions, candiesToEvaluate);
                        }
                    }
                    break;
            }
        }
        return extendedExplosions;
    }

    private void AddCandyToExplosionList(Candy target, HashSet<Candy> explosionSet, Queue<Candy> evalQueue)
    {
        if (target != null && target.specialType == Candy.SpecialType.Chocolate) return;

        if (target != null && !explosionSet.Contains(target))
        {
            explosionSet.Add(target);
            evalQueue.Enqueue(target);
        }
    }

    private bool CheckAndExecuteSpecialCombo(Candy c1, Candy c2)
    {
        Candy.SpecialType t1 = c1.specialType;
        Candy.SpecialType t2 = c2.specialType;

        if (t1 == Candy.SpecialType.ColorBomb && t2 == Candy.SpecialType.ColorBomb)
        {
            ExecuteWholeBoardExplosion();
            return true;
        }

        if (t1 == Candy.SpecialType.Wrapped && t2 == Candy.SpecialType.Wrapped)
        {
            ExecuteDoubleWrappedCombo(c2.x, c2.y);
            return true;
        }

        if (t1 == Candy.SpecialType.ColorBomb || t2 == Candy.SpecialType.ColorBomb)
        {
            Candy bomb = (t1 == Candy.SpecialType.ColorBomb) ? c1 : c2;
            Candy special = (t1 == Candy.SpecialType.ColorBomb) ? c2 : c1;

            if (special.specialType == Candy.SpecialType.HorizontalStriped || special.specialType == Candy.SpecialType.VerticalStriped)
            {
                ExecuteColorBombWithStripeCombo(special.candyType);
                return true;
            }
            else if (special.specialType == Candy.SpecialType.Wrapped)
            {
                ExecuteColorBombWithWrappedCombo(special.candyType);
                return true;
            }
            else if (special.specialType == Candy.SpecialType.None)
            {
                ExecuteColorBombWithNormal(special.candyType, bomb);
                return true;
            }
        }

        bool isJelly1 = t1 == Candy.SpecialType.JellyFish;
        bool isJelly2 = t2 == Candy.SpecialType.JellyFish;

        if (isJelly1 && isJelly2)
        {
            ExecuteDoubleJellyFishCombo(c1, c2);
            return true;
        }

        if (isJelly1 || isJelly2)
        {
            Candy jellyCandy = isJelly1 ? c1 : c2;
            Candy otherCandy = isJelly1 ? c2 : c1;

            bool otherIsStriped = otherCandy.specialType == Candy.SpecialType.HorizontalStriped || otherCandy.specialType == Candy.SpecialType.VerticalStriped;
            bool otherIsWrapped = otherCandy.specialType == Candy.SpecialType.Wrapped;
            bool otherIsColorBomb = otherCandy.specialType == Candy.SpecialType.ColorBomb;

            if (otherIsStriped || otherIsWrapped)
            {
                ExecuteJellyFishSpecialComboActivation(jellyCandy, otherCandy, otherCandy.specialType);
                return true;
            }
            else if (otherIsColorBomb)
            {
                ExecuteJellyFishColorBombCombo(jellyCandy, otherCandy);
                return true;
            }
        }

        bool isStripe1 = (t1 == Candy.SpecialType.HorizontalStriped || t1 == Candy.SpecialType.VerticalStriped);
        bool isStripe2 = (t2 == Candy.SpecialType.HorizontalStriped || t2 == Candy.SpecialType.VerticalStriped);

        if ((isStripe1 && t2 == Candy.SpecialType.Wrapped) || (isStripe2 && t1 == Candy.SpecialType.Wrapped))
        {
            ExecuteBigCrossExplosion(c2.x, c2.y);
            return true;
        }

        if (isStripe1 && isStripe2)
        {
            ExecuteNormalCrossExplosion(c2.x, c2.y);
            return true;
        }

        return false;
    }

    private void ExecuteJellyFishSpecialComboActivation(Candy jellyCandy, Candy otherCandy, Candy.SpecialType otherType)
    {
        HashSet<Vector2Int> excluded = new HashSet<Vector2Int>
        {
            new Vector2Int(jellyCandy.x, jellyCandy.y),
            new Vector2Int(otherCandy.x, otherCandy.y)
        };

        HashSet<Candy> targets = new HashSet<Candy> { jellyCandy, otherCandy };

        Vector2Int target = GetRandomJellyFishTarget(excluded);

        if (target.x >= 0 && allCandies[target.x, target.y] != null)
        {
            targets.Add(allCandies[target.x, target.y]);

            if (otherType == Candy.SpecialType.HorizontalStriped)
            {
                for (int col = 0; col < width; col++)
                    if (allCandies[col, target.y] != null) targets.Add(allCandies[col, target.y]);

                Debug.Log($"[KẸO CÁ + SỌC] Cá bơi tới ({target.x},{target.y}) và cắt ngang cả hàng {target.y}.");
            }
            else if (otherType == Candy.SpecialType.VerticalStriped)
            {
                for (int row = 0; row < height; row++)
                    if (allCandies[target.x, row] != null) targets.Add(allCandies[target.x, row]);

                Debug.Log($"[KẸO CÁ + SỌC] Cá bơi tới ({target.x},{target.y}) và cắt dọc cả cột {target.x}.");
            }
            else if (otherType == Candy.SpecialType.Wrapped)
            {
                for (int nx = target.x - 1; nx <= target.x + 1; nx++)
                {
                    for (int ny = target.y - 1; ny <= target.y + 1; ny++)
                    {
                        if (nx >= 0 && nx < width && ny >= 0 && ny < height && allCandies[nx, ny] != null)
                            targets.Add(allCandies[nx, ny]);
                    }
                }

                Debug.Log($"[KẸO CÁ + BỌC] Cá bơi tới ({target.x},{target.y}) và nổ phạm vi 3x3.");
            }
        }
        else
        {
            Debug.LogWarning("[KẸO CÁ COMBO] Không tìm được ô đích nào khác để bơi tới.");
        }

        StartCoroutine(DestroyAndRefillRoutine(GetSpecialExplosionArea(targets)));
    }

    private void ExecuteDoubleJellyFishCombo(Candy c1, Candy c2)
    {
        HashSet<Vector2Int> excluded = new HashSet<Vector2Int>
        {
            new Vector2Int(c1.x, c1.y),
            new Vector2Int(c2.x, c2.y)
        };

        HashSet<Candy> targets = new HashSet<Candy> { c1, c2 };

        const int fishCount = 3;
        int actualShotsFired = 0;

        for (int i = 0; i < fishCount; i++)
        {
            Vector2Int target = GetRandomJellyFishTarget(excluded);
            if (target.x < 0) break;

            Candy targetCandy = allCandies[target.x, target.y];
            if (targetCandy != null)
            {
                targets.Add(targetCandy);
                excluded.Add(target);
                actualShotsFired++;
            }
        }

        Debug.Log($"[KẸO CÁ + KẸO CÁ] Hoán đổi 2 Kẹo Cá -> {actualShotsFired} con cá bơi đi ăn các ô khác trên bàn.");

        StartCoroutine(DestroyAndRefillRoutine(GetSpecialExplosionArea(targets)));
    }

    private void ReleaseJellyFishFromMatches(HashSet<Candy> totalExploded)
    {
        List<Candy> jellyFishesCaught = new List<Candy>();
        foreach (Candy c in totalExploded)
        {
            if (c != null && c.specialType == Candy.SpecialType.JellyFish)
                jellyFishesCaught.Add(c);
        }

        if (jellyFishesCaught.Count == 0) return;

        HashSet<Vector2Int> excluded = new HashSet<Vector2Int>();
        foreach (Candy c in totalExploded)
        {
            if (c != null) excluded.Add(new Vector2Int(c.x, c.y));
        }

        foreach (Candy fish in jellyFishesCaught)
        {
            Vector2Int target = GetRandomJellyFishTarget(excluded);
            if (target.x < 0) continue;

            Candy targetCandy = allCandies[target.x, target.y];
            if (targetCandy != null)
            {
                totalExploded.Add(targetCandy);
                excluded.Add(target);
                Debug.Log($"[KẸO CÁ] 1 con cá được thả ra từ match thường tại ({fish.x},{fish.y}), bơi đi ăn ô ({target.x},{target.y})");
            }
        }
    }

    private Vector2Int GetRandomJellyFishTarget(HashSet<Vector2Int> excluded)
    {
        List<Vector2Int> candidates = new List<Vector2Int>();
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (allCandies[x, y] != null &&
                    allCandies[x, y].specialType != Candy.SpecialType.Chocolate &&
                    !excluded.Contains(new Vector2Int(x, y)))
                {
                    candidates.Add(new Vector2Int(x, y));
                }
            }
        }

        if (candidates.Count == 0) return new Vector2Int(-1, -1);

        return candidates[Random.Range(0, candidates.Count)];
    }

    private void ExecuteJellyFishSwapActivation(Candy jellyCandy)
    {
        HashSet<Vector2Int> excluded = new HashSet<Vector2Int> { new Vector2Int(jellyCandy.x, jellyCandy.y) };
        Vector2Int target = GetRandomJellyFishTarget(excluded);

        HashSet<Candy> targets = new HashSet<Candy> { jellyCandy };

        if (target.x >= 0 && allCandies[target.x, target.y] != null)
        {
            targets.Add(allCandies[target.x, target.y]);
            Debug.Log($"[KẸO CÁ] Kích hoạt bơi đi ăn ô ({target.x},{target.y})");
        }
        else
        {
            Debug.LogWarning("[KẸO CÁ] Không tìm được ô nào khác trên bàn để bơi tới ăn.");
        }

        StartCoroutine(DestroyAndRefillRoutine(GetSpecialExplosionArea(targets)));
    }

    private void ExecuteJellyFishColorBombCombo(Candy jellyCandy, Candy bombCandy)
    {
        int targetColor = jellyCandy.candyType;

        HashSet<Candy> targets = new HashSet<Candy> { jellyCandy, bombCandy };
        List<Candy> schoolOfFish = new List<Candy>();

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Candy c = allCandies[x, y];
                if (c != null && c != jellyCandy && c != bombCandy &&
                    c.candyType == targetColor && c.specialType != Candy.SpecialType.ColorBomb)
                {
                    schoolOfFish.Add(c);
                    targets.Add(c);
                }
            }
        }

        Debug.Log($"[KẸO CÁ + BOM MÀU] Biến {schoolOfFish.Count} viên kẹo màu (candyType={targetColor}) thành đàn cá!");

        HashSet<Vector2Int> excluded = new HashSet<Vector2Int>();
        foreach (Candy c in targets) excluded.Add(new Vector2Int(c.x, c.y));

        int totalFishCount = schoolOfFish.Count + 1;
        int actualShotsFired = 0;
        for (int i = 0; i < totalFishCount; i++)
        {
            Vector2Int target = GetRandomJellyFishTarget(excluded);
            if (target.x < 0) break;

            Candy targetCandy = allCandies[target.x, target.y];
            if (targetCandy != null)
            {
                targets.Add(targetCandy);
                excluded.Add(target);
                actualShotsFired++;
            }
        }

        Debug.Log($"[KẸO CÁ + BOM MÀU] Đàn cá đã bơi đi ăn thêm {actualShotsFired} ô khác trên bàn.");

        StartCoroutine(DestroyAndRefillRoutine(GetSpecialExplosionArea(targets)));
    }

    public void ExecuteWholeBoardExplosion()
    {
        HashSet<Candy> targets = new HashSet<Candy>();
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                if (allCandies[x, y] != null && allCandies[x, y].specialType != Candy.SpecialType.Chocolate)
                    targets.Add(allCandies[x, y]);

        StartCoroutine(DestroyAndRefillRoutine(targets));
    }

    private void ExecuteDoubleWrappedCombo(int targetX, int targetY)
    {
        StartCoroutine(DoubleWrappedRoutine(targetX, targetY));
    }

    private IEnumerator DoubleWrappedRoutine(int centerX, int centerY)
    {
        HashSet<Candy> targets1 = Get5x5ExplosionArea(centerX, centerY);
        HashSet<Candy> totalExploded1 = GetSpecialExplosionArea(targets1);

        DestroyMatches(totalExploded1);
        yield return new WaitForSeconds(0.25f);

        yield return StartCoroutine(DecreaseRowCo());
        yield return new WaitForSeconds(0.1f);

        HashSet<Candy> targets2 = Get5x5ExplosionArea(centerX, centerY);
        HashSet<Candy> totalExploded2 = GetSpecialExplosionArea(targets2);

        DestroyMatches(totalExploded2);
        yield return new WaitForSeconds(0.2f);

        yield return StartCoroutine(DecreaseRowCo());
        yield return StartCoroutine(RefillBoardCo());

        HashSet<Candy> nextMatches = FindAllMatches();
        if (nextMatches.Count > 0) yield return StartCoroutine(MatchAndFallRoutine(nextMatches));
        else
        {
            ValidateBoardIntegrity("kết thúc DoubleWrappedRoutine (combo Wrapped+Wrapped)");
            OnTurnSettledForChocolate();
            isProcessing = false;
        }
    }

    private HashSet<Candy> Get5x5ExplosionArea(int centerX, int centerY)
    {
        HashSet<Candy> area = new HashSet<Candy>();
        for (int nx = centerX - 2; nx <= centerX + 2; nx++)
        {
            for (int ny = centerY - 2; ny <= centerY + 2; ny++)
            {
                if (nx >= 0 && nx < width && ny >= 0 && ny < height)
                {
                    if (allCandies[nx, ny] != null && allCandies[nx, ny].specialType != Candy.SpecialType.Chocolate)
                        area.Add(allCandies[nx, ny]);
                }
            }
        }
        return area;
    }

    private void ExecuteNormalCrossExplosion(int targetX, int targetY)
    {
        HashSet<Candy> targets = new HashSet<Candy>();
        for (int i = 0; i < width; i++) if (allCandies[i, targetY] != null) targets.Add(allCandies[i, targetY]);
        for (int j = 0; j < height; j++) if (allCandies[targetX, j] != null) targets.Add(allCandies[targetX, j]);

        StartCoroutine(DestroyAndRefillRoutine(GetSpecialExplosionArea(targets)));
    }

    private void ExecuteBigCrossExplosion(int targetX, int targetY)
    {
        HashSet<Candy> targets = new HashSet<Candy>();
        for (int i = 0; i < width; i++)
        {
            for (int offset = -1; offset <= 1; offset++)
            {
                int ny = targetY + offset;
                if (ny >= 0 && ny < height && allCandies[i, ny] != null) targets.Add(allCandies[i, ny]);
            }
        }
        for (int j = 0; j < height; j++)
        {
            for (int offset = -1; offset <= 1; offset++)
            {
                int nx = targetX + offset;
                if (nx >= 0 && nx < width && allCandies[nx, j] != null) targets.Add(allCandies[nx, j]);
            }
        }
        StartCoroutine(DestroyAndRefillRoutine(GetSpecialExplosionArea(targets)));
    }

    private void ExecuteColorBombWithNormal(int targetColor, Candy bombCandy)
    {
        HashSet<Candy> targets = new HashSet<Candy> { bombCandy };
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                if (allCandies[x, y] != null && allCandies[x, y].candyType == targetColor)
                    targets.Add(allCandies[x, y]);

        StartCoroutine(DestroyAndRefillRoutine(GetSpecialExplosionArea(targets)));
    }

    private void ExecuteColorBombWithStripeCombo(int targetColor)
    {
        HashSet<Candy> targets = new HashSet<Candy>();

        if (!TryGetCandyData(targetColor, out SpecialCandyUIData data))
        {
            Debug.LogError($"[LỖI CANDY DATABASE]: Không tìm thấy entry với candyTypeId == {targetColor} khi combo Choco+Striped.");
            return;
        }

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Candy c = allCandies[x, y];
                if (c != null && (c.candyType == targetColor || c.specialType == Candy.SpecialType.ColorBomb))
                {
                    targets.Add(c);
                    if (c.specialType != Candy.SpecialType.ColorBomb)
                    {
                        GameObject newPrefab = Random.value > 0.5f ? data.horizontalStripedPrefab : data.verticalStripedPrefab;
                        Candy.SpecialType newStripeType = Random.value > 0.5f ? Candy.SpecialType.HorizontalStriped : Candy.SpecialType.VerticalStriped;

                        if (newPrefab == null)
                        {
                            Debug.LogError($"[LỖI THIẾU PREFAB]: Striped prefab của màu '{data.candyColorName}' chưa được gán trong candyDatabase.");
                            continue;
                        }

                        Vector3 pos = GetWorldPosFromGrid(c.x, c.y);
                        int oldX = c.x, oldY = c.y;
                        Destroy(c.gameObject);

                        GameObject obj = Instantiate(newPrefab, pos, Quaternion.identity, this.transform);
                        Vector3 cellSize = candyTilemap.cellSize;
                        obj.transform.localScale = new Vector3(cellSize.x, cellSize.y, 1f);

                        Candy script = obj.GetComponent<Candy>();
                        script.x = oldX; script.y = oldY; script.candyType = targetColor;
                        script.specialType = newStripeType;
                        allCandies[oldX, oldY] = script;
                        targets.Add(script);
                    }
                }
            }
        }
        StartCoroutine(DestroyAndRefillRoutine(GetSpecialExplosionArea(targets)));
    }

    private void ExecuteColorBombWithWrappedCombo(int targetColor)
    {
        HashSet<Candy> targets = new HashSet<Candy>();

        if (!TryGetCandyData(targetColor, out SpecialCandyUIData data))
        {
            Debug.LogError($"[LỖI CANDY DATABASE]: Không tìm thấy entry với candyTypeId == {targetColor} khi combo Choco+Wrapped.");
            return;
        }

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Candy c = allCandies[x, y];
                if (c != null && (c.candyType == targetColor || c.specialType == Candy.SpecialType.ColorBomb))
                {
                    targets.Add(c);
                    if (c.specialType != Candy.SpecialType.ColorBomb)
                    {
                        if (data.wrappedPrefab == null)
                        {
                            Debug.LogError($"[LỖI THIẾU PREFAB]: Wrapped prefab của màu '{data.candyColorName}' chưa được gán trong candyDatabase.");
                            continue;
                        }

                        Vector3 pos = GetWorldPosFromGrid(c.x, c.y);
                        int oldX = c.x, oldY = c.y;
                        Destroy(c.gameObject);

                        GameObject obj = Instantiate(data.wrappedPrefab, pos, Quaternion.identity, this.transform);
                        Vector3 cellSize = candyTilemap.cellSize;
                        obj.transform.localScale = new Vector3(cellSize.x, cellSize.y, 1f);

                        Candy script = obj.GetComponent<Candy>();
                        script.x = oldX; script.y = oldY; script.candyType = targetColor;
                        script.specialType = Candy.SpecialType.Wrapped;
                        allCandies[oldX, oldY] = script;
                        targets.Add(script);
                    }
                }
            }
        }
        StartCoroutine(DestroyAndRefillRoutine(GetSpecialExplosionArea(targets)));
    }

    private IEnumerator DestroyAndRefillRoutine(HashSet<Candy> targets)
    {
        DestroyMatches(targets);
        yield return new WaitForSeconds(0.2f);
        yield return StartCoroutine(DecreaseRowCo());
        yield return StartCoroutine(RefillBoardCo());

        HashSet<Candy> nextMatches = FindAllMatches();
        if (nextMatches.Count > 0) yield return StartCoroutine(MatchAndFallRoutine(nextMatches));
        else
        {
            ValidateBoardIntegrity("kết thúc DestroyAndRefillRoutine (combo explosion)");
            OnTurnSettledForChocolate();
            isProcessing = false;
        }
    }

    private void DestroyMatches(HashSet<Candy> matches)
    {
        if (matches == null || matches.Count == 0) return;

        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.AddScore(matches.Count);
        }

        foreach (Candy candy in matches)
        {
            if (candy != null)
            {
                if (QuestManager.Instance != null)
                {
                    QuestManager.Instance.CheckCandyDestroyed(candy.candyType);

                    if (candy.specialType != Candy.SpecialType.None &&
                        candy.specialType != Candy.SpecialType.Chocolate)
                    {
                        if (candy.specialType == Candy.SpecialType.JellyFish)
                        {
                            QuestManager.Instance.OnJellyCleared();
                        }
                        QuestManager.Instance.OnSpecialCandyActivated(candy.specialType);
                    }
                }

                allCandies[candy.x, candy.y] = null;
                Destroy(candy.gameObject);
            }
        }

        DestroyAdjacentChocolate(matches);
    }

    private void DestroyMatchesSilent(HashSet<Candy> matches)
    {
        foreach (Candy candy in matches)
        {
            if (candy != null)
            {
                allCandies[candy.x, candy.y] = null;
                Destroy(candy.gameObject);
            }
        }
    }

    private IEnumerator DecreaseRowCo()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                try
                {
                    if (allCandies[x, y] != null && allCandies[x, y].specialType == Candy.SpecialType.Chocolate)
                        continue;

                    if (allCandies[x, y] == null)
                    {
                        for (int k = y + 1; k < height; k++)
                        {
                            if (allCandies[x, k] != null && allCandies[x, k].specialType == Candy.SpecialType.Chocolate)
                                continue;

                            if (allCandies[x, k] != null)
                            {
                                allCandies[x, y] = allCandies[x, k];
                                allCandies[x, y].y = y;
                                allCandies[x, k] = null;

                                Vector3 targetPos = GetWorldPosFromGrid(x, y);
                                StartCoroutine(MoveCandyAnimation(allCandies[x, y].transform, targetPos, 0.15f));
                                break;
                            }
                        }
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[LỖI DECREASE ROW - EXCEPTION] tại ô ({x},{y}): {e.GetType().Name} - {e.Message}\n{e.StackTrace}");
                }
            }
        }
        yield return new WaitForSeconds(0.15f);
    }

    private IEnumerator RefillBoardCo()
    {
        Vector3 cellSize = candyTilemap.cellSize;
        bool useDatabase = (candyDatabase != null && candyDatabase.Count > 0);

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (allCandies[x, y] == null)
                {
                    try
                    {
                        Vector3 spawnPos = GetWorldPosFromGrid(x, height - 1);
                        spawnPos.y += cellSize.y;

                        GameObject newCandyObj = null;
                        int assignedTypeID = 0;

                        if (useDatabase)
                        {
                            int randomIndex = Random.Range(0, candyDatabase.Count);
                            SpecialCandyUIData colorData = candyDatabase[randomIndex];

                            if (colorData.normalCandyPrefab != null)
                            {
                                newCandyObj = Instantiate(colorData.normalCandyPrefab, spawnPos, Quaternion.identity);
                            }
                            else if (candyPrefabs != null && randomIndex < candyPrefabs.Length)
                            {
                                newCandyObj = Instantiate(candyPrefabs[randomIndex], spawnPos, Quaternion.identity);
                            }

                            assignedTypeID = colorData.candyTypeId;
                        }
                        else if (candyPrefabs != null && candyPrefabs.Length > 0)
                        {
                            int randomIndex = Random.Range(0, candyPrefabs.Length);
                            newCandyObj = Instantiate(candyPrefabs[randomIndex], spawnPos, Quaternion.identity);
                            assignedTypeID = randomIndex;
                        }

                        if (newCandyObj != null)
                        {
                            newCandyObj.transform.parent = this.transform;
                            newCandyObj.transform.localScale = new Vector3(cellSize.x, cellSize.y, 1f);

                            Candy candyScript = newCandyObj.GetComponent<Candy>();
                            candyScript.x = x;
                            candyScript.y = y;
                            candyScript.candyType = assignedTypeID;
                            candyScript.specialType = Candy.SpecialType.None;

                            allCandies[x, y] = candyScript;

                            Vector3 targetPos = GetWorldPosFromGrid(x, y);
                            StartCoroutine(MoveCandyAnimation(newCandyObj.transform, targetPos, 0.2f));
                        }
                        else
                        {
                            Debug.LogError($"[LỖI REFILL]: Không có prefab nào khả dụng để tạo kẹo tại ô ({x},{y}). Kiểm tra candyDatabase / candyPrefabs.");
                        }
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError($"[LỖI REFILL - EXCEPTION] tại ô ({x},{y}): {e.GetType().Name} - {e.Message}\n{e.StackTrace}");
                    }
                }
            }
        }
        yield return new WaitForSeconds(0.2f);
    }

    private IEnumerator MoveCandyAnimation(Transform candyTransform, Vector3 targetPos, float duration)
    {
        float time = 0;
        Vector3 startPos = candyTransform.position;
        while (time < duration)
        {
            if (candyTransform == null) yield break;
            candyTransform.position = Vector3.Lerp(startPos, targetPos, time / duration);
            time += Time.deltaTime;
            yield return null;
        }
        if (candyTransform != null) candyTransform.position = targetPos;
    }

    public HashSet<Candy> FindAllMatches()
    {
        HashSet<Candy> matchingCandies = new HashSet<Candy>();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width - 2; x++)
            {
                Candy c1 = allCandies[x, y]; Candy c2 = allCandies[x + 1, y]; Candy c3 = allCandies[x + 2, y];
                if (c1 != null && c2 != null && c3 != null && c1.candyType == c2.candyType && c2.candyType == c3.candyType)
                {
                    if (c1.specialType == Candy.SpecialType.ColorBomb ||
                        c2.specialType == Candy.SpecialType.ColorBomb ||
                        c3.specialType == Candy.SpecialType.ColorBomb) continue;

                    if (c1.specialType == Candy.SpecialType.Chocolate ||
                        c2.specialType == Candy.SpecialType.Chocolate ||
                        c3.specialType == Candy.SpecialType.Chocolate) continue;

                    matchingCandies.Add(c1);
                    matchingCandies.Add(c2);
                    matchingCandies.Add(c3);
                }
            }
        }

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height - 2; y++)
            {
                Candy c1 = allCandies[x, y]; Candy c2 = allCandies[x, y + 1]; Candy c3 = allCandies[x, y + 2];
                if (c1 != null && c2 != null && c3 != null && c1.candyType == c2.candyType && c2.candyType == c3.candyType)
                {
                    if (c1.specialType == Candy.SpecialType.ColorBomb ||
                        c2.specialType == Candy.SpecialType.ColorBomb ||
                        c3.specialType == Candy.SpecialType.ColorBomb) continue;

                    if (c1.specialType == Candy.SpecialType.Chocolate ||
                        c2.specialType == Candy.SpecialType.Chocolate ||
                        c3.specialType == Candy.SpecialType.Chocolate) continue;

                    matchingCandies.Add(c1);
                    matchingCandies.Add(c2);
                    matchingCandies.Add(c3);
                }
            }
        }

        for (int x = 0; x < width - 1; x++)
        {
            for (int y = 0; y < height - 1; y++)
            {
                Candy c1 = allCandies[x, y];
                Candy c2 = allCandies[x + 1, y];
                Candy c3 = allCandies[x, y + 1];
                Candy c4 = allCandies[x + 1, y + 1];

                if (c1 != null && c2 != null && c3 != null && c4 != null)
                {
                    if (c1.specialType == Candy.SpecialType.ColorBomb || c2.specialType == Candy.SpecialType.ColorBomb ||
                        c3.specialType == Candy.SpecialType.ColorBomb || c4.specialType == Candy.SpecialType.ColorBomb)
                        continue;

                    if (c1.specialType == Candy.SpecialType.Chocolate || c2.specialType == Candy.SpecialType.Chocolate ||
                        c3.specialType == Candy.SpecialType.Chocolate || c4.specialType == Candy.SpecialType.Chocolate)
                        continue;

                    if (c1.candyType == c2.candyType && c1.candyType == c3.candyType && c1.candyType == c4.candyType)
                    {
                        matchingCandies.Add(c1);
                        matchingCandies.Add(c2);
                        matchingCandies.Add(c3);
                        matchingCandies.Add(c4);
                    }
                }
            }
        }

        return matchingCandies;
    }

    // ================= HỆ THỐNG CHOCOLATE OBSTACLE =================

    public void SpawnInitialChocolate(int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2Int pos = GetRandomNonChocolateCell();
            if (pos.x < 0) break;
            ConvertToChocolate(pos.x, pos.y);
        }
    }

    private void ConvertToChocolate(int x, int y)
    {
        if (x < 0 || x >= width || y < 0 || y >= height) return;
        if (allCandies[x, y] != null && allCandies[x, y].specialType == Candy.SpecialType.Chocolate) return;

        if (allCandies[x, y] != null)
        {
            Destroy(allCandies[x, y].gameObject);
        }

        if (chocolatePrefab == null)
        {
            Debug.LogError("[CHOCOLATE] Chưa gán chocolatePrefab trong Inspector của BoardManager!");
            return;
        }

        Vector3 spawnPos = GetWorldPosFromGrid(x, y);
        GameObject obj = Instantiate(chocolatePrefab, spawnPos, Quaternion.identity, this.transform);

        Vector3 cellSize = candyTilemap.cellSize;
        obj.transform.localScale = new Vector3(cellSize.x, cellSize.y, 1f);

        Candy script = obj.GetComponent<Candy>();
        if (script != null)
        {
            script.x = x;
            script.y = y;
            script.candyType = CHOCOLATE_COLOR_ID;
            script.specialType = Candy.SpecialType.Chocolate;
            allCandies[x, y] = script;
        }
        else
        {
            Debug.LogError("[CHOCOLATE] Prefab Chocolate chưa gắn script Candy!");
        }
    }

    private Vector2Int GetRandomNonChocolateCell()
    {
        List<Vector2Int> candidates = new List<Vector2Int>();
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (allCandies[x, y] != null && allCandies[x, y].specialType != Candy.SpecialType.Chocolate)
                    candidates.Add(new Vector2Int(x, y));
            }
        }
        if (candidates.Count == 0) return new Vector2Int(-1, -1);
        return candidates[Random.Range(0, candidates.Count)];
    }

    private void OnTurnSettledForChocolate()
    {
        turnsSinceLastChocolateDestroyed++;

        if (turnsSinceLastChocolateDestroyed >= turnsWithoutDestroyBeforeSpread)
        {
            SpreadChocolateStep();
            ChocolateMachineTick();
            turnsSinceLastChocolateDestroyed = 0;
        }
    }

    private void SpreadChocolateStep()
    {
        List<Vector2Int> currentChocolates = new List<Vector2Int>();
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (allCandies[x, y] != null && allCandies[x, y].specialType == Candy.SpecialType.Chocolate)
                    currentChocolates.Add(new Vector2Int(x, y));
            }
        }

        foreach (Vector2Int choco in currentChocolates)
        {
            List<Vector2Int> neighbors = new List<Vector2Int>
            {
                new Vector2Int(choco.x + 1, choco.y),
                new Vector2Int(choco.x - 1, choco.y),
                new Vector2Int(choco.x, choco.y + 1),
                new Vector2Int(choco.x, choco.y - 1),
            };

            List<Vector2Int> validTargets = new List<Vector2Int>();
            foreach (Vector2Int n in neighbors)
            {
                if (n.x < 0 || n.x >= width || n.y < 0 || n.y >= height) continue;
                if (allCandies[n.x, n.y] == null) continue;
                if (allCandies[n.x, n.y].specialType == Candy.SpecialType.Chocolate) continue;
                validTargets.Add(n);
            }

            if (validTargets.Count > 0)
            {
                Vector2Int target = validTargets[Random.Range(0, validTargets.Count)];
                ConvertToChocolate(target.x, target.y);
                Debug.Log($"[CHOCOLATE] Lan từ ({choco.x},{choco.y}) sang ({target.x},{target.y})");
            }
        }
    }

    private void ChocolateMachineTick()
    {
        foreach (Vector2Int machinePos in chocolateMachinePositions)
        {
            List<Vector2Int> neighbors = new List<Vector2Int>
            {
                new Vector2Int(machinePos.x + 1, machinePos.y),
                new Vector2Int(machinePos.x - 1, machinePos.y),
                new Vector2Int(machinePos.x, machinePos.y + 1),
                new Vector2Int(machinePos.x, machinePos.y - 1),
            };

            List<Vector2Int> validTargets = new List<Vector2Int>();
            foreach (Vector2Int n in neighbors)
            {
                if (n.x < 0 || n.x >= width || n.y < 0 || n.y >= height) continue;
                if (allCandies[n.x, n.y] == null) continue;
                if (allCandies[n.x, n.y].specialType == Candy.SpecialType.Chocolate) continue;
                validTargets.Add(n);
            }

            if (validTargets.Count > 0)
            {
                Vector2Int target = validTargets[Random.Range(0, validTargets.Count)];
                ConvertToChocolate(target.x, target.y);
                Debug.Log($"[CHOCOLATE MACHINE] Máy tại ({machinePos.x},{machinePos.y}) đẻ thêm Chocolate tại ({target.x},{target.y})");
            }
        }
    }

    private void DestroyAdjacentChocolate(HashSet<Candy> destroyedCandies)
    {
        HashSet<Vector2Int> destroyedPositions = new HashSet<Vector2Int>();
        foreach (Candy c in destroyedCandies)
        {
            if (c != null) destroyedPositions.Add(new Vector2Int(c.x, c.y));
        }

        HashSet<Vector2Int> chocolateToDestroy = new HashSet<Vector2Int>();
        foreach (Vector2Int pos in destroyedPositions)
        {
            Vector2Int[] neighbors = new Vector2Int[]
            {
                new Vector2Int(pos.x + 1, pos.y),
                new Vector2Int(pos.x - 1, pos.y),
                new Vector2Int(pos.x, pos.y + 1),
                new Vector2Int(pos.x, pos.y - 1),
            };

            foreach (Vector2Int n in neighbors)
            {
                if (n.x < 0 || n.x >= width || n.y < 0 || n.y >= height) continue;
                if (allCandies[n.x, n.y] != null && allCandies[n.x, n.y].specialType == Candy.SpecialType.Chocolate)
                {
                    chocolateToDestroy.Add(n);
                }
            }
        }

        if (chocolateToDestroy.Count > 0)
        {
            turnsSinceLastChocolateDestroyed = 0;
        }

        foreach (Vector2Int pos in chocolateToDestroy)
        {
            if (allCandies[pos.x, pos.y] != null)
            {
                Debug.Log($"[CHOCOLATE] Bị phá hủy tại ({pos.x},{pos.y}) do match liền kề.");

                if (QuestManager.Instance != null)
                {
                    QuestManager.Instance.OnChocolateCleared();
                }

                Destroy(allCandies[pos.x, pos.y].gameObject);
                allCandies[pos.x, pos.y] = null;
            }
        }
    }

    // ================= BOOSTER TRONG GAME (Hammer / Free Switch / Coconut Wheel / UFO / Party) =================

    public void ExecuteHammerOnCell(int x, int y)
    {
        if (x < 0 || x >= width || y < 0 || y >= height) return;
        Candy target = allCandies[x, y];
        if (target == null) return;

        HashSet<Candy> targets = new HashSet<Candy> { target };
        StartCoroutine(DestroyAndRefillRoutine(GetSpecialExplosionArea(targets)));
    }

    public void ExecuteFreeSwitch(int x1, int y1, int x2, int y2)
    {
        Candy c1 = allCandies[x1, y1];
        Candy c2 = allCandies[x2, y2];
        if (c1 == null || c2 == null) return;
        if (c1.specialType == Candy.SpecialType.Chocolate || c2.specialType == Candy.SpecialType.Chocolate) return;

        StartCoroutine(FreeSwitchRoutine(x1, y1, x2, y2));
    }

    private IEnumerator FreeSwitchRoutine(int x1, int y1, int x2, int y2)
    {
        isProcessing = true;
        isFreeSwitchActive = true; // Bật cờ Free Switch

        Candy candy1 = allCandies[x1, y1];
        Candy candy2 = allCandies[x2, y2];

        allCandies[x1, y1] = candy2;
        allCandies[x2, y2] = candy1;

        candy1.x = x2; candy1.y = y2;
        candy2.x = x1; candy2.y = y1;

        StartCoroutine(MoveCandyAnimation(candy1.transform, GetWorldPosFromGrid(x2, y2), 0.2f));
        yield return StartCoroutine(MoveCandyAnimation(candy2.transform, GetWorldPosFromGrid(x1, y1), 0.2f));

        HashSet<Candy> matches = FindAllMatches();
        if (matches.Count > 0)
        {
            yield return StartCoroutine(MatchAndFallRoutine(matches));
        }

        isFreeSwitchActive = false; // Tắt cờ trả lại trạng thái bình thường
        isProcessing = false;
    }

    public IEnumerator ExecuteCoconutWheelRoutine(int startX, int startY, bool isVertical, int stepDirection)
    {
        isProcessing = true;

        List<Candy> createdStripedCandies = new List<Candy>();
        int steps = 3; // Lăn qua 3 ô theo hướng vuốt

        for (int i = 0; i < steps; i++)
        {
            // Nhủ nhân với stepDirection: +1 (phải/trên) hoặc -1 (trai/dưới)
            int currentX = startX + (isVertical ? 0 : i * stepDirection);
            int currentY = startY + (isVertical ? i * stepDirection : 0);

            if (currentX >= 0 && currentX < width && currentY >= 0 && currentY < height)
            {
                Candy targetCandy = allCandies[currentX, currentY];

                if (targetCandy != null && targetCandy.specialType != Candy.SpecialType.Chocolate)
                {
                    // Vuốt Dọc -> Tạo kẹo sọc Ngang để nổ quét cả dòng ngang
                    // Vuốt Ngang -> Tạo kẹo sọc Dọc để nổ quét cả cột dọc
                    Candy.SpecialType newStripedType = isVertical ? 
                        Candy.SpecialType.HorizontalStriped : 
                        Candy.SpecialType.VerticalStriped;

                    // Chuyển kẹo thành kẹo sọc giữ nguyên màu gốc
                    MakeCandyStriped(targetCandy, newStripedType);
                    createdStripedCandies.Add(targetCandy);

                    // Delay nhỏ tạo hiệu ứng bánh xe lăn đến đâu biến kẹo đến đó
                    yield return new WaitForSeconds(0.12f);
                }
            }
        }

        // Chờ 0.2s cho kẹo sọc hiện rõ trước khi nổ
        yield return new WaitForSeconds(0.2f);

        // Kích hoạt toàn bộ kẹo sọc vừa tạo
        HashSet<Candy> matchedCandies = new HashSet<Candy>();

        foreach (Candy stripedCandy in createdStripedCandies)
        {
            if (stripedCandy != null)
            {
                GetStripedMatches(stripedCandy, matchedCandies);
            }
        }

        // Cho nổ và rơi kẹo
        yield return StartCoroutine(MatchAndFallRoutine(matchedCandies));

        isProcessing = false;
    }
    // --- HÀM TRỢ GIÚP 1: Chuyển đổi kẹo thường thành kẹo sọc ---
    private void MakeCandyStriped(Candy candy, Candy.SpecialType stripedType)
    {
        candy.specialType = stripedType;
        candy.UpdateCandySprite(); // Cập nhật hình ảnh sang kẹo sọc
    }

    private void GetStripedMatches(Candy stripedCandy, HashSet<Candy> matches)
    {
        if (matches.Contains(stripedCandy)) return;
        matches.Add(stripedCandy);

        if (stripedCandy.specialType == Candy.SpecialType.HorizontalStriped)
        {
            for (int x = 0; x < width; x++)
            {
                Candy c = allCandies[x, stripedCandy.y];
                if (c != null && !matches.Contains(c))
                {
                    matches.Add(c);
                    // Nổ dây chuyền nếu gặp thêm kẹo sọc khác trên đường
                    if (c.specialType == Candy.SpecialType.HorizontalStriped || c.specialType == Candy.SpecialType.VerticalStriped)
                    {
                        GetStripedMatches(c, matches);
                    }
                }
            }
        }
        else if (stripedCandy.specialType == Candy.SpecialType.VerticalStriped)
        {
            for (int y = 0; y < height; y++)
            {
                Candy c = allCandies[stripedCandy.x, y];
                if (c != null && !matches.Contains(c))
                {
                    matches.Add(c);
                    // Nổ dây chuyền nếu gặp thêm kẹo sọc khác trên đường
                    if (c.specialType == Candy.SpecialType.HorizontalStriped || c.specialType == Candy.SpecialType.VerticalStriped)
                    {
                        GetStripedMatches(c, matches);
                    }
                }
            }
        }
    }

    public void ExecuteCoconutWheel(int startX, int startY, bool isVertical, int stepDirection = 1)
    {
        if (isProcessing) return;
        StartCoroutine(ExecuteCoconutWheelRoutine(startX, startY, isVertical, stepDirection));
    }

    public void ExecuteUFOBooster()
    {
        List<Vector2Int> candidates = new List<Vector2Int>();
        for (int cx = 0; cx < width; cx++)
            for (int cy = 0; cy < height; cy++)
                if (allCandies[cx, cy] != null && allCandies[cx, cy].specialType == Candy.SpecialType.None)
                    candidates.Add(new Vector2Int(cx, cy));

        HashSet<Candy> targets = new HashSet<Candy>();
        int shots = Mathf.Min(3, candidates.Count);

        for (int i = 0; i < shots; i++)
        {
            int idx = Random.Range(0, candidates.Count);
            Vector2Int pos = candidates[idx];
            candidates.RemoveAt(idx);

            Candy c = allCandies[pos.x, pos.y];
            if (!TryGetCandyData(c.candyType, out SpecialCandyUIData data) || data.wrappedPrefab == null) continue;

            int colorId = c.candyType;
            Destroy(c.gameObject);

            Vector3 wp = GetWorldPosFromGrid(pos.x, pos.y);
            GameObject obj = Instantiate(data.wrappedPrefab, wp, Quaternion.identity, this.transform);
            Vector3 cellSize = candyTilemap.cellSize;
            obj.transform.localScale = new Vector3(cellSize.x, cellSize.y, 1f);

            Candy script = obj.GetComponent<Candy>();
            script.x = pos.x; script.y = pos.y; script.candyType = colorId;
            script.specialType = Candy.SpecialType.Wrapped;
            allCandies[pos.x, pos.y] = script;
            targets.Add(script);
        }

        StartCoroutine(DestroyAndRefillRoutine(GetSpecialExplosionArea(targets)));
    }

    public void ExecutePartyBooster()
    {
        ExecuteWholeBoardExplosion();
    }

    // --- HÀM LẤY SPRITE TỪ PREFAB TRONG DATABASE (CHUẨN VỚI PROJECT) ---
    public Sprite GetCandySprite(int candyType, Candy.SpecialType specialType)
    {
        // 1. Nếu là ColorBomb (Bom màu)
        if (specialType == Candy.SpecialType.ColorBomb)
        {
            if (colorBombPrefab != null)
            {
                SpriteRenderer sr = colorBombPrefab.GetComponent<SpriteRenderer>();
                if (sr != null) return sr.sprite;
            }
            return null;
        }

        // 2. Tìm dữ liệu theo candyType trong candyDatabase
        if (TryGetCandyData(candyType, out SpecialCandyUIData data))
        {
            GameObject targetPrefab = null;

            switch (specialType)
            {
                case Candy.SpecialType.HorizontalStriped:
                    targetPrefab = data.horizontalStripedPrefab;
                    break;
                case Candy.SpecialType.VerticalStriped:
                    targetPrefab = data.verticalStripedPrefab;
                    break;
                case Candy.SpecialType.Wrapped:
                    targetPrefab = data.wrappedPrefab;
                    break;
                case Candy.SpecialType.JellyFish:
                    targetPrefab = data.jellyFishPrefab;
                    break;
                case Candy.SpecialType.None:
                default:
                    targetPrefab = data.normalCandyPrefab;
                    break;
            }

            if (targetPrefab != null)
            {
                SpriteRenderer sr = targetPrefab.GetComponent<SpriteRenderer>();
                if (sr != null) return sr.sprite;
            }
        }

        return null;
    }
}