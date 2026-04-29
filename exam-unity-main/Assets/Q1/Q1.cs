using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/**
界面上有三个输入框，分别对应 X,Y,Z 的值，请实现 {@link Q1.onGenerateBtnClick} 函数，生成一个 10 × 10 的可控随机矩阵，并显示到界面上，矩阵要求如下：
1. {@link COLORS} 中预定义了 5 种颜色
2. 每个点可选 5 种颜色中的 1 种
3. 按照从左到右，从上到下的顺序，依次为每个点生成颜色，(0, 0)为左上⻆点，(9, 9)为右下⻆点，(0, 9)为右上⻆点
4. 点(0, 0)随机在 5 种颜色中选取
5. 其他各点的颜色计算规则如下，设目标点坐标为(m, n）：
    a. (m, n - 1)所属颜色的概率为基准概率加 X%
    b. (m - 1, n)所属颜色的概率为基准概率加 Y%
    c. 如果(m, n - 1)和(m - 1, n)同色，则该颜色的概率为基准概率加 Z%
    d. 其他颜色平分剩下的概率
*/

public class Q1 : MonoBehaviour
{
    private static readonly Color[] COLORS = new Color[]
    {
        Color.red,
        Color.green,
        Color.blue,
        Color.yellow,
        new Color(1f, 0.5f, 0f) // Orange
    };

    // 每个格子的大小
    private const float GRID_ITEM_SIZE = 75f;

    // 格子之间的间隙
    private const float GRID_SPACING = 2f;

    // 格子 + 间隙的步长
    private const float GRID_STEP = GRID_ITEM_SIZE + GRID_SPACING;

    [SerializeField]
    private InputField xInputField = null;

    [SerializeField]
    private InputField yInputField = null;

    [SerializeField]
    private InputField zInputField = null;

    [SerializeField]
    private Transform gridRootNode = null;

    [SerializeField]
    private GameObject gridItemPrefab = null;

    public void OnGenerateBtnClick()
    {
        // 1. 解析输入
        float x = 0f, y = 0f, z = 0f;
        if (!float.TryParse(xInputField.text, out x)) x = 0f;
        if (!float.TryParse(yInputField.text, out y)) y = 0f;
        if (!float.TryParse(zInputField.text, out z)) z = 0f;

        // 2. 清除旧矩阵
        for (int i = gridRootNode.childCount - 1; i >= 0; i--)
        {
            Destroy(gridRootNode.GetChild(i).gameObject);
        }

        // 3. 生成 10×10 矩阵
        Color[,] gridColors = new Color[10, 10];

        // 计算矩阵总尺寸，让矩阵在 panel 内居中
        RectTransform panelRect = gridRootNode.GetComponent<RectTransform>();
        float totalWidth = 10 * GRID_ITEM_SIZE + 9 * GRID_SPACING;   // 10格 + 9个间隙
        float totalHeight = 10 * GRID_ITEM_SIZE + 9 * GRID_SPACING;
        float offsetX = (panelRect.rect.width - totalWidth) / 2f;    // 左边距
        float offsetY = -(panelRect.rect.height - totalHeight) / 2f; // 上边距（向下为负）

        for (int m = 0; m < 10; m++)
        {
            for (int n = 0; n < 10; n++)
            {
                // 实例化 prefab
                GameObject item = Instantiate(gridItemPrefab, gridRootNode);

                // 将 item 的锚点和轴心都设到左上角，这样位置就是相对于 panel 左上角的偏移
                RectTransform rt = item.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(
                    offsetX + n * GRID_STEP,
                    offsetY - m * GRID_STEP);

                // 计算概率分布
                float[] probabilities = ComputeProbabilities(m, n, gridColors, x, y, z);

                // 归一化
                NormalizeProbabilities(probabilities);

                // 加权随机选色
                int colorIndex = WeightedRandomSelect(probabilities);
                Color selectedColor = COLORS[colorIndex];

                // 设置颜色并存储
                item.GetComponent<Image>().color = selectedColor;
                gridColors[m, n] = selectedColor;
            }
        }
    }

