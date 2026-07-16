using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[System.Serializable]
public struct SpecialCandyUIData
{
    public string candyColorName;       // Tên màu kẹo (Blue, Green, Orange...)
    public int candyTypeId;             // ID của màu kẹo tương ứng

    [Header("Candy Prefabs UI")]
    public GameObject normalCandyPrefab;       // Prefab kẹo thường gốc
    public GameObject horizontalStripedPrefab; // Prefab kẹo sọc ngang
    public GameObject verticalStripedPrefab;   // Prefab kẹo sọc dọc
    public GameObject wrappedPrefab;           // Prefab kẹo bọc

    public GameObject jellyFishPrefab;         // Prefab kẹo cá thường
    public GameObject jellyFishStripedPrefab;  // Prefab kẹo cá sọc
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
    public GameObject colorBombPrefab; // Prefab viên Choco đa sắc độc lập
    public GameObject luckyCandyPrefab; // Prefab viên kẹo chữ V (Lucky Candy)

    [Header("Board Settings")]
    public int width = 8;
    public int height = 9;

    public Candy[,] allCandies;

    private BoundsInt boardBounds;
    private bool isProcessing = false;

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

        // 1. Nạp đầy kẹo ngẫu nhiên ban đầu
        yield return StartCoroutine(RefillBoardCo());

        // 2. Khử các chuỗi trùng lặp ban đầu ngẫu nhiên
        HashSet<Candy> matches = FindAllMatches();
        while (matches.Count > 0)
        {
            DestroyMatchesSilent(matches);
            yield return new WaitForSeconds(0.2f);
            yield return StartCoroutine(DecreaseRowCo());
            yield return StartCoroutine(RefillBoardCo());
            matches = FindAllMatches();
        }

        // ================= KÍCH HOẠT 3 BOOSTER TRƯỚC TRẬN =================
        ApplyPreGameBoosters();
        // =========================================================================

