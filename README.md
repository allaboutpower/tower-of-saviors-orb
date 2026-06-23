# 神魔之塔 — 轉珠遊戲 (Tower of Saviors Orb Puzzle)

> C# WinForms 實作的神魔之塔轉珠核心機制，包含拖拽交換、消除判定、連鎖消除與下落動畫。

---

## 功能展示

- 隨機生成不含初始三消的棋盤
- 滑鼠拖拽移動珠子（與相鄰珠子交換位置）
- 自動判定水平 / 垂直三消
- **連通塊 BFS** 計算 Combo 數
- 消除淡出動畫（逐群組依序）
- 珠子下落補位動畫 + 新珠補充
- 連鎖消除（下落後自動再次判定）

---

## 專案架構

```
WinFormsApp2/
├── Program.cs              # 程式進入點
├── Globals.cs              # 全域常數（列數、行數、格子大小、偏移量）
├── Orb.cs                  # 核心遊戲邏輯（珠子類別 + 棋盤 Panel）
├── GameForm.cs/.Designer   # 遊戲畫面（背景棋盤格繪製）
├── MainForm.cs/.Designer   # 主畫面（目前直接跳轉遊戲）
└── LevelSelectForm.cs/.Designer  # 關卡選擇畫面（預留）
```

### 類別關係

```
Program
  └─ MainForm
       └─ GameForm
            └─ OrbBoardPanel   ← 所有核心邏輯在這裡
                  ├─ Orb[,] orbs        (5×6 棋盤)
                  ├─ CountEliminateOrbs  (線性掃描三消判定)
                  ├─ EliminateOrbs       (BFS 連通塊分組)
                  ├─ StartFadeOutSequence (淡出動畫)
                  └─ StartDropAnimation  (下落動畫)
```

---

## 核心演算法

### 1. 棋盤初始化（無初始三消）

生成時對每個格子做驗證，若上方或左方已有兩個連續同色珠則重新抽取：

```csharp
do {
    orbType = (OrbTypes)rand.Next(...);
} while (
    (row >= 2 && orbs[row-1,col].OrbType == orbType && orbs[row-2,col].OrbType == orbType) ||
    (col >= 2 && orbs[row,col-1].OrbType == orbType && orbs[row,col-2].OrbType == orbType)
);
```

### 2. 拖拽交換（MouseMove）

判定拖拽珠與目標格的座標差 `(dr, dc)`，若為相鄰格則執行交換：

```csharp
if ((dr == 1 && dc == 0) || (dr == 0 && dc == 1) || (dr == 1 && dc == 1))
{
    // swap draggingOrb <-> orbs[r,c]
}
```

> ⚠️ 目前允許**斜向交換** (`dr==1 && dc==1`)，原版神魔之塔僅允許上下左右四向。

### 3. 三消判定：`CountEliminateOrbs()`

線性掃描，對每個格子分別向四個方向延伸，計算同色連續格數：

```
對每個 (r, c)：
  cntUp    = 向上連續同色數
  cntDown  = 向下連續同色數
  → 若 cntUp + cntDown + 1 >= 3，標記整列為 emt[]=true

  cntLeft  = 向左連續同色數
  cntRight = 向右連續同色數
  → 若 cntLeft + cntRight + 1 >= 3，標記整行為 emt[]=true
```

> ⚠️ **已知 Bug**：標記迴圈 `for (int k = 0; k < cntUp; ++k)` 少標記了最遠端的珠子。
> 正確寫法應為 `k <= cntUp`。同樣問題存在於 Down / Left / Right 四個方向。

### 4. 連通塊分組：`EliminateOrbs()` — **BFS**

對所有 `emt[r,c]==true` 的格子，以 **BFS（Queue）** 找出同色的連通塊，每塊計為 1 Combo：

```
初始化 visited[,] = false
for each (r, c) where emt[r,c] == true and not visited:
    BFS 擴展（上下左右，需同色且在 emt 中）
    → 每次 BFS = 一個 Combo 群組，存入 seqOfEmt
    → Combo++
```

> 注意：這裡使用的是 **BFS（廣度優先）**，以 Queue 實作。
> DFS（深度優先，Stack）在連通塊搜尋上結果相同，但遍歷順序不同。

### 5. 動畫狀態機

```
[無操作] → MouseUp → CountEliminateOrbs → EliminateOrbs
                                                │
                                    ┌───────────▼───────────┐
                                    │  Fading（淡出動畫）    │  fadeTimer（25ms/tick, -25 alpha）
                                    │  逐群組依序淡出        │
                                    └───────────┬───────────┘
                                                │ 淡出完成
                                    ┌───────────▼───────────┐
                                    │  Dropping（下落動畫）  │  dropTimer（15ms/tick, +10 YOffset）
                                    │  珠子下移 + 新珠補充   │
                                    └───────────┬───────────┘
                                                │ 落定
                                    CountEliminateOrbs（連鎖判定）
```

---

## 已知問題 & TODO

| # | 問題 | 位置 |
|---|------|------|
| 🐛 | `CountEliminateOrbs` 遺漏標記最遠端珠子（`k < cnt` 應改為 `k <= cnt`） | `Orb.cs` |
| ⚠️ | 允許斜向交換，與原版行為不符 | `OnMouseMove` |
| 🔧 | `GameForm.OnPaint` 中的棋盤格繪製與 `OrbBoardPanel` 有責任重疊 | `GameForm.cs` |
| 📝 | `orbs` 陣列在 `GameForm` 中宣告但未使用 | `GameForm.cs` |
| 🚀 | 尚無 AI 求解功能（DFS/BFS 最大 Combo 路徑搜尋） | — |
| 🔊 | 無音效 / 無計分板 | — |

---

## 全域設定（`Globals.cs`）

| 常數 | 值 | 說明 |
|------|-----|------|
| `Rows` | 5 | 棋盤列數 |
| `Cols` | 6 | 棋盤行數 |
| `OffsetX` | 0 | 棋盤左側偏移（px） |
| `OffsetY` | 450 | 棋盤上側偏移（px，留給敵人/狀態區） |
| `gridSize` | 100 | 每格大小（px） |

---

## 珠子類型

```csharp
public enum OrbTypes { Fire, Water, Grass, Light, Dark, Heart }
```

圖片從 `Images/{OrbType}.png` 載入（需自行準備 PNG 資源）。

---

## 開發環境

- .NET 6 / .NET 8 WinForms
- Visual Studio 2022
- 語言：C#