    /// <summary>
    /// 根据邻居颜色和 X/Y/Z 参数计算 5 色概率分布（未归一化）。
    /// </summary>
    private static float[] ComputeProbabilities(int m, int n, Color[,] gridColors, float x, float y, float z)
    {
        float[] probs = new float[5];
        const float baseProbability = 0.2f;

        bool hasLeft = n > 0;
        bool hasTop = m > 0;

        // (0,0) 起始点：均等概率
        if (!hasLeft && !hasTop)
        {
            for (int i = 0; i < 5; i++)
                probs[i] = baseProbability;
            return probs;
        }

        int leftIdx = -1;
        int topIdx = -1;

        if (hasLeft)
            leftIdx = ColorToIndex(gridColors[m, n - 1]);
        if (hasTop)
            topIdx = ColorToIndex(gridColors[m - 1, n]);

        if (hasLeft && !hasTop)
        {
            // 仅左邻 (m=0, n>0)
            float leftProb = baseProbability + x / 100f;
            float remainder = (1f - leftProb) / 4f;
            for (int i = 0; i < 5; i++)
                probs[i] = (i == leftIdx) ? leftProb : remainder;
        }
        else if (!hasLeft && hasTop)
        {
            // 仅上邻 (m>0, n=0)
            float topProb = baseProbability + y / 100f;
            float remainder = (1f - topProb) / 4f;
            for (int i = 0; i < 5; i++)
                probs[i] = (i == topIdx) ? topProb : remainder;
        }
        else // hasLeft && hasTop
        {
            if (leftIdx != topIdx)
            {
                // 双邻不同色
                float leftProb = baseProbability + x / 100f;
                float topProb = baseProbability + y / 100f;
                float remainder = (1f - leftProb - topProb) / 3f;
                for (int i = 0; i < 5; i++)
                {
                    if (i == leftIdx)
                        probs[i] = leftProb;
                    else if (i == topIdx)
                        probs[i] = topProb;
                    else
                        probs[i] = remainder;
                }
            }
            else
            {
                // 双邻同色
                float sameProb = baseProbability + z / 100f;
                float remainder = (1f - sameProb) / 4f;
                for (int i = 0; i < 5; i++)
                    probs[i] = (i == leftIdx) ? sameProb : remainder;
            }
        }

        return probs;
    }

    /// <summary>
    /// 归一化概率数组：将负数概率修正为 0，确保总和为 1，全零时回退均等分布。
    /// </summary>
    private static void NormalizeProbabilities(float[] probs)
    {
        // 如果概率算出来是负数，就当作 0 处理
        for (int i = 0; i < probs.Length; i++)
        {
            if (probs[i] < 0f)
                probs[i] = 0f;
        }

        // 计算总和
        float sum = 0f;
        for (int i = 0; i < probs.Length; i++)
            sum += probs[i];

        if (sum > 0f)
        {
            for (int i = 0; i < probs.Length; i++)
                probs[i] /= sum;
        }
        else
        {
            // 全零回退均等概率
            for (int i = 0; i < probs.Length; i++)
                probs[i] = 1f / 5f;
        }
    }

    /// <summary>
    /// 加权随机选色：根据归一化概率分布返回颜色索引。
    /// </summary>
    private static int WeightedRandomSelect(float[] probs)
    {
        float r = Random.value;
        float cumulative = 0f;

        for (int i = 0; i < probs.Length; i++)
        {
            cumulative += probs[i];
            if (r < cumulative)
                return i;
        }

        // 兜底：浮点精度导致 r 恰好等于或略大于累加和时，返回最后一个有效颜色
        for (int i = probs.Length - 1; i >= 0; i--)
        {
            if (probs[i] > 0f)
                return i;
        }
        return 0;
    }

    /// <summary>
    /// 将 Color 映射回 COLORS 数组索引。
    /// </summary>
    private static int ColorToIndex(Color color)
    {
        for (int i = 0; i < COLORS.Length; i++)
        {
            if (COLORS[i] == color)
                return i;
        }
        return 0; // 不应到达此处
    }
}