        ValidateBoardIntegrity("khởi tạo bàn cờ ban đầu (InitializeBoardRoutine)");
        isProcessing = false;
    }

    private void ApplyPreGameBoosters()
    {
        // --- BOOSTER 1: CHOCO (COLOR BOMB) ---
        int isChocoSelected = PlayerPrefs.GetInt("Booster_Choco_Selected", 0);
        if (isChocoSelected == 1)
        {
            DeductBoosterQty("Booster_Choco");
            SpawnChocoBoosterOnStart();
            PlayerPrefs.SetInt("Booster_Choco_Selected", 0);
        }

        // --- BOOSTER 2: SỌC & BỌC (STRIPED & WRAPPED combo) ---
        int isStripedWrappedSelected = PlayerPrefs.GetInt("Booster_Striped_Selected", 0);
        if (isStripedWrappedSelected == 1)
        {
            DeductBoosterQty("Booster_Striped");
            SpawnSingleSpecialCandy(Candy.SpecialType.HorizontalStriped);
            SpawnSingleSpecialCandy(Candy.SpecialType.Wrapped);
            PlayerPrefs.SetInt("Booster_Striped_Selected", 0);
        }

        // --- BOOSTER 3: KẸO CHỮ V (LUCKY CANDY) ---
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

        isProcessing = true;

        allCandies[x1, y1] = candy2;
        allCandies[x2, y2] = candy1;

        candy1.x = x2; candy1.y = y2;
        candy2.x = x1; candy2.y = y1;

        StartCoroutine(MoveCandyAnimation(candy1.transform, GetWorldPosFromGrid(x2, y2), 0.2f));
        yield return StartCoroutine(MoveCandyAnimation(candy2.transform, GetWorldPosFromGrid(x1, y1), 0.2f));

        if (candy1.specialType != Candy.SpecialType.None || candy2.specialType != Candy.SpecialType.None)
        {
            // Kiểm tra các combo kẹo đặc biệt (bao gồm cả JellyFish + Kẹo Sọc/Kẹo bọc/Bom Màu)
            if (CheckAndExecuteSpecialCombo(candy1, candy2))
            {
                if (MoveManager.Instance != null) MoveManager.Instance.UseAMove();
                yield break;
            }

            // MỚI: Kích hoạt vuốt kẹo cá trực tiếp với kẹo thường khác màu (Không tạo Match)
            if (candy1.specialType == Candy.SpecialType.JellyFish && candy2.specialType == Candy.SpecialType.None)
            {
                ExecuteSingleJellyFishActive(candy1);
                if (MoveManager.Instance != null) MoveManager.Instance.UseAMove();
                yield break;
            }
            else if (candy2.specialType == Candy.SpecialType.JellyFish && candy1.specialType == Candy.SpecialType.None)
            {
                ExecuteSingleJellyFishActive(candy2);
                if (MoveManager.Instance != null) MoveManager.Instance.UseAMove();
                yield break;
            }
        }

        HashSet<Candy> matches = FindAllMatches();

        if (matches.Count > 0)
        {
            if (ScoreManager.Instance != null) ScoreManager.Instance.ResetCombo();
            if (MoveManager.Instance != null) MoveManager.Instance.UseAMove();

            yield return StartCoroutine(MatchAndFallRoutine(matches));
        }
        else
        {
            allCandies[x1, y1] = candy1;
            allCandies[x2, y2] = candy2;

            candy1.x = x1; candy1.y = y1;
            candy2.x = x2; candy2.y = y2;

            StartCoroutine(MoveCandyAnimation(candy1.transform, GetWorldPosFromGrid(x1, y1), 0.2f));
            yield return StartCoroutine(MoveCandyAnimation(candy2.transform, GetWorldPosFromGrid(x2, y2), 0.2f));

            ValidateBoardIntegrity("swap không tạo match (đã trả kẹo về vị trí cũ)");
            isProcessing = false;
        }
    }

    private IEnumerator MatchAndFallRoutine(HashSet<Candy> matches)
    {
        isProcessing = true;

        HashSet<Candy> totalExplodedCandies = GetSpecialExplosionArea(matches);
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
            isProcessing = false;
        }
    }

    private void ProcessSpecialCandyCreation(HashSet<Candy> baseMatches, HashSet<Candy> totalExploded)
    {
        Dictionary<int, List<Candy>> clusterByColor = new Dictionary<int, List<Candy>>();
        foreach (Candy c in baseMatches)
        {
            if (c == null || c.specialType == Candy.SpecialType.ColorBomb) continue;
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

            // 1. Kiểm tra kẹo Choco (5 viên thẳng hàng)
            if (matchGroup.Count >= 5 && IsLineMatch(matchGroup))
            {
                specialPrefab = colorBombPrefab;
                generatedType = Candy.SpecialType.ColorBomb;
                foundData = true;
            }
            // 2. Kiểm tra kẹo bọc Wrapped (T-shape, L-shape từ 5 viên trở lên)
            else if (matchGroup.Count >= 5 && !IsLineMatch(matchGroup))
            {
                foundData = TryGetCandyData(colorId, out data);
                specialPrefab = foundData ? data.wrappedPrefab : null;
                generatedType = Candy.SpecialType.Wrapped;
            }
            // 3. ƯU TIÊN SỐ 1: Kiểm tra ô vuông 2x2 để tạo KẸO CÁ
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
            // 4. Kiểm tra kẹo sọc Striped (4 viên thẳng hàng)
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
                    Debug.LogError($"[LỖI CANDY DATABASE]: Không tìm thấy entry nào trong candyDatabase có candyTypeId == {colorId}.");
                }
                else
                {
                    Debug.LogError($"[LỖI THIẾU PREFAB]: Cần tạo '{generatedType}' cho màu '{data.candyColorName}' (candyTypeId={colorId}) nhưng field prefab tương ứng đang trống.");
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

        // ================== MỚI: COMBO JELLYFISH + COLOR BOMB (Choco) ==================
        bool isJelly1 = t1 == Candy.SpecialType.JellyFish;
        bool isJelly2 = t2 == Candy.SpecialType.JellyFish;
        bool isBomb1 = t1 == Candy.SpecialType.ColorBomb;
        bool isBomb2 = t2 == Candy.SpecialType.ColorBomb;

        if ((isJelly1 && isBomb2) || (isJelly2 && isBomb1))
        {
            Candy jellyCandy = isJelly1 ? c1 : c2;
            Candy bombCandy = isJelly1 ? c2 : c1;

            ExecuteJellyColorBombCombo(jellyCandy.candyType, bombCandy, jellyCandy);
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

        // COMBO KẸO CÁ (JellyFish) + Kẹo Sọc/Kẹo Bọc -> Nâng cấp thành Kẹo Cá Đặc Biệt
        if (isJelly1 || isJelly2)
        {
            Candy jellyCandy = isJelly1 ? c1 : c2;
            Candy otherCandy = isJelly1 ? c2 : c1;

            bool otherIsStriped = otherCandy.specialType == Candy.SpecialType.HorizontalStriped || otherCandy.specialType == Candy.SpecialType.VerticalStriped;
            bool otherIsWrapped = otherCandy.specialType == Candy.SpecialType.Wrapped;

            if (otherIsStriped)
            {
                ExecuteJellyFishUpgradeCombo(jellyCandy, otherCandy, Candy.SpecialType.JellyFishStriped);
                return true;
            }
            else if (otherIsWrapped)
            {
                ExecuteJellyFishUpgradeCombo(jellyCandy, otherCandy, Candy.SpecialType.JellyFishWrapped);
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

    private void ExecuteJellyFishUpgradeCombo(Candy jellyCandy, Candy otherCandy, Candy.SpecialType upgradedType)
    {
        int colorId = jellyCandy.candyType;

        if (!TryGetCandyData(colorId, out SpecialCandyUIData data))
        {
            Debug.LogError($"[LỖI CANDY DATABASE] Không tìm thấy entry candyTypeId=={colorId} khi nâng cấp JellyFish thành {upgradedType}.");
            return;
        }

        GameObject prefab = (upgradedType == Candy.SpecialType.JellyFishStriped) ? data.jellyFishStripedPrefab : data.jellyFishWrappedPrefab;

        if (prefab == null)
        {
            Debug.LogError($"[LỖI THIẾU PREFAB] Prefab cho '{upgradedType}' của màu '{data.candyColorName}' (candyTypeId={colorId}) chưa được gán.");
            return;
        }

        int spawnX = otherCandy.x;
        int spawnY = otherCandy.y;

        if (allCandies[jellyCandy.x, jellyCandy.y] == jellyCandy) allCandies[jellyCandy.x, jellyCandy.y] = null;
        Destroy(jellyCandy.gameObject);

        if (allCandies[otherCandy.x, otherCandy.y] == otherCandy) allCandies[otherCandy.x, otherCandy.y] = null;
        Destroy(otherCandy.gameObject);

        Vector3 spawnPos = GetWorldPosFromGrid(spawnX, spawnY);
        GameObject obj = Instantiate(prefab, spawnPos, Quaternion.identity, this.transform);

        Vector3 cellSize = candyTilemap.cellSize;
        obj.transform.localScale = new Vector3(cellSize.x, cellSize.y, 1f);

        Candy script = obj.GetComponent<Candy>();
        if (script != null)
        {
            script.x = spawnX;
            script.y = spawnY;
            script.candyType = colorId;
            script.specialType = upgradedType;
            allCandies[spawnX, spawnY] = script;

            Debug.Log($"[COMBO JELLYFISH] Đã tạo {upgradedType} màu {data.candyColorName} tại ({spawnX},{spawnY})");
        }
        else
        {
            Debug.LogError($"[CẢNH BÁO CHƯA ĐÍNH SCRIPT] Prefab '{prefab.name}' quên chưa gắn script Candy vào Asset!");
            allCandies[spawnX, spawnY] = null;
        }

        if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(2);

        StartCoroutine(PostJellyFishComboRoutine());
    }

    private IEnumerator PostJellyFishComboRoutine()
    {
        yield return new WaitForSeconds(0.15f);

        yield return StartCoroutine(DecreaseRowCo());
        yield return StartCoroutine(RefillBoardCo());

        HashSet<Candy> nextMatches = FindAllMatches();
        if (nextMatches.Count > 0)
        {
            yield return StartCoroutine(MatchAndFallRoutine(nextMatches));
        }
        else
        {
            ValidateBoardIntegrity("kết thúc combo nâng cấp JellyFish");
            isProcessing = false;
        }
    }

    private void ExecuteWholeBoardExplosion()
    {
        HashSet<Candy> targets = new HashSet<Candy>();
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                if (allCandies[x, y] != null) targets.Add(allCandies[x, y]);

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
                    if (allCandies[nx, ny] != null) area.Add(allCandies[nx, ny]);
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

        int jellyFishCountToActivate = 0;

        foreach (Candy candy in matches)
        {
            if (candy != null)
            {
                if (QuestManager.Instance != null)
                {
                    QuestManager.Instance.CheckCandyDestroyed(candy.candyType);
                }

                // MỚI: Tích lũy số lượng kẹo cá kích nổ từ Match 3+ thường
                if (candy.specialType == Candy.SpecialType.JellyFish)
                {
                    jellyFishCountToActivate++;
                }

                allCandies[candy.x, candy.y] = null;
                Destroy(candy.gameObject);
            }
        }

        // MỚI: Gọi cá bơi đi ăn các ô khác
        if (jellyFishCountToActivate > 0)
        {
            ActivateJellyFishEffect(jellyFishCountToActivate);
        }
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
                    if (allCandies[x, y] == null)
                    {
                        for (int k = y + 1; k < height; k++)
                        {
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

        // 1. Quét hàng ngang (3 viên trở lên)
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

                    matchingCandies.Add(c1);
                    matchingCandies.Add(c2);
                    matchingCandies.Add(c3);
                }
            }
        }

        // 2. Quét hàng dọc (3 viên trở lên)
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

                    matchingCandies.Add(c1);
                    matchingCandies.Add(c2);
                    matchingCandies.Add(c3);
                }
            }
        }

        // 3. Quét ô vuông 2x2
        for (int x = 0; x < width - 1; x++)
        {
            for (int y = 0; y < height - 1; y++)
            {
                Candy c1 = allCandies[x, y];         // Dưới - Trái
                Candy c2 = allCandies[x + 1, y];     // Dưới - Phải
                Candy c3 = allCandies[x, y + 1];     // Trên - Trái
                Candy c4 = allCandies[x + 1, y + 1]; // Trên - Phải

                if (c1 != null && c2 != null && c3 != null && c4 != null)
                {
                    if (c1.specialType == Candy.SpecialType.ColorBomb || c2.specialType == Candy.SpecialType.ColorBomb ||
                        c3.specialType == Candy.SpecialType.ColorBomb || c4.specialType == Candy.SpecialType.ColorBomb)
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

    // =========================================================================
    // ====================== MỚI: JELLYFISH CORE LOGIC ========================
    // =========================================================================

    // MỚI: Gọi kích hoạt trực tiếp 1 kẹo cá đơn lẻ khi vuốt thường (không tạo Match)
    private void ExecuteSingleJellyFishActive(Candy jellyCandy)
    {
        HashSet<Candy> target = new HashSet<Candy> { jellyCandy };
        DestroyMatches(target);
        ActivateJellyFishEffect(1);
    }

    // MỚI: Coroutine điều phối luồng nổ cá -> dồn hàng -> bù kẹo -> cascade quét match
    private void ActivateJellyFishEffect(int count)
    {
        StartCoroutine(JellyFishActiveRoutine(count));
    }

    private IEnumerator JellyFishActiveRoutine(int count)
    {
        yield return new WaitForSeconds(0.1f);

        HashSet<Candy> targetsToDestroy = new HashSet<Candy>();

        // Lấy danh sách ô cá sẽ phá hủy ngẫu nhiên
        for (int i = 0; i < count; i++)
        {
            Candy target = GetJellyFishTarget(targetsToDestroy);
            if (target != null)
            {
                targetsToDestroy.Add(target);
            }
        }

        if (targetsToDestroy.Count > 0)
        {
            Debug.Log($"[JELLYFISH] Đàn cá xuất kích, trực tiếp phá hủy {targetsToDestroy.Count} ô!");

            DestroyMatches(targetsToDestroy);
            yield return new WaitForSeconds(0.15f);

            yield return StartCoroutine(DecreaseRowCo());
            yield return StartCoroutine(RefillBoardCo());

            HashSet<Candy> nextMatches = FindAllMatches();
            if (nextMatches.Count > 0)
            {
                yield return StartCoroutine(MatchAndFallRoutine(nextMatches));
            }
            else
            {
                ValidateBoardIntegrity("kết thúc đợt cá nổ");
                isProcessing = false;
            }
        }
        else
        {
            isProcessing = false;
        }
    }

    // MỚI: Tìm kẹo ngẫu nhiên trên bàn cờ để kích nổ (bỏ qua Choco/Ô rỗng)
    private Candy GetJellyFishTarget(HashSet<Candy> excludedCandies)
    {
        List<Candy> potentialTargets = new List<Candy>();

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Candy c = allCandies[x, y];
                if (c != null && !excludedCandies.Contains(c) && c.specialType != Candy.SpecialType.ColorBomb)
                {
                    potentialTargets.Add(c);
                }
            }
        }

        if (potentialTargets.Count > 0)
        {
            int randomIndex = Random.Range(0, potentialTargets.Count);
            return potentialTargets[randomIndex];
        }

        return null;
    }

    // MỚI: COMBO KẸO CÁ + BOM MÀU (Biến đổi toàn bộ kẹo trùng màu thành cá rồi đồng loạt bơi đi)
    private void ExecuteJellyColorBombCombo(int targetColor, Candy bombCandy, Candy jellyCandy)
    {
        if (!TryGetCandyData(targetColor, out SpecialCandyUIData data))
        {
            Debug.LogError($"[LỖI JELLY-BOMB COMBO] Không tìm thấy database với màu ID = {targetColor}");
            return;
        }

        if (data.jellyFishPrefab == null)
        {
            Debug.LogError($"[LỖI JELLY-BOMB COMBO] Chưa gán Jellyfish prefab cho màu {data.candyColorName}");
            return;
        }

        List<Candy> candiesToTurnIntoFish = new List<Candy>();

        // 1. Quét tất cả kẹo thường có màu trùng với màu kẹo cá
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Candy c = allCandies[x, y];
                if (c != null && c.candyType == targetColor && c.specialType == Candy.SpecialType.None)
                {
                    candiesToTurnIntoFish.Add(c);
                }
            }
        }

        HashSet<Candy> selfDestroySet = new HashSet<Candy> { bombCandy, jellyCandy };

        Vector3 cellSize = candyTilemap.cellSize;

        // 2. Biến đổi tất cả chúng thành kẹo cá
        foreach (Candy oldCandy in candiesToTurnIntoFish)
        {
            int ox = oldCandy.x;
            int oy = oldCandy.y;

            Destroy(oldCandy.gameObject);

            Vector3 spawnPos = GetWorldPosFromGrid(ox, oy);
            GameObject newFishObj = Instantiate(data.jellyFishPrefab, spawnPos, Quaternion.identity, this.transform);
            newFishObj.transform.localScale = new Vector3(cellSize.x, cellSize.y, 1f);

            Candy newFishScript = newFishObj.GetComponent<Candy>();
            if (newFishScript != null)
            {
                newFishScript.x = ox;
                newFishScript.y = oy;
                newFishScript.candyType = targetColor;
                newFishScript.specialType = Candy.SpecialType.JellyFish;

                allCandies[ox, oy] = newFishScript;
                selfDestroySet.Add(newFishScript);
            }
        }

        Debug.Log($"[COMBO JELLY+BOMB] Kích hoạt! Biến đổi {candiesToTurnIntoFish.Count} kẹo màu {data.candyColorName} thành kẹo cá bơi đi.");

        // 3. Cho nổ toàn bộ mảng này (kẹo cá mới tạo sẽ tự bơi đi hủy ô ngẫu nhiên nhờ hàm DestroyMatches)
        StartCoroutine(DestroyAndRefillRoutine(selfDestroySet));
    }
}